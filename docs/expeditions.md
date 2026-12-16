# Expeditions

At essence tier 3 or higher, dispatch five **housed** spirits from the **Expeditions** tab. Only one
expedition can run at a time. It takes ten minutes and, when completed, returns the spirits and
awards `5 * current essence tier` Resonance Shards.

While away, the five spirits do not produce essence, but they continue to reserve hall capacity and
count toward Academy Value. An expedition advances during offline simulation; the main academy's
normal offline limit applies. Realm advancement and ascension cancel the expedition without its
reward, as they reset the academy.

An eligible trial academy can dispatch its own expedition, but its Shards stay in the temporary
trial academy. Trial milestone rewards are awarded separately to the main academy.

## Relevant code

- [GameManager.cs](../Assets/Scripts/GameManager.cs): dispatch, timing, rewards, and capacity.
- [GameUIController.cs](../Assets/Scripts/GameUIController.cs): expedition controls.

See [relics](relics.md) and [trials](trials.md).
