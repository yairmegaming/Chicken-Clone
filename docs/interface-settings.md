# Interface and settings

The starter scene's `GameManagerBehaviour` creates the model and UI at runtime; a prebuilt Canvas
is not required. Menu pages provide access to the Academy, Upgrades, Spirit Halls, Couriers,
Essence / Ascension, Research, Trials, Expeditions, and Settings.

The Academy page includes the route preview, summoning control, production, delivery, and income
information. A header progress bar displays the active trial's sold essence, next unclaimed goal,
and time remaining. The Trials page lists realm milestones and links to trial selection; the
Expeditions page provides permanent relic-tier crafting.

## Settings

- Select a monthly trial or switch between the main and active trial academies.
- Adjust master volume or mute audio; audio settings are saved separately in PlayerPrefs.
- Open lifetime statistics.
- Sign in, link accounts, and explicitly manage cloud saves.

See [trials](trials.md) and [accounts and cloud saves](accounts-cloud.md) for details.

## Gameplay balance in the Inspector

Select **Spirit Academy** in the scene and expand **Gameplay Balance** on `GameManagerBehaviour`.
Each feature has a foldout; the following values are editable (ranges are inclusive):

| Group | Settings and allowed ranges |
| --- | --- |
| Summoning | Base recovery percent per minute: 0-10,000; repeat interval: 0.01-86,400 seconds |
| Economy | Base essence per spirit per minute: 0.01-1,000,000 |
| Realms | First Academy Value: 1-1,000,000,000; requirement multiplier: 1-10; earnings per Sigil: 1-2,147,483,647 |
| Expeditions | Duration: 1-604,800 seconds |
| Spirit Halls | Base cost of a new hall: 1-1,000,000,000 |
| Couriers | Cost of a new courier: 1-1,000,000,000 |
| Upgrades | First tier's starting cost: 1-1,000,000,000 |
| Research | First-level Sigil cost: 1-1,000,000,000; cost growth: 1-1.3 |
| Relics | Extra Marks every four tiers and extra Shards per tier: each 0-1,000,000 |
| Milestones | Marks and Shards per realm: each 0-1,000,000; Sigil interval: 1-17 realms |
| Saving | Autosave interval: 1-86,400 seconds; maximum offline simulation: 0-604,800 seconds |

These are selected balance controls, not every number in the game. Existing **Trial Catalog**,
account config, and sprite fields remain separate Inspector fields. See the corresponding feature
guides for defaults, formulas, and limits.

Settings are validated and copied when Play starts. Invalid values stop initialization with a
specific error in the Unity Console; changing a field during Play does not change the running
academy. Stop and restart Play to apply edits.

Existing saved halls, couriers, upgrades, claimed rewards, spirit generation rates, and active
expedition timers remain intact. New prices and rules apply to later purchases and actions. The
base spirit-generation setting applies to new academies and after a realm reset; a loaded academy
keeps its saved rate until reset. Active trials keep the balance snapshot from when they started;
older active trials without a balance snapshot use the original defaults. Main-academy offline
simulation uses the settings selected when it is loaded.

## Assigning sprites

Select the `Spirit Academy` object in the starter scene. In its `GameManagerBehaviour` component,
use **Spirit Academy Sprites (Optional)** to assign spirit, Spirit Hall, and courier sprites.
Populate **Essence Tier Sprites** in tier order: element 0 is tier 1 and element 16 is tier 17.
Leave entries empty to use placeholders.

## Relevant code

- [GameManagerBehaviour.cs](../Assets/Scripts/GameManagerBehaviour.cs): runtime setup and Inspector fields.
- [GameUIController.cs](../Assets/Scripts/GameUIController.cs): shared UI construction and refresh.
- [GameUIController.Settings.cs](../Assets/Scripts/GameUIController.Settings.cs): settings and account controls.
- [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs): trial controls and header.
