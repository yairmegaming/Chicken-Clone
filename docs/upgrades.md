# Academy upgrades

The **Upgrades** tab contains 13 tiers of money-purchased offers. Offers affect essence value,
essence generation, courier speed, courier capacity, Spirit Hall capacity, or Spirit Hall
upgrade cost. Not every stat appears in every tier; tier 7 includes an offer combining essence
value and generation.

## Unlocking tiers

Tier 1 is available initially. To unlock a later tier, at least 75% of the offers in **each**
earlier tier must have been purchased, rounded up to a whole offer. An offer counts after its
first purchase, not only when maxed. Special offers count toward the threshold where present.

## Standard offer tracks

Each standard offer has two independently purchased tracks:

- **Percentage:** each level adds five percentage points to that offer, up to 20 levels.
- **Multiplier:** the unpurchased value is `1x`; purchased levels give `2x`, `4x`, `6x`, and
  so on, with a maximum level of `max(1, floor(tier / 2))`.

The percentage and multiplier tracks are multiplied together. Contributions from applicable
offers in different unlocked tiers multiply together as well.

By default, the starting price for either track in tier `t` is `100 * 5^(t - 1)`; the first-tier
base price is editable in the [Inspector](interface-settings.md). Each percentage-track
purchase multiplies that track's next price by 1.25; each multiplier-track purchase multiplies
its next price by 2.5.

## Special offers

Special offers include courier licenses, Transit Resonance, summoning capacity, summoning recovery,
and tier-11 courier-level unlocks. Availability and costs are defined in the catalog.
Transit Resonance applies only while a spirit is in transit.

Standard and special academy upgrades reset on realm advancement and ascension. Research and relics
are separate permanent systems. Trials have their own ordinary upgrade progress.

## Relevant code

- [Upgrades.cs](../Assets/Scripts/Upgrades.cs): offer catalog, prices, effects, and unlock rules.
- [GameManager.Upgrades.cs](../Assets/Scripts/GameManager.Upgrades.cs): purchases and academy spending.

See [summoning](summoning.md), [couriers](couriers.md), and [research](research.md).
