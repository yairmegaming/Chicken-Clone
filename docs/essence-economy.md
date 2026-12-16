# Essence and income

Housed spirits generate the current realm's essence. A spirit's base generation rate is one
essence per minute by default; upgrades, research, and realm effects modify that rate. The base
rate for new academies and resets is editable in the [Inspector](interface-settings.md). Spirits in transit or
on expeditions do not produce essence.

## Production and sales

```text
production per minute = housed spirits * effective generation per spirit
delivered per minute  = min(production per minute, courier capacity per minute)
earnings per minute   = delivered per minute * current essence sale value
```

The model sells continuously; it does not accumulate a separate inventory of undelivered essence.
Sales increase spendable money, earnings since ascension, lifetime earnings, and lifetime essence
delivered. Purchases reduce money and increase academy spending.

## Essence value

Tier 1 starts at 0.25 currency per essence. Each next tier multiplies base value by five. Value
upgrades, research, realm effects, the Essence Lens relic, and held Awakening Sigils affect sale
value. Each held Sigil doubles the multiplier, subject to numeric saturation.

While at least one spirit is travelling, purchased Transit Resonance upgrades add a temporary
sale-value multiplier. This temporary bonus is excluded from Academy Value. The Academy tab shows
the current sale value, generation, delivery, and earnings per minute.

## Relevant code

- [Essence.cs](../Assets/Scripts/Essence.cs): realm values and effects.
- [GameManager.Economy.cs](../Assets/Scripts/GameManager.Economy.cs): production, delivery, value, and sales.
- [GameUIController.Academy.cs](../Assets/Scripts/GameUIController.Academy.cs): Academy display.

See [couriers](couriers.md), [upgrades](upgrades.md), and [realms and ascension](realms-ascension.md).
