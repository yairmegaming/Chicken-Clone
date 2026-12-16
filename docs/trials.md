# Monthly trials

Trials run alongside the main academy rather than changing its realm. Open **Settings > Monthly
Trials** to see the current selection and start one. Only one attempt can be active at a time.

## Rotation

Five definitions are selected for each UTC calendar month. The new selection becomes available
on the first day of the month. Selection is deterministic from the month and the sorted catalog;
the same five-definition group cannot repeat either of the preceding two **recorded** months.
Individual trials can recur between groups. The game records months as they are generated; it
does not generate skipped months just to check this rule.

Only a current-month trial can be started. An attempt already running when the month changes may
continue until its deadline or completion, but its old monthly appearance cannot be restarted
afterward. The same trial appearing in a later month has a new set of rewards.

## Playing an attempt

Starting a trial creates a fresh, separate academy for the selected realm. The main academy
continues producing in the background. Use **Open Trial Academy** and **Return to Main Academy**
in Settings to switch views. The header shows sold essence, the next unclaimed goal, and remaining
time.

Each attempt snapshots the main academy's held Sigils, permanent research, crafted relic tiers,
and balance settings.
Changes to those on the main academy after starting do not affect that attempt. Money, spirits,
halls, couriers, and normal upgrades belong to the separate trial academy. Research purchases,
relic crafting, realm advancement, and ascension are unavailable there. Expeditions can run in
a qualifying trial academy, but their Shards belong to that temporary academy; they are not a
trial milestone reward transferred to the main academy.

The timer is elapsed UTC time, including while the game is closed. Trial simulation advances only
up to the deadline, rather than using the main academy's configurable offline cap (24 hours by
default). If the system clock
moves backward, progress pauses until it catches up and Unity logs a warning.

## Goals, rewards, and retries

Each trial has three increasing goals based on the **amount of essence sold**, not the currency
earned from sales. On reaching a goal, its reward is immediately awarded to the main academy:

1. `max(1, floor(realm number * (duration in minutes / 20 - realm number)))` Awakening Sigils,
   capped at the maximum supported integer.
2. 2 Resonance Shards.
3. 3 Academy Marks.

Rewards are recorded once per trial ID and monthly appearance. An attempt ends at its deadline or
once all three rewards have been claimed. If it expires earlier, retry it during the same month
with a fresh academy. Progress resets on retry, so previously reached thresholds must be passed
again, but already claimed rewards are not paid a second time.
There is currently no in-game abandon button; an unfinished attempt occupies the trial slot until
it expires or all rewards are claimed.

Local and PlayFab saves contain the rotation, claimed rewards, timer, and active trial academy.
On migration from the earlier ten-minute system, existing currencies remain, but an active old
trial is not carried over.

## Defaults and balancing

The built-in pool has 20 definitions: the 17 existing essence tiers and three starter custom
realms. Each successive default has five times the preceding base essence value. Durations decrease
linearly by default across the pool from 168 to 24 hours. The third goal is the rounded product of
duration in minutes and 250 essence per minute; the first two are integer-divided by four and two.
These are starter balance values, not a guarantee of achievable performance.

## Creating or changing trials

1. In Unity's Project window, select **Create > Spirit Academy > Trial Catalog**. The asset starts
   with the default definitions.
2. Assign the asset to **Trial Catalog** on the scene's `GameManagerBehaviour`. Leave it empty to
   use built-in defaults.
3. Edit definitions or add custom ones. Each needs a unique stable `id`, display name, positive
   `realmNumber`, an `effectTier` from 1 through 17, a positive `essenceBaseValue` using `.`
   as the decimal separator, `durationHours` from 24 through 168, and three strictly increasing
   positive integer goals.
4. Keep at least 15 definitions. Invalid catalogs are reported as errors in the Unity Console.

The custom base value and the chosen existing effect tier are independent; `realmNumber` sets the
Sigil reward formula, not the sale value or effect. Duration and goals are explicit fields: changing
the base value does **not** automatically recalculate them. Custom realms reuse an existing tier's
effect rather than defining a new effect in the catalog.

Keep IDs stable after release. A generated month's definitions and an active attempt are saved as
snapshots; editing the catalog does not change those existing snapshots.

## Changing system rules in code

- Adjust the built-in pool, initial duration curve, 250-per-minute goal baseline, or Sigil formula
  in [TrialCatalog.cs](../Assets/Scripts/TrialCatalog.cs). The catalog fields override the built-in
  definitions when an asset is assigned.
- The 24-168 hour validation limits also live in `TrialDefinition.TryValidate`; changing them
  requires changing the code, not just entering another value in the Inspector.
- Change rotation size, recent-group checks, rewards, or attempt completion in
  [AcademyTrials.cs](../Assets/Scripts/AcademyTrials.cs). A different rotation size also requires
  updating save validation and the five selection slots in
  [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs).
- Existing realm effects are defined in [Essence.cs](../Assets/Scripts/Essence.cs). Changing one
  affects its normal realm as well as trials that use it; trial-only new effects require code.

## Relevant code

- [TrialCatalog.cs](../Assets/Scripts/TrialCatalog.cs): editable definitions and defaults.
- [AcademyTrials.cs](../Assets/Scripts/AcademyTrials.cs): rotation, attempts, timers, and rewards.
- [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs): selection and progress UI.
- [GameManager.Trials.cs](../Assets/Scripts/GameManager.Trials.cs): trial academy and reward integration.

See [saving and offline progress](saves-offline.md).
