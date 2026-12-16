# Academy milestones

The main academy earns one permanent milestone for reaching each realm from 1 through 17. Rewards
are granted automatically the first time the realm is reached, including realm 1 for a new academy.
The **Trials** tab lists each realm's reward and whether it has been earned.

## Realm rewards

With default settings, for realm `r`, the reward is `2 * r` Academy Marks and `5 * r` Resonance
Shards. Realms 4, 8, 12, and 16 also award one Awakening Sigil each. These reward rates and the
Sigil interval are editable in the [Inspector](interface-settings.md) for unclaimed milestones.
The list shows current configured rewards, not the amounts paid for previously earned milestones.

| Realm | Marks | Shards | Sigils |
| ---: | ---: | ---: | ---: |
| 1 | 2 | 5 | 0 |
| 2 | 4 | 10 | 0 |
| 3 | 6 | 15 | 0 |
| 4 | 8 | 20 | 1 |
| 5 | 10 | 25 | 0 |
| 6 | 12 | 30 | 0 |
| 7 | 14 | 35 | 0 |
| 8 | 16 | 40 | 1 |
| 9 | 18 | 45 | 0 |
| 10 | 20 | 50 | 0 |
| 11 | 22 | 55 | 0 |
| 12 | 24 | 60 | 1 |
| 13 | 26 | 65 | 0 |
| 14 | 28 | 70 | 0 |
| 15 | 30 | 75 | 0 |
| 16 | 32 | 80 | 1 |
| 17 | 34 | 85 | 0 |
| **Total** | **306** | **765** | **4** |

These are starter balance values: spending or retaining Sigils changes the separate Sigil earnings
multiplier. Marks and Shards can be spent on [relics](relics.md).

## Persistence and existing saves

Realm rewards are earned once per save, not once per ascension. An existing save receives the new
rewards for all realms previously reached when it is loaded; the earned milestones are then saved
and are not paid again. An active trial has its own academy and does not award main-academy realm
milestones.

The five original milestones for summoning 10 and 100 spirits, delivering 1,000 essence, reaching
realm 5, and ascending once remain available and keep their previously earned state. They still
each award one Mark and are displayed as **legacy milestones**. They are separate from the realm
milestones and from [monthly trial](trials.md) goals.

## Relevant code

- [AcademyMilestones.cs](../Assets/Scripts/AcademyMilestones.cs): realm reward formulas.
- [GameManager.Milestones.cs](../Assets/Scripts/GameManager.Milestones.cs): awarding, save migration, and legacy milestones.
- [GameUIController.Trials.cs](../Assets/Scripts/GameUIController.Trials.cs): milestone list.
