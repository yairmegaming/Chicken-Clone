# Academy milestones

Five one-time academy milestones each award one Academy Mark automatically:

1. Summon 10 spirits in total.
2. Summon 100 spirits in total.
3. Deliver 1,000 essence in total.
4. Reach essence tier 5.
5. Ascend once.

The **Trials** tab shows how many academy milestones have been earned and the current Mark balance.
Milestone completion and lifetime totals survive realm advancement and ascension. Marks can be
spent on [relics](relics.md).

These are distinct from the three sold-essence goals in each [monthly trial](trials.md). Trial
milestone rewards are tracked separately for each monthly appearance.

## Relevant code

- [GameManager.cs](../Assets/Scripts/GameManager.cs): milestone checks and rewards.
- [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs): milestone summary.
