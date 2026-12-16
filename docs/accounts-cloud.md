# Accounts and cloud saves

PlayFab provides optional account linking and private cloud saves. Supported sign-in flows are
Windows Steam, Windows Google OAuth, and Android Google Play Games. Local PlayerPrefs saving
continues without an account.

## Configure providers

1. In Unity's Project window, select **Create > Spirit Academy > PlayFab Account Config**.
2. Enter the PlayFab Title ID. For Windows Google OAuth, also enter the Google **Web application**
   client ID and register the configured loopback redirect URI in that OAuth client. The default
   is `http://127.0.0.1:43851/`.
3. Assign the asset to **PlayFab Account Config** on the `Spirit Academy` scene object's
   `GameManagerBehaviour`.
4. Configure the matching Steam and Google providers in the PlayFab title dashboard and configure
   Google Play Games Services for the Android application.
5. For Android, use **Window > Google Play Games > Setup > Android setup...** to enter the
   application's game ID and Play Games Services resources.

Google Play Games plugin 2.3.0 and Steamworks.NET are included. Steam sign-in requires launching
through Steam and configuring the same Steam App ID in the PlayFab Steam add-on.

Only public identifiers belong in the Unity project: PlayFab Title ID, Steam App ID, and Google
client ID. Do not put the Google OAuth client secret or Steam publisher/Web API key in the game or
repository; configure secrets in the provider dashboards. The Windows Google loopback URI must
match the configured OAuth redirect exactly.

## Using cloud saves

In **Settings**, sign in using a supported provider. Sign-in does **not** automatically replace the
device's academy. Check the cloud save, then explicitly choose **Load cloud save on this device** or
**Replace cloud save with this device**. Loading applies offline progress and refreshes the cloud
save timestamp. If that refresh fails, the cloud save has still been loaded locally but has not
been updated in the cloud. These choices replace data; check which copy you want to keep first.

After signing in, use the account-linking buttons to link another provider to the same account.
Use **Sign out on this device** to end the local session. Provider authentication must be tested
with your own PlayFab, Google, and Steam dashboard configuration.

## Relevant code

- [PlayFabAccountConfig.cs](../Assets/Scripts/PlayFabAccountConfig.cs): public configuration.
- [PlayFabAccountService.cs](../Assets/Scripts/PlayFabAccountService.cs): sign-in, linking, and cloud operations.
- [AcademySaveSystem.cs](../Assets/Scripts/AcademySaveSystem.cs): shared save format.

See [saving and offline progress](saves-offline.md).
