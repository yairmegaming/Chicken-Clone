# Realms and ascension

The main academy has 17 essence tiers, also called realms. Advancing sells and resets the current
academy into the next tier, which has a higher base essence value.

## Academy Value and advancement

```text
Academy Value = current academy spending
              + (housed + travelling + expedition spirits) * 1% of permanent essence value
```

Permanent value includes ordinary value multipliers and held Sigils, but not temporary Transit
Resonance. By default, the tier-1-to-2 requirement is 10,000 Academy Value; each subsequent
requirement is five times the preceding one. Both are editable in the [Inspector](interface-settings.md).
Tier 17 is the maximum.

Advancement resets money, spirits, halls, couriers, standard upgrades, energy, and any expedition.
It preserves held Sigils, earnings since ascension, research, relics, Marks, Shards, lifetime
statistics, and trial state.

## Realm effects

Only the current realm's listed effect applies:

| Tier | Effect |
| --- | --- |
| 3 | +10% spirit essence generation |
| 6 | +10% courier trips per minute |
| 9 | +10% essence value |
| 12 | +10% Spirit Hall capacity |
| 15 | +10% summoning-energy recovery |
| 17 | +10% generation, value, and delivery |

Other tiers have no unique effect. Every tier still multiplies the preceding tier's base essence
value by five.

## Ascension

Ascension unlocks at tier 4 and returns the main academy to tier 1. By default it awards
`floor(gross earnings since last ascension / 1,000,000)` Awakening Sigils, then resets that earnings
counter. The earnings-per-Sigil threshold is editable in the Inspector. There is no minimum reward,
so an eligible ascension can award zero.

Held Sigils each double the earnings multiplier. Spending them on research reduces the held-Sigil
multiplier. Research, crafted relics, Marks, Shards, lifetime statistics, and trial state persist
through ascension. Realm advancement and ascension are disabled inside trial academies.

## Relevant code

- [GameManager.Realms.cs](../Assets/Scripts/GameManager.Realms.cs): Academy Value, resets, and Sigils.
- [Essence.cs](../Assets/Scripts/Essence.cs): base values and realm effects.

See [research](research.md) and [trials](trials.md).
