using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class GameUIController
{
    private Image trialProgressFill;
    private Text trialProgressLabel;

    private void BuildTrialHeader(Transform parent)
    {
        GameObject background = CreatePanel(parent, "Trial Progress", CardColor,
            new Vector2(0.66f, 0.02f), new Vector2(0.99f, 0.32f), Vector2.zero, Vector2.zero);
        trialProgressFill = CreatePanel(background.transform, "Fill", SecondaryColor,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        trialProgressFill.type = Image.Type.Filled;
        trialProgressFill.fillMethod = Image.FillMethod.Horizontal;
        trialProgressLabel = CreateAnchoredText(background.transform, "Progress", string.Empty, 14,
            TextColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        trialRefreshActions.Add(RefreshTrialHeader);
    }

    private void RefreshTrialHeader()
    {
        AcademyTrials trials = gameManagerBehaviour.main_game_manager.trials;
        if (!trials.IsActive)
        {
            trialProgressFill.fillAmount = 0f;
            trialProgressLabel.text = "No active trial";
            return;
        }

        TrialDefinition trial = trials.ActiveTrial;
        int claimed = trials.ClaimedActive;
        long goal = (claimed & 1) == 0 ? trial.firstGoal
            : (claimed & 2) == 0 ? trial.secondGoal : trial.thirdGoal;
        trialProgressFill.fillAmount = Mathf.Clamp01((float)(trials.Progress / goal));
        trialProgressLabel.text = trial.displayName + ": " + FormatNumber(trials.Progress)
            + " / " + FormatNumber(goal) + " sold  |  " + FormatDuration(trials.RemainingSeconds);
    }

    private void BuildTrialPage()
    {
        trialContent = CreatePage("Trials", "Trials & Milestones");
        CreateTextElement(trialContent, "Trial Guidance",
            "Choose a monthly trial in Settings. Each attempt has a separate academy.",
            18, TextColor, TextAnchor.MiddleLeft, 60f);
        CreateButton(trialContent, "Choose Trials", "Choose Trials in Settings",
            delegate { ShowPage("Settings"); }, AccentColor, 54f);
        Text milestoneText = CreateTextElement(trialContent, "Academy Milestones", string.Empty,
            17, MutedTextColor, TextAnchor.MiddleLeft, 100f);
        trialRefreshActions.Add(delegate
        {
            GameManager main = gameManagerBehaviour.main_game_manager;
            milestoneText.text = "Realm milestones: " + main.completed_milestones + " / " + main.total_milestones
                + "  |  Academy Marks: " + main.academy_marks
                + "\nLegacy milestones: " + main.completed_legacy_milestones
                + " / 5 - summon 10 / 100 spirits, deliver 1,000 essence, reach realm 5, ascend once.";
        });
        for (int realm = 1; realm <= Essence.MaximumTier; realm++)
        {
            int milestoneRealm = realm;
            Text detail = CreateTextElement(trialContent, "Realm " + realm + " Milestone", string.Empty,
                16, MutedTextColor, TextAnchor.MiddleLeft, 46f);
            trialRefreshActions.Add(delegate
            {
                GameManager main = gameManagerBehaviour.main_game_manager;
                long sigils = main.GetRealmMilestoneSigilReward(milestoneRealm);
                detail.text = "Reach Realm " + milestoneRealm
                    + "  |  Current reward: " + main.GetRealmMilestoneMarkReward(milestoneRealm) + " Marks, "
                    + main.GetRealmMilestoneShardReward(milestoneRealm) + " Shards"
                    + (sigils > 0 ? ", " + sigils + " Sigil" : string.Empty)
                    + "  |  " + (main.IsRealmMilestoneClaimed(milestoneRealm) ? "Earned" : "Locked");
            });
        }
    }

    private void BuildTrialSettings(Transform parent)
    {
        GameObject card = CreateCard(parent, "Monthly Trials");
        CreateTextElement(card.transform, "Title", "Monthly Trials (UTC)",
            22, AccentColor, TextAnchor.MiddleLeft, 35f);
        CreateTextElement(card.transform, "Description",
            "Five trials rotate on the first of each month. Rewards are claimed once per monthly appearance.",
            15, MutedTextColor, TextAnchor.MiddleLeft, 48f);
        Button switchButton = CreateButton(card.transform, "Switch Academy", string.Empty,
            delegate
            {
                gameManagerBehaviour.ShowTrialAcademy(!gameManagerBehaviour.viewing_trial);
                ShowPage("Academy");
            }, AccentColor, 48f);
        trialRefreshActions.Add(delegate
        {
            AcademyTrials trials = gameManagerBehaviour.main_game_manager.trials;
            switchButton.interactable = trials.IsActive;
            SetButtonText(switchButton, gameManagerBehaviour.viewing_trial
                ? "Return to Main Academy" : "Open Trial Academy");
        });

        for (int index = 0; index < 5; index++)
        {
            int slot = index;
            Text detail = CreateTextElement(card.transform, "Trial " + (index + 1), string.Empty,
                15, TextColor, TextAnchor.MiddleLeft, 66f);
            Button start = CreateButton(card.transform, "Start " + (index + 1), "Start Trial",
                delegate
                {
                    AcademyTrials trials = gameManagerBehaviour.main_game_manager.trials;
                    IList<TrialDefinition> available = trials.GetCurrentTrials(DateTime.UtcNow);
                    string error;
                    if (trials.Start(available[slot].id, DateTime.UtcNow, out error))
                    {
                        gameManagerBehaviour.ShowTrialAcademy(true);
                        statusText.text = "Trial started";
                        ShowPage("Academy");
                    }
                    else
                    {
                        statusText.text = error;
                    }
                }, SecondaryColor, 44f);
            trialRefreshActions.Add(delegate
            {
                AcademyTrials trials = gameManagerBehaviour.main_game_manager.trials;
                TrialDefinition definition = trials.GetCurrentTrials(DateTime.UtcNow)[slot];
                int claimed = trials.CurrentClaimed(definition.id, DateTime.UtcNow);
                detail.text = definition.displayName + "  |  " + FormatDuration((decimal)definition.durationHours * 3600m)
                    + "\nSell " + FormatNumber(definition.firstGoal) + " / " + FormatNumber(definition.secondGoal)
                    + " / " + FormatNumber(definition.thirdGoal)
                    + " essence  |  Rewards: " + definition.SigilReward + " Sigils, 2 Shards, 3 Marks"
                    + "  |  Claimed: " + ((claimed & 1) != 0 ? "1 " : "")
                    + ((claimed & 2) != 0 ? "2 " : "") + ((claimed & 4) != 0 ? "3" : "");
                start.interactable = !trials.IsActive && claimed != 7;
                SetButtonText(start, claimed == 7 ? "All rewards claimed" : "Start " + definition.displayName);
            });
        }
    }
}
