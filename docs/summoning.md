# Spirit summoning

## How it works

With default settings, on the **Academy** tab, press and hold **Summon Spirits**. A successful summon costs one summoning
energy and sends a spirit from the gate to a Spirit Hall. The first summon can happen immediately;
while held, the game attempts another every 0.5 seconds. Each spirit takes 30 seconds to arrive.
Only housed spirits produce essence.

Summoning stops producing new spirits when there is less than one energy or no hall capacity.
Housed spirits, spirits in transit, and spirits on an expedition all reserve capacity. Releasing
the button or moving the pointer away stops the hold.

## Energy

The base pool holds 250 energy and recovers 25% of that base per minute, or 62.5 energy per minute.
Recovery stops at the current maximum. Capacity upgrades add 50%, 150%, and 300% of the base pool
at upgrade tiers 3, 6, and 9 respectively, for a combined maximum bonus of 500%.
Recovery upgrades at tiers 4, 7, and 10 add 25, 50, and 100 percentage points of the **base**
capacity per minute. Realm effects and the Summoning Bell relic can further multiply recovery.
The base recovery and repeat interval are editable in the [Inspector](interface-settings.md).

Energy recovers during simulated offline progress, but the game does not keep the summon button
held after loading. Realm advancement and ascension reset the pool to its base capacity.

## Relevant code

- [GameManager.Summoning.cs](../Assets/Scripts/GameManager.Summoning.cs): summoning, energy, transit, and arrivals.
- [SpiritSummonButton.cs](../Assets/Scripts/SpiritSummonButton.cs): hold input.
- [Upgrades.cs](../Assets/Scripts/Upgrades.cs): capacity and recovery offers.

See also [Spirit Halls](spirit-halls.md) and [essence and income](essence-economy.md).
