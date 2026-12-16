# Spirit Academy

A 2D idle spirit-academy game built with Unity UI. The interface and a live academy-route preview
are generated at runtime; placeholder sprites are used until art is assigned in the Inspector.

## Open in Unity Hub

1. Install **Unity 6000.4.0f1** from the Unity Hub Installs tab if it is not already installed.
2. In Unity Hub, choose **Add** (or **Add project from disk**) and select this folder.
3. Open the project with Unity 6000.4.0f1.
4. Open `Assets/Scenes/Main.unity` and press **Play**.

The starter scene contains a `GameManagerBehaviour`. It creates the game model and runtime UI
when the scene starts; no Canvas setup is required.

On the Academy tab, hold **Summon Spirits** to send spirits from the Summoning Gate to a Spirit Hall.
The preview shows their 30-second transit and displays spirits that have arrived. Menu tabs let you
use upgrades, Spirit Halls, couriers, essence tiers, ascension, research, trials, expeditions, and settings.

## Gameplay loop

- Spirits generate the current tier's essence; courier throughput is payload per trip multiplied by trips per minute.
- Buy tiered upgrades, Spirit Halls, and couriers to improve production and delivery. Percentage upgrades compound,
  while the separate multiplier track applies its own x multiplier. New upgrade tiers unlock when 75% of the offers
  in each earlier tier have been purchased.
- Academy Value is current academy spending plus 1% of the permanent essence value for each spirit, including spirits
  in transit or on an expedition. The temporary Transit Resonance bonus does not count toward Academy Value.
- Reaching the Academy Value requirement lets you sell the current academy and advance to the next essence tier.
  At tier 4, ascend to reset to tier 1 and earn one Awakening Sigil per million lifetime earnings since the previous
  ascension. Each Sigil doubles earnings; spend Sigils on permanent research instead of keeping them for that
  multiplier. Each research branch has 65 levels, with five more levels unlocking at each realm from realm 4 through
  realm 16. The first level costs 352 Sigils; prices grow by about 13.81% per level, so maxing a branch costs about
  11.54 million Sigils (roughly one minute at the realm-17 baseline). Research persists through resets.
- Monthly trials award Awakening Sigils, Resonance Shards, and Academy Marks. From essence tier 3, five housed spirits
  can go on a ten-minute expedition for Resonance Shards; spend Shards and Marks to craft permanent relics.
  One-time milestones also award Academy Marks.
- Progress saves automatically and on pause/quit. Up to 24 hours of offline progress is simulated on return.
  The local save and audio preferences are stored with Unity PlayerPrefs.

## Monthly trials

Open **Settings > Monthly Trials** to select one of five trials. A new group is selected at midnight UTC on the first
of each month; the same group cannot recur in either of the following two months. Only the current group can be
started, but an active attempt may finish after the month changes. The default pool has 20 trials: the 17 existing
essence tiers and three starter custom realms.

An attempt creates a separate academy with its own money, spirits, halls, couriers, and ordinary upgrades. The main
academy continues in the background. Use **Open Trial Academy** or **Return to Main Academy** in Settings to switch.
The trial takes a snapshot of your current Sigil balance, research, and relics when it starts; later changes do not
affect that attempt. Research, relic crafting, realm advancement, and ascension cannot be purchased in the trial.

Each attempt lasts 24 hours to seven days. The three goals measure essence **sold**, not its monetary value. The
rewards, in order, are Awakening Sigils, two Resonance Shards, and three Academy Marks. The Sigil reward is
`max(1, floor(realm number * (duration in minutes / 20 - realm number)))`. Rewards go to the main academy immediately.
Earned milestones are saved per trial and monthly appearance. An expired attempt can be retried from a fresh academy;
previously claimed milestones do not pay again, but their thresholds must still be reached on the new attempt.
An attempt ends when all three rewards have been claimed.

Trials use elapsed UTC time, including while the game is closed, and simulate trial production up to the attempt's
deadline. The main academy retains its separate 24-hour offline simulation cap. Trial progress and claimed rewards
are included in local and PlayFab cloud saves. Saves from the earlier ten-minute trial system keep their currencies;
an old active trial is not carried into the new system.

### Editing the trial pool

1. In Unity's Project window, choose **Create > Spirit Academy > Trial Catalog**. The asset starts with 20 editable
   definitions. Assign it to **Trial Catalog** on the scene's `GameManagerBehaviour`.
2. Edit or add definitions in the asset. Each needs a unique stable ID, display name, positive realm number,
   an existing effect tier (1–17), a positive base value written with `.` as the decimal separator, a duration
   between 24 and 168 hours, and three increasing positive sold-essence goals. Custom realms can use their own name
   and base value while choosing an existing tier's effect.
3. Keep at least 15 definitions. Invalid catalogs are reported as errors in the Unity Console. A selected month's
   definitions and an active attempt are saved as snapshots, so editing the asset does not alter those attempts.

The starter values are provisional: durations decrease from seven days to one day as base values increase, and goals
are 25%, 50%, and 100% of a 250-essence-per-minute baseline over the duration. Tune the asset for your game's balance.

## Accounts and cloud saves

PlayFab account and private cloud-save support is available for Windows Steam, Windows Google OAuth, and Android
Google Play Games. Local saving remains enabled. Signing in does not replace a save automatically:

1. In the Project window, create **Create > Spirit Academy > PlayFab Account Config**.
2. Enter the PlayFab Title ID. For Windows Google OAuth, also enter the Google **Web application** client ID and
   register the configured loopback redirect URI (default `http://127.0.0.1:43851/`) in that OAuth client.
3. Assign the config asset to **PlayFab Account Config** on the `Spirit Academy` scene object's
   `GameManagerBehaviour`.
4. Configure the matching Google and Steam providers in the PlayFab title dashboard and configure Google Play Games
   Services for the Android application.
5. In game, open **Settings** and sign in. If cloud progress already exists, choose **Load cloud save on this device**
   or **Replace cloud save with this device**. Uploading local data is explicit; loading cloud data refreshes its
   timestamp in the cloud after offline earnings are applied. Use **Sign out on this device** to switch providers.

Google Play Games plugin 2.3.0 and Steamworks.NET are included as project dependencies. Use
**Window > Google Play Games > Setup > Android setup...** to enter the Android game's application ID and configure
its Play Games Services resources.
Steam sign-in requires the game to be launched through Steam and the Steam add-on to be configured for the same
Steam App ID in PlayFab. Account linking buttons appear after signing in.

Only public identifiers belong in the Unity project: PlayFab Title ID, Steam App ID, and Google client ID. Never put
the Google OAuth client secret or Steam publisher/Web API key in the game or repository; configure those secrets in
the provider dashboards. The Windows Google OAuth flow requires the registered loopback redirect URI to match the
config asset exactly. Provider authentication still needs to be tested with your own PlayFab, Google, and Steam
dashboard configuration.

## Assigning sprites

Select the `Spirit Academy` object in the starter scene and use the **Spirit Academy Sprites (Optional)**
section on its `GameManagerBehaviour` component:

- Assign the spirit, Spirit Hall, and courier sprites if available.
- Populate **Essence Tier Sprites** in tier order: element 0 is essence tier 1, element 16 is essence tier 17.
- Leave an asset empty to use a placeholder.

## Project layout

- `Assets/Scripts/` — gameplay model, Unity behaviours, and runtime UI.
- `Assets/Scenes/Main.unity` — playable starter scene.
- `Packages/manifest.json` — Unity modules and Steamworks.NET dependency.
- `Assets/GooglePlayGames/` — Google Play Games Services Unity plugin.
- `ProjectSettings/` — editor version and build scene configuration.

## GitHub

The repository includes a Unity `.gitignore`. Commit `Assets/`, `Packages/`, and
`ProjectSettings/`, including every `.meta` file. Do not commit generated `Library/`,
`Temp/`, `Logs/`, or IDE project files.

Typical first push, after creating an empty GitHub repository:

```bash
git init
git add .
git commit -m "Initial Unity project"
git branch -M main
git remote add origin https://github.com/<account>/<repository>.git
git push -u origin main
```

Replace the remote URL with the repository URL provided by GitHub.
