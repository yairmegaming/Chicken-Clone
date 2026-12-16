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

The values below are defaults; selected balance settings can be changed on the scene's
`GameManagerBehaviour` as described in the [Inspector guide](docs/interface-settings.md).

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
  can go on a ten-minute expedition for Resonance Shards; spend Shards and Marks to craft permanent relic tiers.
  One-time realm milestones award Marks, Shards, and occasional Sigils across all 17 realms.
- Progress saves automatically and on pause/quit. Up to 24 hours of offline progress is simulated on return.
  The local save and audio preferences are stored with Unity PlayerPrefs.

## Feature documentation

Each guide describes the current implementation and links to the relevant source:

- [Spirit summoning](docs/summoning.md)
- [Spirit Halls](docs/spirit-halls.md)
- [Couriers](docs/couriers.md)
- [Essence and income](docs/essence-economy.md)
- [Realms and ascension](docs/realms-ascension.md)
- [Academy upgrades](docs/upgrades.md)
- [Permanent research](docs/research.md)
- [Monthly trials and custom trial catalogs](docs/trials.md)
- [Expeditions](docs/expeditions.md)
- [Relics](docs/relics.md)
- [Academy milestones](docs/milestones.md)
- [Saving and offline progress](docs/saves-offline.md)
- [Accounts and cloud saves](docs/accounts-cloud.md)
- [Interface, settings, and sprites](docs/interface-settings.md)

## Project layout

- `Assets/Scripts/` — gameplay model, Unity behaviours, and runtime UI.
- `Assets/Scenes/Main.unity` — playable starter scene.
- `Packages/manifest.json` — Unity modules and Steamworks.NET dependency.
- `Assets/GooglePlayGames/` — Google Play Games Services Unity plugin.
- `ProjectSettings/` — editor version and build scene configuration.

`GameManagerBehaviour` coordinates the runtime simulation. Feature-specific model and UI logic
is grouped into `GameManager.<Feature>.cs` and `GameUIController.<Feature>.cs` partial scripts;
their shared state and processing remain in `GameManager.cs` and `GameUIController.cs`.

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
