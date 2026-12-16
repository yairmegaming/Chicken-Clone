using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildSpiritHallPage()
    {
        if (spiritHallContent == null)
        {
            spiritHallContent = CreatePage("Spirit Halls", "Spirit Halls");
        }
        ClearChildren(spiritHallContent);
        spiritHallRefreshActions.Clear();

        GameObject purchaseCard = CreateCard(spiritHallContent, "Buy a Spirit Hall");
        Text purchaseDetails = CreateTextElement(
            purchaseCard.transform,
            "Spirit Hall Purchase Details",
            "Spirit Halls increase your spirit capacity",
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);
        Button buySpiritHallButton = CreateButton(
            purchaseCard.transform,
            "Buy Spirit Hall",
            string.Empty,
            delegate { ShowPurchaseResult(Game.BuySpiritHall()); },
            AccentColor,
            52f);
        spiritHallRefreshActions.Add(delegate
        {
            decimal cost = Game.GetSpiritHallPurchaseCost();
            bool canBuy = Game.spiritHalls.Count < 4;
            purchaseDetails.text = "Owned " + Game.spiritHalls.Count + " / 4"
                + "  |  Total capacity " + Game.GetEffectiveSpiritHallCapacity();
            SetButtonText(buySpiritHallButton, canBuy ? "Buy Spirit Hall  " + FormatCurrency(cost) : "Maximum Spirit Halls reached");
            buySpiritHallButton.interactable = canBuy && Game.money >= cost;
        });

        for (int index = 0; index < Game.spiritHalls.Count; index++)
        {
            AddSpiritHallCard(index);
        }
    }

    private void AddSpiritHallCard(int spiritHallIndex)
    {
        SpiritHall spiritHall = Game.spiritHalls[spiritHallIndex];
        GameObject card = CreateCard(spiritHallContent, spiritHall.name);
        Text detail = CreateTextElement(
            card.transform,
            "Spirit Hall Details",
            string.Empty,
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);
        Button upgradeButton = CreateButton(
            card.transform,
            "Upgrade Spirit Hall",
            string.Empty,
            delegate { ShowPurchaseResult(Game.UpgradeSpiritHallTier(spiritHallIndex)); },
            SecondaryColor,
            50f);

        spiritHallRefreshActions.Add(delegate
        {
            SpiritHall current = Game.spiritHalls[spiritHallIndex];
            bool maxed = current.spirit_hall_tier >= SpiritHall.MaximumTier;
            detail.text = "Tier " + current.spirit_hall_tier
                + "  |  Capacity " + current.capacity
                + "  |  Next base cost " + FormatCurrency(current.upgrade_cost);
            if (maxed)
            {
                SetButtonText(upgradeButton, "Maximum tier");
                upgradeButton.interactable = false;
                return;
            }

            decimal cost = Game.GetSpiritHallTierUpgradeCost(spiritHallIndex);
            SetButtonText(upgradeButton, "Upgrade Spirit Hall  " + FormatCurrency(cost));
            upgradeButton.interactable = Game.money >= cost;
        });
    }
}
