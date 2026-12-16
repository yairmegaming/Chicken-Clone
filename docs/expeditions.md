# Expeditions

At essence tier 3 or higher, dispatch five **housed** spirits from the **Expeditions** tab. Only one
expedition can run at a time. By default it takes ten minutes and, when completed, returns the spirits and
awards `5 * current essence tier` Resonance Shards.
The duration for newly dispatched expeditions is editable in the [Inspector](interface-settings.md).

While away, the five spirits do not produce essence, but they continue to reserve hall capacity and
count toward Academy Value. An expedition advances during offline simulation; the main academy's
normal offline limit applies. Realm advancement and ascension cancel the expedition without its
reward, as they reset the academy.

An eligible trial academy can dispatch its own expedition, but its Shards stay in the temporary
trial academy. Trial milestone rewards are awarded separately to the main academy.

## Relevant code

- [GameManager.Expeditions.cs](../Assets/Scripts/GameManager.Expeditions.cs): dispatch, timing, rewards, and capacity.
- [GameUIController.Expeditions.cs](../Assets/Scripts/GameUIController.Expeditions.cs): expedition controls.

See [relics](relics.md) and [trials](trials.md).
