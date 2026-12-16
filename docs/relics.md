# Relics

Craft relic tiers on the **Expeditions** tab with Academy Marks and Resonance Shards. The three
relics each have 17 permanent, sequential tiers. Tier `n` unlocks after the main academy has
reached realm `n` at least once; ascension does not remove that unlock.

| Relic | Tier 1 cost | Effect per tier |
| --- | --- | --- |
| Essence Lens | 2 Marks, 5 Shards | +10% essence sale value |
| Courier Wayfinder | 3 Marks, 10 Shards | +10% courier trips per minute |
| Summoning Bell | 4 Marks, 15 Shards | +10% summoning-energy recovery |

Each tier is crafted once. Its +10% multiplies the preceding tiers: the total multiplier at tier
`n` is `1.1^n`. For example, tiers 1 and 2 give `1.1 * 1.1 = 1.21x`, or +21%, not +20%. At tier 17
the multiplier is approximately 5.05x.

## Costs and balance

By default, for each relic's tier `n`, its Mark cost is its tier-1 Mark cost plus `floor((n - 1) / 4)`.
Its Shard cost is its tier-1 Shard cost plus `5 * (n - 1)`. For example, a tier-5 Essence Lens
costs 3 Marks and 25 Shards; a tier-17 Summoning Bell costs 8 Marks and 95 Shards. The per-tier
cost increases are editable in the [Inspector](interface-settings.md).

Crafting all 17 tiers of all three relics costs 237 Marks and 2,550 Shards. The new realm milestones
award 306 Marks and 765 Shards in total, before legacy milestones and trial rewards. More Shards
can be earned from [expeditions](expeditions.md) and [trials](trials.md). These numbers are initial
balance values and can be tuned in the Inspector.

## Saves and trials

Previously crafted relics become tier 1 without charging again. Relics and their realm unlocks
persist through realm advancement and ascension. A trial snapshots the main academy's relic tiers
when the attempt starts; later crafting does not change it, and crafting is unavailable inside
the trial.

## Relevant code

- [AcademyRelics.cs](../Assets/Scripts/AcademyRelics.cs): tier costs and multipliers.
- [GameManager.Relics.cs](../Assets/Scripts/GameManager.Relics.cs): crafting, effects, and save migration.
- [GameUIController.Expeditions.cs](../Assets/Scripts/GameUIController.Expeditions.cs): crafting controls.
