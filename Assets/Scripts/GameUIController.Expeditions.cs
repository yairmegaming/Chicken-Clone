using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private static string GetRelicTitle(AcademyRelicType type)
    {
        switch (type)
        {
            case AcademyRelicType.EssenceLens:
                return "Essence Lens";
            case AcademyRelicType.CourierWayfinder:
                return "Courier Wayfinder";
            case AcademyRelicType.SummoningBell:
                return "Summoning Bell";
            default:
                return type.ToString();
        }
    }

    private static string GetRelicDescription(AcademyRelicType type)
    {
        switch (type)
        {
            case AcademyRelicType.EssenceLens:
                return "+10% Spirit Essence value per tier, compounded.";
            case AcademyRelicType.CourierWayfinder:
                return "+10% courier trips per minute per tier, compounded.";
            case AcademyRelicType.SummoningBell:
                return "+10% summoning energy recovery per tier, compounded.";
            default:
                return string.Empty;
        }
    }

    private void BuildExpeditionPage()
    {
            expeditionContent = CreatePage("Expeditions", "Spirit Expeditions & Relics");
            expeditionSummaryText = CreateTextElement(
                expeditionContent,
                "Expedition Summary",
                string.Empty,
                18,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                70f);

            Button dispatchButton = CreateButton(
                expeditionContent,
                "Dispatch Expedition",
                "Dispatch 5 Spirits",
                delegate { ShowPurchaseResult(Game.DispatchExpedition()); },
                AccentColor,
                54f);
            expeditionRefreshActions.Add(delegate
            {
                if (Game.expedition_active)
                {
                    expeditionSummaryText.text = "Five spirits are exploring. "
                        + FormatDuration(Game.expedition_seconds_remaining)
                        + " remaining. Expedition rewards: " + Game.resonance_shards + " Resonance Shards.";
                    SetButtonText(dispatchButton, "Expedition in progress");
                    dispatchButton.interactable = false;
                }
                else
                {
                    expeditionSummaryText.text = "Send five housed spirits on an expedition lasting "
                        + FormatDuration(Game.balance.expeditions.durationSeconds) + ". "
                        + "Unlocks at essence tier 3. Current spirits: " + Game.spirit_count
                        + "  |  Resonance Shards: " + Game.resonance_shards;
                    SetButtonText(dispatchButton, "Dispatch 5 Spirits");
                    dispatchButton.interactable = Game.current_essence_tier >= 3 && Game.spirit_count >= 5;
                }
            });

            foreach (AcademyRelicType type in Enum.GetValues(typeof(AcademyRelicType)))
            {
                AddRelicCard(type);
            }
    }

    private void AddRelicCard(AcademyRelicType type)
    {
            string title = GetRelicTitle(type);
            GameObject card = CreateCard(expeditionContent, title);
            Text detail = CreateTextElement(
                card.transform,
                title + " Details",
                string.Empty,
                16,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                72f);
            Button craftButton = CreateButton(
                card.transform,
                title + " Craft",
                string.Empty,
                delegate { ShowPurchaseResult(Game.CraftRelic(type)); },
                SecondaryColor,
                48f);

            expeditionRefreshActions.Add(delegate
            {
                int tier = Game.GetRelicTier(type);
                int nextTier = tier + 1;
                bool maxed = tier >= AcademyRelics.MaximumTier;
                bool locked = nextTier > Game.maximum_essence_tier_reached;
                detail.text = GetRelicDescription(type) + "\nTier " + tier + " / "
                    + AcademyRelics.MaximumTier + "  |  Current: "
                    + FormatNumber(Game.GetRelicMultiplier(type)) + "x"
                    + (maxed ? string.Empty : "  |  Next: " + Game.GetRelicMarkCost(type)
                        + " Marks, " + Game.GetRelicShardCost(type) + " Shards");
                SetButtonText(craftButton, Game.is_trial_academy ? "Crafting locked during trial"
                    : maxed ? "Maximum tier"
                    : locked ? "Unlocks at Realm " + nextTier : "Craft Tier " + nextTier);
                craftButton.interactable = !Game.is_trial_academy && !maxed && !locked
                    && Game.academy_marks >= Game.GetRelicMarkCost(type)
                    && Game.resonance_shards >= Game.GetRelicShardCost(type);
            });
    }
}
