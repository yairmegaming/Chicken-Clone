using UnityEngine;

[CreateAssetMenu(
    fileName = "PlayFabAccountConfig",
    menuName = "Spirit Academy/PlayFab Account Config")]
public class PlayFabAccountConfig : ScriptableObject
{
    [Header("PlayFab")]
    public string titleId;

    [Header("Google OAuth for Windows")]
    public string googleWebClientId;
    public string googleDesktopRedirectUri = "http://127.0.0.1:43851/";
}
