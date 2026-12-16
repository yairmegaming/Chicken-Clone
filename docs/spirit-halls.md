# Spirit Halls

Spirit Halls house spirits after their 30-second transit. The academy starts with one tier-1 hall
with a base capacity of 250 spirits and can own up to four halls.

## Purchases and capacity

- A new hall starts at tier 1, costs a base of 100 by default, and has 250 base capacity. Its
  base purchase cost is editable in the [Inspector](interface-settings.md).
- Each hall can be upgraded through tier 20. Each tier doubles that hall's base capacity and
  its base next-tier cost.
- Buying a hall or upgrading a hall increments the same purchase counter. The actual cost is the
  applicable base cost multiplied by `1 + 0.25 * purchase counter` and the current Spirit Hall
  upgrade-cost multiplier.
- Effective total capacity is the sum of all halls' base capacities multiplied by global
  hall-capacity upgrades and the current realm's hall-capacity effect, rounded down.

Spirits in transit and on expeditions reserve space, so their slots cannot be filled before they
return. Only spirits currently in halls generate essence.

Realm advancement and ascension replace halls and spirits with the starter academy. Trial academies
have their own separate halls.

## Relevant code

- [SpiritHall.cs](../Assets/Scripts/SpiritHall.cs): base stats and tier upgrades.
- [GameManager.SpiritHalls.cs](../Assets/Scripts/GameManager.SpiritHalls.cs): purchases, costs, and effective capacity.

See [summoning](summoning.md) and [expeditions](expeditions.md).
