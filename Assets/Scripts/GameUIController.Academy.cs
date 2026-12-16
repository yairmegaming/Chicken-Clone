using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildAcademyPage()
    {
        academyContent = CreatePage("Academy", "Your Academy");

        Transform icons = CreateHorizontalRow(academyContent, "Academy Sprites", 112f);
        academyEssenceImage = CreateIconCell(icons, "Essence", AccentColor, GetCurrentEssenceSprite());
        academySpiritImage = CreateIconCell(
            icons,
            "Spirit",
            new Color(0.95f, 0.78f, 0.36f, 1f),
            spiritSprite == null ? spiritPlaceholderSprite : spiritSprite);
        academySpiritHallImage = CreateIconCell(
            icons,
            "Spirit Halls",
            new Color(0.64f, 0.43f, 0.27f, 1f),
            spiritHallSprite == null ? spiritHallPlaceholderSprite : spiritHallSprite);
        academyCourierImage = CreateIconCell(icons, "Couriers", new Color(0.39f, 0.62f, 0.78f, 1f), courierSprite);

        BuildAcademyVisualization(academyContent);

        GameObject summary = CreateCard(academyContent, "Academy Summary");
        academySummaryText = CreateTextElement(
            summary.transform,
            "Academy Details",
            string.Empty,
            20,
            TextColor,
            TextAnchor.MiddleLeft,
            220f);

        Button summonButton = CreateButton(
            academyContent,
            "Summon Spirits",
            "Hold to summon spirits at the academy",
            null,
            AccentColor,
            76f);
        SpiritSummonButton holdHandler = summonButton.gameObject.AddComponent<SpiritSummonButton>();
        holdHandler.Initialize(gameManagerBehaviour);
    }

    private void BuildAcademyVisualization(Transform parent)
    {
        GameObject card = CreateCard(parent, "Live Academy");
        CreateTextElement(
            card.transform,
            "Academy Route Title",
            "Summoning Gate -> Spirit Hall | 30-second transit",
            18,
            TextColor,
            TextAnchor.MiddleLeft,
            32f);

        GameObject area = new GameObject(
            "2D Academy Route",
            typeof(RectTransform),
            typeof(Image),
            typeof(LayoutElement));
        area.transform.SetParent(card.transform, false);
        academyVisualArea = area.GetComponent<RectTransform>();
        Image background = area.GetComponent<Image>();
        background.sprite = placeholderSprite;
        background.color = new Color(0.28f, 0.43f, 0.30f, 1f);
        LayoutElement areaLayout = area.GetComponent<LayoutElement>();
        areaLayout.minHeight = 210f;
        areaLayout.preferredHeight = 230f;
        areaLayout.flexibleWidth = 1f;

        CreatePanel(
            academyVisualArea,
            "Spirit Path",
            new Color(0.72f, 0.58f, 0.37f, 1f),
            new Vector2(0.20f, 0.40f),
            new Vector2(0.80f, 0.58f),
            Vector2.zero,
            Vector2.zero);

        GameObject summoningGate = CreatePanel(
            academyVisualArea,
            "Summoning Gate",
            new Color(0.91f, 0.72f, 0.43f, 1f),
            new Vector2(0.035f, 0.25f),
            new Vector2(0.24f, 0.76f),
            Vector2.zero,
            Vector2.zero);
        Image summoningGateImage = summoningGate.GetComponent<Image>();
        summoningGateImage.sprite = spiritPlaceholderSprite;
        summoningGateImage.preserveAspect = true;
        summoningGateImage.color = new Color(1f, 0.88f, 0.65f, 1f);

        GameObject spiritHall = CreatePanel(
            academyVisualArea,
            "Spirit Hall Building",
            new Color(0.61f, 0.40f, 0.25f, 1f),
            new Vector2(0.76f, 0.25f),
            new Vector2(0.965f, 0.76f),
            Vector2.zero,
            Vector2.zero);
        Image spiritHallImage = spiritHall.GetComponent<Image>();
        spiritHallImage.sprite = spiritHallSprite == null ? spiritHallPlaceholderSprite : spiritHallSprite;
        spiritHallImage.preserveAspect = true;
        spiritHallImage.color = Color.white;

        CreateAnchoredText(
            academyVisualArea,
            "Summoning Gate Label",
            "SUMMONING GATE",
            15,
            TextColor,
            TextAnchor.MiddleCenter,
            new Vector2(0.035f, 0.77f),
            new Vector2(0.24f, 0.96f),
            Vector2.zero,
            Vector2.zero);
        spiritsInTransitText = CreateAnchoredText(
            academyVisualArea,
            "Transit Spirit Count",
            "IN TRANSIT: 0",
            15,
            TextColor,
            TextAnchor.MiddleCenter,
            new Vector2(0.30f, 0.72f),
            new Vector2(0.70f, 0.96f),
            Vector2.zero,
            Vector2.zero);
        spiritsInHallText = CreateAnchoredText(
            academyVisualArea,
            "Spirit Hall Spirit Count",
            "IN HALL: 0",
            14,
            TextColor,
            TextAnchor.MiddleCenter,
            new Vector2(0.76f, 0.06f),
            new Vector2(0.965f, 0.24f),
            Vector2.zero,
            Vector2.zero);
    }

    private void RefreshAcademyVisualization()
    {
        if (academyVisualArea == null)
        {
            return;
        }

        spiritsInTransitText.text = "IN TRANSIT: " + Game.pending_spirit_count;
        spiritsInHallText.text = "IN HALL: " + Game.spirit_count;
        activeAcademySpiritVisuals.Clear();

        int visibleIndex = 0;
        foreach (Spirit spirit in Game.spirits_in_transit)
        {
            if (visibleIndex >= MaximumVisibleSpiritsPerArea)
            {
                break;
            }

            RectTransform visual = GetOrCreateAcademySpiritVisual(spirit);
            decimal progress = 1m - spirit.remaining_transit_seconds / GameManager.SpiritTransitSeconds;
            progress = Math.Max(0m, Math.Min(1m, progress));
            float x = 0.22f + 0.56f * (float)progress;
            float y = 0.43f + (visibleIndex % 3) * 0.065f;
            PositionAcademyVisual(visual, x, y, 28f);
            activeAcademySpiritVisuals.Add(spirit);
            visibleIndex++;
        }

        visibleIndex = 0;
        foreach (Spirit spirit in Game.spirits)
        {
            if (visibleIndex >= MaximumVisibleSpiritsPerArea)
            {
                break;
            }

            RectTransform visual = GetOrCreateAcademySpiritVisual(spirit);
            float x = 0.775f + (visibleIndex % 4) * 0.043f;
            float y = 0.34f + (visibleIndex / 4) * 0.062f;
            PositionAcademyVisual(visual, x, y, 21f);
            activeAcademySpiritVisuals.Add(spirit);
            visibleIndex++;
        }

        staleAcademySpiritVisuals.Clear();
        foreach (KeyValuePair<Spirit, RectTransform> visual in academySpiritVisuals)
        {
            if (!activeAcademySpiritVisuals.Contains(visual.Key))
            {
                staleAcademySpiritVisuals.Add(visual.Key);
            }
        }

        foreach (Spirit spirit in staleAcademySpiritVisuals)
        {
            Destroy(academySpiritVisuals[spirit].gameObject);
            academySpiritVisuals.Remove(spirit);
        }
    }

    private RectTransform GetOrCreateAcademySpiritVisual(Spirit spirit)
    {
        RectTransform visual;
        if (academySpiritVisuals.TryGetValue(spirit, out visual))
        {
            return visual;
        }

        GameObject spiritObject = new GameObject(
            "Spirit",
            typeof(RectTransform),
            typeof(Image));
        spiritObject.transform.SetParent(academyVisualArea, false);
        Image image = spiritObject.GetComponent<Image>();
        image.sprite = spiritSprite == null ? spiritPlaceholderSprite : spiritSprite;
        image.preserveAspect = true;
        visual = spiritObject.GetComponent<RectTransform>();
        academySpiritVisuals.Add(spirit, visual);
        return visual;
    }

    private static void PositionAcademyVisual(RectTransform visual, float x, float y, float size)
    {
        Vector2 anchor = new Vector2(x, y);
        visual.anchorMin = anchor;
        visual.anchorMax = anchor;
        visual.pivot = new Vector2(0.5f, 0.5f);
        visual.anchoredPosition = Vector2.zero;
        visual.sizeDelta = new Vector2(size, size);
    }

    private void RefreshAcademyPage()
    {
        if (academyEssenceImage != null)
        {
            Sprite currentEssenceSprite = GetCurrentEssenceSprite();
            academyEssenceImage.sprite = currentEssenceSprite == null ? placeholderSprite : currentEssenceSprite;
            academyEssenceImage.color = currentEssenceSprite == null ? AccentColor : Color.white;
        }

        if (academySummaryText != null)
        {
            academySummaryText.text =
                Game.essenceTemplate.name + "  |  Essence value "
                + FormatCurrency(Game.GetEssenceSaleValue())
                + "\nSpirits in Spirit Halls " + Game.spirit_count
                + "  |  Transit " + Game.pending_spirit_count
                + "\nSpirit Halls " + Game.spiritHalls.Count + " / 4"
                + "  |  Couriers " + Game.couriers.Count + " / " + Game.GetMaximumCourierCount()
                + "\nGeneration " + FormatNumber(Game.GetEssenceProductionPerMinute()) + " / min"
                + "  |  Delivered " + FormatNumber(Game.GetEssenceDeliveredPerMinute()) + " / min"
                + "\nEarnings " + FormatCurrency(Game.GetRevenuePerMinute()) + " / min"
                + "\nSummoning energy " + FormatNumber(Game.available_summoning_energy)
                + " / " + FormatNumber(Game.maximum_summoning_energy)
                + "\nAcademy value " + FormatCurrency(Game.GetAcademyValue());
        }

        RefreshAcademyVisualization();
    }
}
