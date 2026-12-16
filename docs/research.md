# Permanent research

Research is purchased with held Awakening Sigils on the **Research** tab and survives realm
advancement and ascension. Each branch has up to 65 levels.

| Branch | Effect per level |
| --- | --- |
| Spirit Attunement | +5% spirit essence generation |
| Essence Alchemy | +5% permanent essence value |
| Courier Routing | +5% courier trips per minute |

Within each branch, the multiplier is `1 + 0.05 * level`. It multiplies other applicable upgrades,
realm effects, and relic effects.

Five levels unlock at realm 4 and five more at each subsequent realm, reaching all 65 at realm 16.
By default, the first level of each branch costs 352 Sigils. Each later level's cost is the previous
price multiplied by 1.1381 and rounded up to a whole Sigil. Both values are editable in the
[Inspector](interface-settings.md) for future purchases.

Spending Sigils reduces the number held, so their separate earnings multiplier also decreases.
Trials snapshot research and held Sigils at the start; research cannot be purchased from a trial
academy, and changes made later in the main academy do not change the ongoing attempt.

## Relevant code

- [AcademyResearch.cs](../Assets/Scripts/AcademyResearch.cs): levels, effects, and pricing.
- [GameManager.Research.cs](../Assets/Scripts/GameManager.Research.cs): research purchasing and trial snapshots.

See [realms and ascension](realms-ascension.md) and [trials](trials.md).
