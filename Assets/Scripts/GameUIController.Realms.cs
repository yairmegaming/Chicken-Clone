using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildEssencePage()
    {
        essenceContent = CreatePage("Essence / Ascension", "Spirit Essence & Ascension");
        ClearChildren(essenceContent);

        GameObject currentEssenceCard = CreateCard(essenceContent, "Current Spirit Essence");
        essenceProgressText = CreateTextElement(
            currentEssenceCard.transform,
            "Essence Progress",
            string.Empty,
            19,
            TextColor,
            TextAnchor.MiddleLeft,
            110f);

        essenceUpgradeButton = CreateButton(
            essenceContent,
            "Upgrade Spirit Essence Tier",
            string.Empty,
            delegate
            {
                EssenceTierUpgradeResult result = Game.AdvanceEssenceTier();
                if (result == EssenceTierUpgradeResult.Upgraded)
                {
                    statusText.text = "Academy upgraded to " + Game.essenceTemplate.name;
                }
                else if (result == EssenceTierUpgradeResult.AcademyValueTooLow)
                {
                    statusText.text = "Academy value is below the next essence requirement";
                }
                else if (result == EssenceTierUpgradeResult.UpgradeUnavailable)
                {
                    statusText.text = "Realm advancement is unavailable during a trial";
                }
                else
                {
                    statusText.text = "Maximum essence tier reached";
                }
            },
            AccentColor,
            58f);

        GameObject ascensionCard = CreateCard(essenceContent, "Full Ascension");
        ascensionRewardText = CreateTextElement(
            ascensionCard.transform,
            "Ascension Reward",
            string.Empty,
            17,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            42f);
        ascensionButton = CreateButton(
            ascensionCard.transform,
            "Ascension",
            string.Empty,
            delegate
            {
                ShowPurchaseResult(Game.Ascend());
            },
            SecondaryColor,
            58f);
    }

    private void RefreshEssencePage()
    {
        if (essenceProgressText == null)
        {
            return;
        }

        int currentTier = Game.current_essence_tier;
        decimal academyValue = Game.GetAcademyValue();
        decimal requirement = Game.GetNextEssenceTierAcademyValueRequirement();
        bool maxEssenceTier = currentTier >= Essence.MaximumTier;

        essenceProgressText.text =
            "Current Spirit Essence: " + Game.essenceTemplate.name
            + "\nBase sale value: " + FormatCurrency(Game.essenceTemplate.base_value)
            + "\nTier effect: " + Game.essenceTemplate.unique_effect_description
            + "\nAcademy value: " + FormatCurrency(academyValue)
            + (maxEssenceTier
                ? "\nAll " + Essence.MaximumTier + " essence tiers reached"
                : "\nNext essence requirement: " + FormatCurrency(requirement)
                    + "  (" + FormatCurrency(Math.Max(0m, requirement - academyValue)) + " remaining)");

        if (essenceUpgradeButton != null)
        {
            SetButtonText(
                essenceUpgradeButton,
                Game.is_trial_academy
                    ? "Realm locked during trial"
                    : maxEssenceTier
                    ? "Maximum Essence Tier"
                    : "Sell Academy & Upgrade to Essence Tier " + (currentTier + 1));
            essenceUpgradeButton.interactable = !Game.is_trial_academy && !maxEssenceTier && academyValue >= requirement;
        }

        if (ascensionRewardText != null)
        {
            ascensionRewardText.text = currentTier < GameManager.MinimumEssenceTierForAscension
                ? "Unlocks at essence tier " + GameManager.MinimumEssenceTierForAscension
                : "Ascension reward: " + FormatNumber(Game.GetAwakeningSigilsForAscension())
                    + " Awakening Sigils  |  You may continue to essence tier " + Essence.MaximumTier;
        }

        if (ascensionButton != null)
        {
            SetButtonText(
                ascensionButton,
                Game.is_trial_academy
                    ? "Ascension locked during trial"
                    : currentTier < GameManager.MinimumEssenceTierForAscension
                    ? "Ascension Locked"
                    : "Ascension & Return to Essence Tier 1");
            ascensionButton.interactable = !Game.is_trial_academy
                && currentTier >= GameManager.MinimumEssenceTierForAscension;
        }
    }
}
