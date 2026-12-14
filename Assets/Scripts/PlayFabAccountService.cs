using System;
using System.Collections;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.ComponentModel;
using System.Net;
#endif
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
#if UNITY_STANDALONE_WIN
using Steamworks;
#endif

[AddComponentMenu("Spirit Academy/PlayFab Account Service")]
[DisallowMultipleComponent]
public class PlayFabAccountService : MonoBehaviour
{
    private const string ApiRoot = "https://TITLEID.playfabapi.com/Client/";
    private const string SaveKey = "SpiritAcademySave";
    private const string CompressedSavePrefix = "GZ1:";
    private const int RequestTimeoutSeconds = 20;

    private PlayFabAccountConfig config;
    private string sessionTicket;
    private string cachedCloudSave;
    private bool requestInProgress;
    private bool externalAuthInProgress;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private HttpListener googleOAuthListener;
#endif
#if UNITY_STANDALONE_WIN
    private bool steamInitialized;
    private Callback<GetTicketForWebApiResponse_t> steamTicketCallback;
    private HAuthTicket activeSteamTicket = HAuthTicket.Invalid;
    private bool steamRequestIsLink;
    private Action<bool, string> steamRequestCompleted;
#endif

    public bool IsSignedIn
    {
        get { return !string.IsNullOrEmpty(sessionTicket); }
    }

    public bool HasCloudSave
    {
        get { return !string.IsNullOrEmpty(cachedCloudSave); }
    }

    public bool IsBusy
    {
        get { return requestInProgress || externalAuthInProgress; }
    }

    public string AccountStatus
    {
        get
        {
            if (!IsSignedIn)
            {
                return "Not signed in";
            }

            return HasCloudSave ? "Signed in - cloud save found" : "Signed in - no cloud save";
        }
    }

    public void Initialize(PlayFabAccountConfig accountConfig)
    {
        config = accountConfig;
    }

    public void SignOut(Action<bool, string> completed)
    {
        if (IsBusy)
        {
            Complete(completed, false, "Wait for the current account request to finish before signing out.");
            return;
        }

        sessionTicket = null;
        cachedCloudSave = null;
        Complete(completed, true, "Signed out on this device.");
    }

    public void BeginSteamSignIn(Action<bool, string> completed)
    {
        RequestSteamTicket(false, completed);
    }

    public void BeginSteamLink(Action<bool, string> completed)
    {
        RequestSteamTicket(true, completed);
    }

    public void BeginGoogleSignIn(Action<bool, string> completed)
    {
        RequestGoogleAuthCode(false, completed);
    }

    public void BeginGoogleLink(Action<bool, string> completed)
    {
        RequestGoogleAuthCode(true, completed);
    }

    public void SignInWithSteamTicket(string steamTicket, Action<bool, string> completed)
    {
        if (string.IsNullOrWhiteSpace(steamTicket))
        {
            Complete(completed, false, "Steam did not provide an authentication ticket.");
            return;
        }

        StartCoroutine(Login(
            "LoginWithSteam",
            new SteamLoginRequest
            {
                TitleId = GetTitleId(),
                CreateAccount = true,
                SteamTicket = steamTicket,
                TicketIsServiceSpecific = true
            },
            completed));
    }

    public void SignInWithGoogleServerAuthCode(string serverAuthCode, Action<bool, string> completed)
    {
        if (string.IsNullOrWhiteSpace(serverAuthCode))
        {
            Complete(completed, false, "Google did not provide a server authorization code.");
            return;
        }

        StartCoroutine(Login(
            "LoginWithGoogleAccount",
            new GoogleLoginRequest
            {
                TitleId = GetTitleId(),
                CreateAccount = true,
                ServerAuthCode = serverAuthCode
            },
            completed));
    }

    public void LinkSteamTicket(string steamTicket, Action<bool, string> completed)
    {
        if (!RequireSignedIn(completed))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(steamTicket))
        {
            Complete(completed, false, "Steam did not provide an authentication ticket.");
            return;
        }

        StartCoroutine(Link(
            "LinkSteamAccount",
            new SteamLinkRequest
            {
                SteamTicket = steamTicket,
                TicketIsServiceSpecific = true,
                ForceLink = false
            },
            completed));
    }

    public void LinkGoogleServerAuthCode(string serverAuthCode, Action<bool, string> completed)
    {
        if (!RequireSignedIn(completed))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(serverAuthCode))
        {
            Complete(completed, false, "Google did not provide a server authorization code.");
            return;
        }

        StartCoroutine(Link(
            "LinkGoogleAccount",
            new GoogleLinkRequest
            {
                ServerAuthCode = serverAuthCode,
                ForceLink = false
            },
            completed));
    }

    public void RefreshCloudSave(Action<bool, string> completed)
    {
        if (!RequireSignedIn(completed))
        {
            return;
        }

        if (IsBusy)
        {
            Complete(completed, false, "Another account request is already in progress.");
            return;
        }

        StartCoroutine(FetchCloudSave(completed));
    }

    public void UploadLocalSave(GameManager game, Action<bool, string> completed)
    {
        if (!RequireSignedIn(completed))
        {
            return;
        }

        if (game == null)
        {
            Complete(completed, false, "The academy is not ready to save.");
            return;
        }

        if (IsBusy)
        {
            Complete(completed, false, "Another account request is already in progress.");
            return;
        }

        string saveJson = EncodeCloudSave(AcademySaveSystem.GetSerializedSave(game));
        StartCoroutine(WriteCloudSave(saveJson, completed));
    }

    public void LoadCloudSave(GameManager game, Action<bool, string> completed)
    {
        if (!RequireSignedIn(completed))
        {
            return;
        }

        if (game == null)
        {
            Complete(completed, false, "The academy is not ready to load.");
            return;
        }

        if (IsBusy)
        {
            Complete(completed, false, "Another account request is already in progress.");
            return;
        }

        if (!HasCloudSave)
        {
            Complete(completed, false, "No cloud save is available. Refresh the cloud save list first.");
            return;
        }

        StartCoroutine(LoadCloudSaveRoutine(game, completed));
    }

    private void Update()
    {
#if UNITY_STANDALONE_WIN
        if (steamInitialized)
        {
            SteamAPI.RunCallbacks();
        }
#endif
    }

    private void OnDestroy()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        CloseGoogleListener(googleOAuthListener);
#endif
#if UNITY_STANDALONE_WIN
        if (steamTicketCallback != null)
        {
            steamTicketCallback.Dispose();
            steamTicketCallback = null;
        }

        if (steamInitialized)
        {
            if (activeSteamTicket != HAuthTicket.Invalid)
            {
                SteamUser.CancelAuthTicket(activeSteamTicket);
            }

            SteamAPI.Shutdown();
            steamInitialized = false;
        }
#endif
    }

    private void RequestSteamTicket(bool linkAccount, Action<bool, string> completed)
    {
#if UNITY_STANDALONE_WIN
        if (!linkAccount && !ValidateConfiguration(completed))
        {
            return;
        }

        if (linkAccount && !RequireSignedIn(completed))
        {
            return;
        }

        if (requestInProgress || externalAuthInProgress || activeSteamTicket != HAuthTicket.Invalid)
        {
            Complete(completed, false, "Another authentication request is already in progress.");
            return;
        }

        if (!steamInitialized)
        {
            if (!SteamAPI.Init())
            {
                Complete(completed, false, "Steam is unavailable. Launch the game through the Steam client.");
                return;
            }

            steamInitialized = true;
        }

        steamRequestIsLink = linkAccount;
        steamRequestCompleted = completed;
        externalAuthInProgress = true;
        steamTicketCallback = Callback<GetTicketForWebApiResponse_t>.Create(OnSteamTicketReady);
        activeSteamTicket = SteamUser.GetAuthTicketForWebApi("AzurePlayFab");
        if (activeSteamTicket == HAuthTicket.Invalid)
        {
            externalAuthInProgress = false;
            steamTicketCallback.Dispose();
            steamTicketCallback = null;
            steamRequestCompleted = null;
            Complete(completed, false, "Steam could not create an authentication ticket.");
        }
#else
        Complete(completed, false, "Steam sign-in is available only in a Windows standalone build.");
#endif
    }

#if UNITY_STANDALONE_WIN
    private void OnSteamTicketReady(GetTicketForWebApiResponse_t response)
    {
        Action<bool, string> completed = steamRequestCompleted;
        steamRequestCompleted = null;
        if (steamTicketCallback != null)
        {
            steamTicketCallback.Dispose();
            steamTicketCallback = null;
        }

        if (response.m_eResult != EResult.k_EResultOK || response.m_cubTicket <= 0)
        {
            SteamUser.CancelAuthTicket(response.m_hAuthTicket);
            activeSteamTicket = HAuthTicket.Invalid;
            externalAuthInProgress = false;
            Complete(completed, false, "Steam did not return a usable authentication ticket.");
            return;
        }

        StringBuilder ticket = new StringBuilder(response.m_cubTicket * 2);
        for (int i = 0; i < response.m_cubTicket; i++)
        {
            ticket.Append(response.m_rgubTicket[i].ToString("x2"));
        }

        Action<bool, string> finished = delegate(bool success, string message)
        {
            SteamUser.CancelAuthTicket(response.m_hAuthTicket);
            activeSteamTicket = HAuthTicket.Invalid;
            externalAuthInProgress = false;
            Complete(completed, success, message);
        };

        if (steamRequestIsLink)
        {
            LinkSteamTicket(ticket.ToString(), finished);
        }
        else
        {
            SignInWithSteamTicket(ticket.ToString(), finished);
        }
    }
#endif

    private void RequestGoogleAuthCode(bool linkAccount, Action<bool, string> completed)
    {
        if (linkAccount && !RequireSignedIn(completed))
        {
            return;
        }

        if (requestInProgress || externalAuthInProgress)
        {
            Complete(completed, false, "Another authentication request is already in progress.");
            return;
        }

#if UNITY_ANDROID
        if (!linkAccount && !ValidateConfiguration(completed))
        {
            return;
        }

        externalAuthInProgress = true;
        Action<bool, string> finished = WrapExternalAuthCompletion(completed);
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.ManuallyAuthenticate(delegate(SignInStatus status)
        {
            if (status != SignInStatus.Success)
            {
                Complete(finished, false, "Google Play Games sign-in did not complete: " + status + ".");
                return;
            }

            PlayGamesPlatform.Instance.RequestServerSideAccess(false, delegate(string authCode)
            {
                CompleteGoogleAuth(linkAccount, authCode, finished);
            });
        });
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (!ValidateGoogleDesktopConfiguration(completed))
        {
            return;
        }

        externalAuthInProgress = true;
        StartCoroutine(RequestGoogleDesktopAuthCode(
            linkAccount,
            WrapExternalAuthCompletion(completed)));
#else
        Complete(completed, false, "Google sign-in is available on Android and Windows.");
#endif
    }

    private Action<bool, string> WrapExternalAuthCompletion(Action<bool, string> completed)
    {
        return delegate(bool success, string message)
        {
            externalAuthInProgress = false;
            Complete(completed, success, message);
        };
    }

    private void CompleteGoogleAuth(
        bool linkAccount,
        string serverAuthCode,
        Action<bool, string> completed)
    {
        if (string.IsNullOrWhiteSpace(serverAuthCode))
        {
            Complete(completed, false, "Google did not return a server authorization code.");
            return;
        }

        if (linkAccount)
        {
            LinkGoogleServerAuthCode(serverAuthCode, completed);
        }
        else
        {
            SignInWithGoogleServerAuthCode(serverAuthCode, completed);
        }
    }

    private bool ValidateGoogleDesktopConfiguration(Action<bool, string> completed)
    {
        if (!ValidateConfiguration(completed))
        {
            return false;
        }

        Uri redirectUri;
        if (string.IsNullOrWhiteSpace(config.googleWebClientId)
            || !Uri.TryCreate(config.googleDesktopRedirectUri, UriKind.Absolute, out redirectUri)
            || redirectUri.Scheme != Uri.UriSchemeHttp
            || !redirectUri.IsLoopback
            || !redirectUri.AbsolutePath.EndsWith("/", StringComparison.Ordinal))
        {
            Complete(
                completed,
                false,
                "Set a Google Web client ID and a loopback redirect URI ending in '/'.");
            return false;
        }

        return true;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private IEnumerator RequestGoogleDesktopAuthCode(
        bool linkAccount,
        Action<bool, string> completed)
    {
        Uri redirectUri = new Uri(config.googleDesktopRedirectUri);
        string state = Guid.NewGuid().ToString("N");
        string authUrl = "https://accounts.google.com/o/oauth2/v2/auth"
            + "?client_id=" + Uri.EscapeDataString(config.googleWebClientId.Trim())
            + "&redirect_uri=" + Uri.EscapeDataString(redirectUri.AbsoluteUri)
            + "&response_type=code"
            + "&scope=" + Uri.EscapeDataString("openid email profile")
            + "&access_type=offline"
            + "&prompt=select_account"
            + "&state=" + state;

        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(redirectUri.AbsoluteUri);
        string listenerError = TryStartGoogleListener(listener);
        if (!string.IsNullOrEmpty(listenerError))
        {
            Complete(completed, false, listenerError);
            yield break;
        }

        googleOAuthListener = listener;
        string browserError = TryOpenGoogleAuthUrl(authUrl);
        if (!string.IsNullOrEmpty(browserError))
        {
            CloseGoogleListener(listener);
            Complete(completed, false, browserError);
            yield break;
        }

        System.Threading.Tasks.Task<HttpListenerContext> contextTask = listener.GetContextAsync();
        DateTime deadline = DateTime.UtcNow.AddMinutes(3);
        while (!contextTask.IsCompleted && DateTime.UtcNow < deadline)
        {
            yield return null;
        }

        if (!contextTask.IsCompleted)
        {
            CloseGoogleListener(listener);
            Complete(completed, false, "Google sign-in timed out.");
            yield break;
        }

        if (contextTask.IsFaulted)
        {
            string taskError = contextTask.Exception.GetBaseException().Message;
            CloseGoogleListener(listener);
            Complete(completed, false, "Google sign-in callback failed: " + taskError);
            yield break;
        }

        HttpListenerContext context = contextTask.Result;
        string returnedState = context.Request.QueryString["state"];
        string authCode = context.Request.QueryString["code"];
        string providerError = context.Request.QueryString["error"];
        string responseError = RespondToGoogleCallback(context);
        CloseGoogleListener(listener);
        if (!string.IsNullOrEmpty(responseError))
        {
            Complete(completed, false, responseError);
            yield break;
        }

        if (!string.Equals(state, returnedState, StringComparison.Ordinal))
        {
            Complete(completed, false, "Google sign-in state validation failed.");
            yield break;
        }

        if (!string.IsNullOrEmpty(providerError))
        {
            Complete(completed, false, "Google sign-in was not completed: " + providerError + ".");
            yield break;
        }

        CompleteGoogleAuth(linkAccount, authCode, completed);
    }

    private string RespondToGoogleCallback(HttpListenerContext context)
    {
        try
        {
            byte[] responseBody = Encoding.UTF8.GetBytes(
                "<html><body>You can return to Spirit Academy now.</body></html>");
            context.Response.ContentType = "text/html";
            context.Response.ContentLength64 = responseBody.Length;
            context.Response.OutputStream.Write(responseBody, 0, responseBody.Length);
            context.Response.Close();
            return null;
        }
        catch (HttpListenerException exception)
        {
            return "Could not finish the local Google sign-in callback: " + exception.Message;
        }
        catch (IOException exception)
        {
            return "Could not finish the local Google sign-in callback: " + exception.Message;
        }
        catch (ObjectDisposedException exception)
        {
            return "Could not finish the local Google sign-in callback: " + exception.Message;
        }
    }

    private void CloseGoogleListener(HttpListener listener)
    {
        if (listener == null)
        {
            return;
        }

        listener.Close();
        if (ReferenceEquals(googleOAuthListener, listener))
        {
            googleOAuthListener = null;
        }
    }
#endif

    private IEnumerator LoadCloudSaveRoutine(
        GameManager game,
        Action<bool, string> completed)
    {
        string serializedSave;
        try
        {
            serializedSave = DecodeCloudSave(cachedCloudSave);
        }
        catch (FormatException exception)
        {
            Complete(completed, false, "Cloud save could not be decoded: " + exception.Message);
            yield break;
        }
        catch (InvalidDataException exception)
        {
            Complete(completed, false, "Cloud save could not be decompressed: " + exception.Message);
            yield break;
        }
        catch (IOException exception)
        {
            Complete(completed, false, "Cloud save could not be read: " + exception.Message);
            yield break;
        }

        decimal offlineSeconds;
        decimal offlineEarnings;
        string error;
        if (!AcademySaveSystem.TryRestoreSerializedSave(
            game,
            serializedSave,
            out offlineSeconds,
            out offlineEarnings,
            out error))
        {
            Complete(completed, false, "Cloud save was not loaded: " + error);
            yield break;
        }

        AcademySaveSystem.Save(game);
        bool uploaded = false;
        string uploadMessage = null;
        string refreshedSave = EncodeCloudSave(AcademySaveSystem.GetSerializedSave(game));
        yield return WriteCloudSave(refreshedSave, delegate(bool success, string message)
        {
            uploaded = success;
            uploadMessage = message;
        });

        string earningsMessage = offlineSeconds > 0m
            ? " Offline earnings: " + offlineEarnings.ToString("0.##") + "."
            : string.Empty;
        Complete(
            completed,
            uploaded,
            uploaded
                ? "Cloud save loaded and its new timestamp uploaded." + earningsMessage
                : "Cloud save loaded locally, but refreshing the cloud save failed: " + uploadMessage);
    }

    private static string EncodeCloudSave(string serializedSave)
    {
        byte[] source = Encoding.UTF8.GetBytes(serializedSave);
        using (MemoryStream compressed = new MemoryStream())
        {
            using (GZipStream gzip = new GZipStream(compressed, CompressionMode.Compress, true))
            {
                gzip.Write(source, 0, source.Length);
            }

            return CompressedSavePrefix + Convert.ToBase64String(compressed.ToArray());
        }
    }

    private static string DecodeCloudSave(string cloudSave)
    {
        if (string.IsNullOrEmpty(cloudSave)
            || !cloudSave.StartsWith(CompressedSavePrefix, StringComparison.Ordinal))
        {
            return cloudSave;
        }

        byte[] compressedBytes = Convert.FromBase64String(
            cloudSave.Substring(CompressedSavePrefix.Length));
        using (MemoryStream compressed = new MemoryStream(compressedBytes))
        using (GZipStream gzip = new GZipStream(compressed, CompressionMode.Decompress))
        using (MemoryStream restored = new MemoryStream())
        {
            gzip.CopyTo(restored);
            return Encoding.UTF8.GetString(restored.ToArray());
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static string TryStartGoogleListener(HttpListener listener)
    {
        try
        {
            listener.Start();
            return null;
        }
        catch (HttpListenerException exception)
        {
            listener.Close();
            return "Could not start the local Google sign-in listener: " + exception.Message;
        }
        catch (PlatformNotSupportedException exception)
        {
            listener.Close();
            return "Google sign-in is not supported on this Windows runtime: " + exception.Message;
        }
    }

    private static string TryOpenGoogleAuthUrl(string authUrl)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = authUrl,
                UseShellExecute = true
            });
            return null;
        }
        catch (Win32Exception exception)
        {
            return "Could not open the browser for Google sign-in: " + exception.Message;
        }
        catch (InvalidOperationException exception)
        {
            return "Could not open the browser for Google sign-in: " + exception.Message;
        }
    }
#endif

    private IEnumerator Login(string endpoint, object payload, Action<bool, string> completed)
    {
        if (!ValidateConfiguration(completed) || requestInProgress)
        {
            if (requestInProgress)
            {
                Complete(completed, false, "Another account request is already in progress.");
            }

            yield break;
        }

        requestInProgress = true;
        string responseJson = null;
        string error = null;
        yield return Post(endpoint, payload, null, delegate(string response, string requestError)
        {
            responseJson = response;
            error = requestError;
        });

        requestInProgress = false;
        if (!string.IsNullOrEmpty(error))
        {
            Complete(completed, false, error);
            yield break;
        }

        PlayFabLoginResponse login;
        try
        {
            login = JsonUtility.FromJson<PlayFabLoginResponse>(responseJson);
        }
        catch (ArgumentException exception)
        {
            Complete(completed, false, "PlayFab sign-in response could not be read: " + exception.Message);
            yield break;
        }

        if (login == null || string.IsNullOrEmpty(login.SessionTicket))
        {
            Complete(completed, false, "PlayFab sign-in returned no session ticket.");
            yield break;
        }

        sessionTicket = login.SessionTicket;
        cachedCloudSave = null;
        yield return FetchCloudSave(delegate(bool fetched, string message)
        {
            Complete(
                completed,
                true,
                fetched ? AccountStatus : "Signed in, but cloud save status could not be checked: " + message);
        });
    }

    private IEnumerator Link(string endpoint, object payload, Action<bool, string> completed)
    {
        if (requestInProgress)
        {
            Complete(completed, false, "Another account request is already in progress.");
            yield break;
        }

        requestInProgress = true;
        string error = null;
        yield return Post(endpoint, payload, sessionTicket, delegate(string response, string requestError)
        {
            error = requestError;
        });
        requestInProgress = false;
        Complete(completed, string.IsNullOrEmpty(error), error ?? "Account linked.");
    }

    private IEnumerator FetchCloudSave(Action<bool, string> completed)
    {
        if (requestInProgress)
        {
            Complete(completed, false, "Another account request is already in progress.");
            yield break;
        }

        requestInProgress = true;
        string responseJson = null;
        string error = null;
        yield return Post(
            "GetUserData",
            new GetUserDataRequest { Keys = new[] { SaveKey } },
            sessionTicket,
            delegate(string response, string requestError)
            {
                responseJson = response;
                error = requestError;
            });
        requestInProgress = false;

        if (!string.IsNullOrEmpty(error))
        {
            Complete(completed, false, error);
            yield break;
        }

        string normalized = responseJson
            .Replace("\"Data\":{", "\"data\":{")
            .Replace("\"" + SaveKey + "\":", "\"save\":");
        PlayFabUserDataResponse responseData;
        try
        {
            responseData = JsonUtility.FromJson<PlayFabUserDataResponse>(normalized);
        }
        catch (ArgumentException exception)
        {
            Complete(completed, false, "PlayFab cloud save response could not be read: " + exception.Message);
            yield break;
        }

        cachedCloudSave = responseData != null && responseData.data != null
            && responseData.data.save != null
                ? responseData.data.save.Value
                : null;
        Complete(completed, true, HasCloudSave ? AccountStatus : "Signed in - no cloud save found");
    }

    private IEnumerator WriteCloudSave(string saveJson, Action<bool, string> completed)
    {
        if (requestInProgress)
        {
            Complete(completed, false, "Another account request is already in progress.");
            yield break;
        }

        requestInProgress = true;
        string error = null;
        yield return Post(
            "UpdateUserData",
            new UpdateUserDataRequest
            {
                Data = new UserData { SpiritAcademySave = saveJson },
                Permission = "Private"
            },
            sessionTicket,
            delegate(string response, string requestError)
            {
                error = requestError;
            });
        requestInProgress = false;
        if (string.IsNullOrEmpty(error))
        {
            cachedCloudSave = saveJson;
        }

        Complete(completed, string.IsNullOrEmpty(error), error ?? "Local progress uploaded to cloud.");
    }

    private IEnumerator Post(
        string endpoint,
        object payload,
        string authorization,
        Action<string, string> completed)
    {
        string url = ApiRoot.Replace("TITLEID", Uri.EscapeDataString(GetTitleId())) + endpoint;
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = RequestTimeoutSeconds;
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(authorization))
            {
                request.SetRequestHeader("X-Authorization", authorization);
            }

            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                string serviceError = GetPlayFabError(request.downloadHandler.text);
                completed(null, "PlayFab request failed: "
                    + (string.IsNullOrEmpty(serviceError) ? request.error : serviceError));
                yield break;
            }

            completed(request.downloadHandler.text, null);
        }
    }

    private string GetTitleId()
    {
        return config == null ? string.Empty : config.titleId.Trim();
    }

    private bool ValidateConfiguration(Action<bool, string> completed)
    {
        if (config == null || string.IsNullOrWhiteSpace(config.titleId))
        {
            Complete(completed, false, "Assign a PlayFabAccountConfig and enter the PlayFab Title ID.");
            return false;
        }

        return true;
    }

    private bool RequireSignedIn(Action<bool, string> completed)
    {
        if (!ValidateConfiguration(completed))
        {
            return false;
        }

        if (!IsSignedIn)
        {
            Complete(completed, false, "Sign in before using cloud saves or linking accounts.");
            return false;
        }

        return true;
    }

    private static string GetPlayFabError(string response)
    {
        if (string.IsNullOrEmpty(response))
        {
            return null;
        }

        try
        {
            PlayFabErrorResponse error = JsonUtility.FromJson<PlayFabErrorResponse>(response);
            return error == null ? null : error.errorMessage;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void Complete(Action<bool, string> completed, bool success, string message)
    {
        if (completed != null)
        {
            completed(success, message);
        }
    }

    [Serializable]
    private class SteamLoginRequest
    {
        public string TitleId;
        public bool CreateAccount;
        public string SteamTicket;
        public bool TicketIsServiceSpecific;
    }

    [Serializable]
    private class GoogleLoginRequest
    {
        public string TitleId;
        public bool CreateAccount;
        public string ServerAuthCode;
    }

    [Serializable]
    private class SteamLinkRequest
    {
        public string SteamTicket;
        public bool TicketIsServiceSpecific;
        public bool ForceLink;
    }

    [Serializable]
    private class GoogleLinkRequest
    {
        public string ServerAuthCode;
        public bool ForceLink;
    }

    [Serializable]
    private class GetUserDataRequest
    {
        public string[] Keys;
    }

    [Serializable]
    private class UpdateUserDataRequest
    {
        public UserData Data;
        public string Permission;
    }

    [Serializable]
    private class UserData
    {
        public string SpiritAcademySave;
    }

    [Serializable]
    private class PlayFabLoginResponse
    {
        public string SessionTicket;
    }

    [Serializable]
    private class PlayFabUserDataResponse
    {
        public UserDataContainer data;
    }

    [Serializable]
    private class UserDataContainer
    {
        public UserDataRecord save;
    }

    [Serializable]
    private class UserDataRecord
    {
        public string Value;
    }

    [Serializable]
    private class PlayFabErrorResponse
    {
        public string errorMessage;
    }
}
