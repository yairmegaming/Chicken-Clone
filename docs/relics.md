# Relics

Craft relics on the **Expeditions** tab using Academy Marks and Resonance Shards. Each relic can
be crafted once and permanently multiplies its stat:

| Relic | Marks | Shards | Effect |
| --- | ---: | ---: | --- |
| Essence Lens | 2 | 5 | +10% essence sale value |
| Courier Wayfinder | 3 | 10 | +10% courier trips per minute |
| Summoning Bell | 4 | 15 | +10% summoning-energy recovery |

Crafted relics survive realm advancement and ascension. Marks come from one-time academy
[milestones](milestones.md) and trial rewards; Shards come from
[expeditions](expeditions.md) and trial rewards.

An attempt snapshots relics owned by the main academy when it starts; later crafting does not change
that attempt. Relics cannot be crafted inside a trial academy.

## Relevant code

- [GameManager.cs](../Assets/Scripts/GameManager.cs): costs, crafting, and effects.
- [AcademyProgression.cs](../Assets/Scripts/AcademyProgression.cs): relic types and saved data.
