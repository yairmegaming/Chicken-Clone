using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildUpgradePage()
    {
        if (upgradeContent == null)
        {
            upgradeContent = CreatePage("Upgrades", "Academy Upgrades");
        }
        ClearChildren(upgradeContent);
        upgradeRefreshActions.Clear();

        int tier = Game.upgrades.upgrade_tier;
        if (selectedUpgradeTier < 1 || selectedUpgradeTier > tier)
        {
            selectedUpgradeTier = tier;
        }

        Transform tierSelector = CreateHorizontalRow(upgradeContent, "Upgrade Tier Selector", 48f);
        Button previousTierButton = CreateButton(
            tierSelector,
            "Previous Upgrade Tier",
            "Previous Tier",
            delegate
            {
                selectedUpgradeTier--;
                BuildUpgradePage();
            },
            SecondaryColor,
            44f);
        Text selectedTierText = CreateTextElement(
            tierSelector,
            "Selected Upgrade Tier",
            string.Empty,
            18,
            TextColor,
            TextAnchor.MiddleCenter,
            40f);
        Button nextTierButton = CreateButton(
            tierSelector,
            "Next Upgrade Tier",
            "Next Tier",
            delegate
            {
                selectedUpgradeTier++;
                BuildUpgradePage();
            },
            SecondaryColor,
            44f);
        SetButtonText(previousTierButton, "Previous Tier");
        SetButtonText(nextTierButton, "Next Tier");
        previousTierButton.interactable = selectedUpgradeTier > 1;
        nextTierButton.interactable = selectedUpgradeTier < tier;
        selectedTierText.text = "Upgrade Tier " + selectedUpgradeTier + " / " + tier + " unlocked";

        CreateTextElement(
            upgradeContent,
            "Upgrade Tier Heading",
            "Upgrade offers",
            22,
            TextColor,
            TextAnchor.MiddleLeft,
            36f);

        foreach (TierUpgrade upgrade in Game.GetUpgradesForTier(selectedUpgradeTier))
        {
            AddTierUpgradeCard(upgrade);
        }

        AddSpecialUpgradeCards(selectedUpgradeTier);
    }

    private void AddTierUpgradeCard(TierUpgrade upgrade)
    {
        int tier = upgrade.tier;
        UpgradeType type = upgrade.type;
        GameObject card = CreateCard(upgradeContent, GetUpgradeName(type));
        Text detail = CreateTextElement(
            card.transform,
            "Upgrade Value",
            string.Empty,
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);
        Transform buttons = CreateHorizontalRow(card.transform, "Purchase Options", 54f);
        Button percentageButton = CreateButton(
            buttons,
            "Percentage Upgrade",
            string.Empty,
            delegate
            {
                ShowPurchaseResult(Game.PurchaseUpgrade(tier, type, UpgradeTrack.Percentage));
            },
            SecondaryColor,
            50f);
        Button multiplierButton = CreateButton(
            buttons,
            "Multiplier Upgrade",
            string.Empty,
            delegate
            {
                ShowPurchaseResult(Game.PurchaseUpgrade(tier, type, UpgradeTrack.Multiplier));
            },
            AccentColor,
            50f);

        upgradeRefreshActions.Add(delegate
        {
            TierUpgrade current = Game.upgrades.GetUpgradeForTier(tier, type);
            if (current == null)
            {
                return;
            }

            detail.text = "Percentage " + current.bonus_percentage_display
                + "  |  Multiplier " + current.x_multiplier_display;

            decimal percentageCost = current.GetNextLevelCost(UpgradeTrack.Percentage);
            bool percentageMaxed = current.is_percentage_max_level;
            SetButtonText(
                percentageButton,
                percentageMaxed
                    ? "Percentage MAX"
                    : "Buy " + current.next_bonus_percentage_display + "  " + FormatCurrency(percentageCost));
            percentageButton.interactable = !percentageMaxed && Game.money >= percentageCost;

            decimal multiplierCost = current.GetNextLevelCost(UpgradeTrack.Multiplier);
            bool multiplierMaxed = current.is_multiplier_max_level;
            SetButtonText(
                multiplierButton,
                multiplierMaxed
                    ? "Multiplier MAX"
                    : "Buy " + current.next_x_multiplier_display + "  " + FormatCurrency(multiplierCost));
            multiplierButton.interactable = !multiplierMaxed && Game.money >= multiplierCost;
        });
    }

    private void AddSpecialUpgradeCards(int tier)
    {
        CourierLicenseUpgrade slotUpgrade = Game.upgrades.GetCourierLicenseUpgrade(tier);
        if (slotUpgrade != null)
        {
            AddSpecialUpgradeCard(
                "Courier Slots",
                delegate
                {
                    return "Extra courier slots unlocked: " + slotUpgrade.level
                        + " / " + slotUpgrade.maximum_level;
                },
                delegate { return slotUpgrade.is_max_level; },
                delegate { return slotUpgrade.next_level_cost; },
                delegate { ShowPurchaseResult(Game.PurchaseCourierLicenseUpgrade(tier)); });
        }

        TransitResonanceUpgrade resonanceUpgrade = Game.upgrades.GetTransitResonanceUpgrade(tier);
        if (resonanceUpgrade != null)
        {
            AddSpecialUpgradeCard(
                "Transit Essence Bonus",
                delegate { return "Essences are worth +" + resonanceUpgrade.bonus_amount + "x while spirits are in transit"; },
                delegate { return resonanceUpgrade.is_purchased; },
                delegate { return resonanceUpgrade.cost; },
                delegate { ShowPurchaseResult(Game.PurchaseTransitResonanceUpgrade(tier)); });
        }

        SummoningCapacityUpgrade capacityUpgrade =
            Game.upgrades.GetSummoningCapacityUpgrade(tier);
        if (capacityUpgrade != null)
        {
            AddSpecialUpgradeCard(
                "Spirit Summon Capacity",
                delegate { return "Summon pool capacity +" + capacityUpgrade.bonus_percentage + "%"; },
                delegate { return capacityUpgrade.is_purchased; },
                delegate { return capacityUpgrade.cost; },
                delegate { ShowPurchaseResult(Game.PurchaseSummoningCapacityUpgrade(tier)); });
        }

        SummoningRecoveryUpgrade recoveryUpgrade =
            Game.upgrades.GetSummoningRecoveryUpgrade(tier);
        if (recoveryUpgrade != null)
        {
            AddSpecialUpgradeCard(
                "Spirit Summon Recovery",
                delegate
                {
                    return "Summon recovery +" + recoveryUpgrade.bonus_percentage_per_minute
                        + "% of base capacity per minute";
                },
                delegate { return recoveryUpgrade.is_purchased; },
                delegate { return recoveryUpgrade.cost; },
                delegate { ShowPurchaseResult(Game.PurchaseSummoningRecoveryUpgrade(tier)); });
        }

        if (tier == 11)
        {
            Tier11CourierLevelUnlock levelUnlock = Game.GetTier11CourierLevelUnlock();
            AddSpecialUpgradeCard(
                "Tier-11 Courier Capacity Levels",
                delegate
                {
                    return "Maximum courier capacity level: "
                        + levelUnlock.maximum_courier_level
                        + " / " + Tier11CourierLevelUnlock.MaximumCapacityLevels;
                },
                delegate { return levelUnlock.is_max_level; },
                delegate { return levelUnlock.next_level_cost; },
                delegate { ShowPurchaseResult(Game.PurchaseTier11CourierLevelUnlock()); });
        }
    }

    private void AddSpecialUpgradeCard(
        string title,
        Func<string> detailText,
        Func<bool> isComplete,
        Func<decimal> getCost,
        Action purchase)
    {
        GameObject card = CreateCard(upgradeContent, title);
        Text detail = CreateTextElement(
            card.transform,
            title + " Details",
            string.Empty,
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);
        Button button = CreateButton(
            card.transform,
            title + " Purchase",
            string.Empty,
            purchase,
            AccentColor,
            50f);

        upgradeRefreshActions.Add(delegate
        {
            detail.text = detailText();
            bool complete = isComplete();
            decimal cost = getCost();
            SetButtonText(
                button,
                complete ? "Purchased / Maxed" : "Buy  " + FormatCurrency(cost));
            button.interactable = !complete && Game.money >= cost;
        });
    }

    private static string GetUpgradeName(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.EssenceValue:
                return "Essence Value";
            case UpgradeType.EssenceGenerationRate:
                return "Spirit Essence Generation";
            case UpgradeType.EssenceValueAndGenerationRate:
                return "Essence Value + Generation";
            case UpgradeType.CourierSpeed:
                return "Courier Speed";
            case UpgradeType.CourierCapacity:
                return "Courier Capacity";
            case UpgradeType.SpiritHallCapacity:
                return "Spirit Hall Capacity";
            case UpgradeType.SpiritHallUpgradeCost:
                return "Spirit Hall Cost Reduction";
            default:
                return type.ToString();
        }
    }
}
