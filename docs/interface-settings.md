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

## Assigning sprites

Select the `Spirit Academy` object in the starter scene. In its `GameManagerBehaviour` component,
use **Spirit Academy Sprites (Optional)** to assign spirit, Spirit Hall, and courier sprites.
Populate **Essence Tier Sprites** in tier order: element 0 is tier 1 and element 16 is tier 17.
Leave entries empty to use placeholders.

## Relevant code

- [GameManagerBehaviour.cs](../Assets/Scripts/GameManagerBehaviour.cs): runtime setup and Inspector fields.
- [GameUIController.cs](../Assets/Scripts/GameUIController.cs): pages, settings, and display.
- [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs): trial controls and header.
