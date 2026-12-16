using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private static string GetResearchTitle(AcademyResearchType type)
    {
        switch (type)
        {
            case AcademyResearchType.SpiritAttunement:
                return "Spirit Attunement";
            case AcademyResearchType.EssenceAlchemy:
                return "Essence Alchemy";
            case AcademyResearchType.CourierRouting:
                return "Courier Routing";
            default:
                return type.ToString();
        }
    }

    private static string GetResearchDescription(AcademyResearchType type)
    {
        switch (type)
        {
            case AcademyResearchType.SpiritAttunement:
                return "+5% Spirit Essence generation per level";
            case AcademyResearchType.EssenceAlchemy:
                return "+5% permanent Spirit Essence value per level";
            case AcademyResearchType.CourierRouting:
                return "+5% courier trips per minute per level";
            default:
                return string.Empty;
        }
    }

    private void BuildResearchPage()
    {
            researchContent = CreatePage("Research", "Permanent Academy Research");
            Text researchSummary = CreateTextElement(
                researchContent,
                "Research Summary",
                string.Empty,
                17,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                44f);
            foreach (AcademyResearchType type in Enum.GetValues(typeof(AcademyResearchType)))
            {
                AddResearchCard(type);
            }

            researchRefreshActions.Add(delegate
            {
                researchSummary.text = "Awakening Sigils: "
                    + FormatNumber(Game.awakening_sigil_count)
                    + "  |  Research persists through essence upgrades and ascension.";
            });
    }

    private void AddResearchCard(AcademyResearchType type)
    {
            string title = GetResearchTitle(type);
            GameObject card = CreateCard(researchContent, title);
            Text detail = CreateTextElement(
                card.transform,
                title + " Details",
                string.Empty,
                16,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                34f);
            Button purchaseButton = CreateButton(
                card.transform,
                title + " Purchase",
                string.Empty,
                delegate
                {
                    UpgradePurchaseResult result = Game.PurchaseResearch(type);
                    if (result == UpgradePurchaseResult.InsufficientFunds)
                    {
                        statusText.text = "Not enough Awakening Sigils";
                    }
                    else
                    {
                        ShowPurchaseResult(result);
                    }
                },
                AccentColor,
                48f);

            researchRefreshActions.Add(delegate
            {
                int level = Game.permanent_research.GetLevel(type);
                int nextLevel = level + 1;
                int unlockedLevelCap = AcademyResearch.GetUnlockedLevelCap(Game.current_essence_tier);
                long cost = Game.permanent_research.GetNextLevelCost(type);
                detail.text = GetResearchDescription(type)
                    + "  |  Level " + level + " / " + AcademyResearch.MaximumLevel;
                if (level < AcademyResearch.MaximumLevel && nextLevel > unlockedLevelCap)
                {
                    detail.text += "  |  Next level unlocks at Realm "
                        + AcademyResearch.GetRealmRequiredForLevel(nextLevel);
                }

                SetButtonText(
                    purchaseButton,
                    Game.is_trial_academy
                        ? "Research locked during trial"
                        : level >= AcademyResearch.MaximumLevel
                        ? "Maximum level"
                        : nextLevel > unlockedLevelCap
                            ? "Unlocks at Realm " + AcademyResearch.GetRealmRequiredForLevel(nextLevel)
                            : "Research  " + cost + " Awakening Sigils");
                purchaseButton.interactable = !Game.is_trial_academy && level < AcademyResearch.MaximumLevel
                    && nextLevel <= unlockedLevelCap
                    && Game.awakening_sigil_count >= cost;
            });
    }
}
