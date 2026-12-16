using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildCourierPage()
    {
        if (courierContent == null)
        {
            courierContent = CreatePage("Couriers", "Couriers");
        }
        ClearChildren(courierContent);
        courierRefreshActions.Clear();

        GameObject purchaseCard = CreateCard(courierContent, "Buy a Courier");
        Text purchaseDetails = CreateTextElement(
            purchaseCard.transform,
            "Courier Purchase Details",
            string.Empty,
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);
        Button buyCourierButton = CreateButton(
            purchaseCard.transform,
            "Buy Courier",
            string.Empty,
            delegate { ShowPurchaseResult(Game.BuyCourier()); },
            AccentColor,
            52f);
        courierRefreshActions.Add(delegate
        {
            decimal cost = Game.GetCourierPurchaseCost();
            int limit = Game.GetMaximumCourierCount();
            bool canBuy = Game.couriers.Count < limit;
            purchaseDetails.text = "Owned " + Game.couriers.Count + " / " + limit
                + "  |  Essence delivery capacity " + FormatNumber(Game.GetCourierCapacityPerMinute()) + " / min";
            SetButtonText(buyCourierButton, canBuy ? "Buy Courier  " + FormatCurrency(cost) : "Maximum couriers reached");
            buyCourierButton.interactable = canBuy && Game.money >= cost;
        });

        for (int index = 0; index < Game.couriers.Count; index++)
        {
            AddCourierCard(index);
        }
    }

    private void AddCourierCard(int courierIndex)
    {
        Courier courier = Game.couriers[courierIndex];
        GameObject card = CreateCard(courierContent, courier.name);
        Text detail = CreateTextElement(
            card.transform,
            "Courier Details",
            string.Empty,
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            54f);
        Button upgradeButton = CreateButton(
            card.transform,
            "Upgrade Courier",
            string.Empty,
            delegate { ShowPurchaseResult(Game.UpgradeCourierTier(courierIndex)); },
            SecondaryColor,
            50f);
        Button tierElevenButton = CreateButton(
            card.transform,
            "Upgrade Tier 11 Capacity",
            string.Empty,
            delegate { ShowPurchaseResult(Game.UpgradeTier11CourierCapacity(courierIndex)); },
            AccentColor,
            50f);

        courierRefreshActions.Add(delegate
        {
            Courier current = Game.couriers[courierIndex];
            decimal effectivePayload = current.capacity * Game.GetCourierCapacityMultiplier();
            decimal effectiveTripsPerMinute = current.trips_per_minute * Game.GetCourierSpeedMultiplier();
            detail.text = "Tier " + current.courier_tier
                + "  |  Payload " + FormatNumber(effectivePayload) + " / trip"
                + "  |  Trips " + FormatNumber(effectiveTripsPerMinute) + " / min";

            bool maxed = current.courier_tier >= Courier.MaximumTier;
            if (maxed)
            {
                SetButtonText(upgradeButton, "Maximum courier tier");
                upgradeButton.interactable = false;
            }
            else
            {
                decimal cost = Game.GetCourierTierUpgradeCost(courierIndex);
                SetButtonText(upgradeButton, "Upgrade courier  " + FormatCurrency(cost));
                upgradeButton.interactable = Game.money >= cost;
            }

            bool isTierEleven = current.courier_tier == Courier.MaximumTier;
            int maximumCapacityLevel = Game.GetTier11CourierLevelUnlock().maximum_courier_level;
            decimal capacityCost = Game.GetTier11CourierCapacityUpgradeCost();
            bool capacityMaxed = current.tier11_capacity_level >= maximumCapacityLevel;
            tierElevenButton.gameObject.SetActive(isTierEleven);
            if (isTierEleven)
            {
                SetButtonText(
                    tierElevenButton,
                    capacityMaxed
                        ? "Capacity level " + current.tier11_capacity_level + " / " + maximumCapacityLevel
                        : "Capacity level " + current.tier11_capacity_level + " / " + maximumCapacityLevel
                            + "  " + FormatCurrency(capacityCost));
                tierElevenButton.interactable = !capacityMaxed && Game.money >= capacityCost;
            }
        });
    }
}
