using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds and refreshes the game's screen-space menus using Unity UI at runtime.
/// </summary>
[AddComponentMenu("Spirit Academy/Game UI Controller")]
public class GameUIController : MonoBehaviour
{
    private const int MaximumVisibleSpiritsPerArea = 24;

    // Shared palette for the generated panels, cards, buttons, and text.
    private static readonly Color BackgroundColor = new Color(0.08f, 0.12f, 0.10f, 1f);
    private static readonly Color PanelColor = new Color(0.15f, 0.21f, 0.17f, 1f);
    private static readonly Color CardColor = new Color(0.20f, 0.28f, 0.22f, 1f);
    private static readonly Color AccentColor = new Color(0.87f, 0.67f, 0.28f, 1f);
    private static readonly Color SecondaryColor = new Color(0.31f, 0.48f, 0.39f, 1f);
    private static readonly Color TextColor = new Color(0.96f, 0.95f, 0.88f, 1f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.78f, 0.71f, 1f);

    // These callbacks update dynamic purchase cards without rebuilding the whole Canvas.
    private readonly List<Action> upgradeRefreshActions = new List<Action>();
    private readonly List<Action> spiritHallRefreshActions = new List<Action>();
    private readonly List<Action> courierRefreshActions = new List<Action>();
    private readonly List<Action> researchRefreshActions = new List<Action>();
    private readonly List<Action> trialRefreshActions = new List<Action>();
    private readonly List<Action> expeditionRefreshActions = new List<Action>();

    // Scene references and generated UI are populated by Initialize.
    private GameManagerBehaviour gameManagerBehaviour;
    private Sprite spiritSprite;
    private Sprite[] essenceTierSprites;
    private Sprite spiritHallSprite;
    private Sprite courierSprite;
    private Sprite placeholderSprite;
    private Sprite spiritPlaceholderSprite;
    private Sprite spiritHallPlaceholderSprite;
    private Font uiFont;

    private RectTransform canvasRoot;
    private RectTransform bodyRoot;
    private Transform academyContent;
    private Transform upgradeContent;
    private Transform spiritHallContent;
    private Transform courierContent;
    private Transform essenceContent;
    private Transform researchContent;
    private Transform trialContent;
    private Transform expeditionContent;
    private Transform settingsContent;
    private readonly Dictionary<string, GameObject> pages = new Dictionary<string, GameObject>();

    private Text moneyText;
    private Text awakeningSigilText;
    private Text essenceHeaderText;
    private Text academyValueHeaderText;
    private Text statusText;
    private Text academySummaryText;
    private RectTransform academyVisualArea;
    private Text spiritsInTransitText;
    private Text spiritsInHallText;
    private readonly Dictionary<Spirit, RectTransform> academySpiritVisuals =
        new Dictionary<Spirit, RectTransform>();
    private readonly HashSet<Spirit> activeAcademySpiritVisuals = new HashSet<Spirit>();
    private readonly List<Spirit> staleAcademySpiritVisuals = new List<Spirit>();
    private Image academyEssenceImage;
    private Image academySpiritImage;
    private Image academySpiritHallImage;
    private Image academyCourierImage;
    private Text essenceProgressText;
    private Button essenceUpgradeButton;
    private Button ascensionButton;
    private Text ascensionRewardText;
    private Text trialSummaryText;
    private Text expeditionSummaryText;
    private Text lifetimeStatsText;
    private Text accountStatusText;
    private GameObject lifetimeStatsOverlay;
    private Slider audioVolumeSlider;
    private Button muteButton;
    private Button signInSteamButton;
    private Button signInGoogleButton;
    private Button signOutButton;
    private Button linkSteamButton;
    private Button linkGoogleButton;
    private Button refreshCloudButton;
    private Button loadCloudButton;
    private Button uploadCloudButton;
    private PlayFabAccountService accountService;

    private bool audioMuted;
    private float savedAudioVolume = 1f;
    private int displayedUpgradeTier = -1;
    private int displayedSpiritHallCount = -1;
    private int displayedCourierCount = -1;
    private int displayedEssenceTier = -1;
    private int selectedUpgradeTier = -1;

    private GameManager Game
    {
        get { return gameManagerBehaviour.game_manager; }
    }

    /// <summary>Creates the Canvas, pages, controls, and first UI state.</summary>
    public void Initialize(
        GameManagerBehaviour managerBehaviour,
        Sprite spirit,
        Sprite[] essenceSprites,
        Sprite spiritHall,
        Sprite courier)
    {
        if (managerBehaviour == null || managerBehaviour.game_manager == null)
        {
            throw new ArgumentNullException("managerBehaviour");
        }

        gameManagerBehaviour = managerBehaviour;
        accountService = managerBehaviour.account_service;
        savedAudioVolume = PlayerPrefs.GetFloat("SpiritAcademy.AudioVolume", 1f);
        audioMuted = PlayerPrefs.GetInt("SpiritAcademy.AudioMuted", 0) != 0;
        AudioListener.volume = audioMuted ? 0f : savedAudioVolume;
        spiritSprite = spirit;
        essenceTierSprites = essenceSprites;
        spiritHallSprite = spiritHall;
        courierSprite = courier;
        placeholderSprite = CreatePlaceholderSprite();
        spiritPlaceholderSprite = CreateSpiritPlaceholderSprite();
        spiritHallPlaceholderSprite = CreateSpiritHallPlaceholderSprite();
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
        {
            uiFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
        }

        EnsureEventSystem();
        BuildInterface();
        RebuildDataPages();
        ShowPage("Academy");
        RefreshAll();
    }

    public void ShowStatusMessage(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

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

    private static string GetTrialTitle(AcademyTrialType type)
    {
        switch (type)
        {
            case AcademyTrialType.Earnings:
                return "Earnings Trial";
            case AcademyTrialType.EssenceDelivery:
                return "Delivery Trial";
            case AcademyTrialType.Summoning:
                return "Summoning Trial";
            default:
                return type.ToString();
        }
    }

    private static string GetTrialDescription(AcademyTrialType type)
    {
        switch (type)
        {
            case AcademyTrialType.Earnings:
                return "Earn the target amount before the timer expires.";
            case AcademyTrialType.EssenceDelivery:
                return "Deliver the target amount of Spirit Essence.";
            case AcademyTrialType.Summoning:
                return "Summon the target number of spirits.";
            default:
                return string.Empty;
        }
    }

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
                return "Permanent +10% Spirit Essence value.";
            case AcademyRelicType.CourierWayfinder:
                return "Permanent +10% courier trips per minute.";
            case AcademyRelicType.SummoningBell:
                return "Permanent +10% summoning energy recovery.";
            default:
                return string.Empty;
        }
    }

    // --- Frame refresh and dynamic page construction ---
    private void Update()
    {
        if (gameManagerBehaviour == null || gameManagerBehaviour.game_manager == null)
        {
            return;
        }

        if (displayedUpgradeTier != Game.upgrades.upgrade_tier
            || displayedSpiritHallCount != Game.spiritHalls.Count
            || displayedCourierCount != Game.couriers.Count
            || displayedEssenceTier != Game.current_essence_tier)
        {
            RebuildDataPages();
        }

        RefreshAll();
    }

    // --- Canvas, navigation, and menu pages ---
    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject(
            "Spirit Academy Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot = canvasObject.GetComponent<RectTransform>();
        Stretch(canvasRoot, null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CreatePanel(
            canvasRoot,
            "Background",
            BackgroundColor,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        BuildHeader(canvasRoot);
        BuildBody(canvasRoot);
        BuildNavigation(canvasRoot);
        BuildAcademyPage();
        BuildUpgradePage();
        BuildSpiritHallPage();
        BuildCourierPage();
        BuildEssencePage();
        BuildResearchPage();
        BuildTrialPage();
        BuildExpeditionPage();
        BuildSettingsPage();
        BuildLifetimeStatsOverlay(canvasRoot);
    }

    private void BuildHeader(Transform parent)
    {
        GameObject header = CreatePanel(
            parent,
            "Status Bar",
            PanelColor,
            new Vector2(0f, 0.88f),
            Vector2.one,
            new Vector2(18f, 4f),
            new Vector2(-18f, -12f));

        moneyText = CreateAnchoredText(
            header.transform,
            "Money",
            string.Empty,
            24,
            TextColor,
            TextAnchor.MiddleLeft,
            new Vector2(0f, 0.35f),
            new Vector2(0.28f, 1f),
            new Vector2(18f, 0f),
            Vector2.zero);
        awakeningSigilText = CreateAnchoredText(
            header.transform,
            "Awakening Sigils",
            string.Empty,
            22,
            AccentColor,
            TextAnchor.MiddleCenter,
            new Vector2(0.28f, 0.35f),
            new Vector2(0.50f, 1f),
            Vector2.zero,
            Vector2.zero);
        essenceHeaderText = CreateAnchoredText(
            header.transform,
            "Essence Tier",
            string.Empty,
            20,
            TextColor,
            TextAnchor.MiddleCenter,
            new Vector2(0.50f, 0.35f),
            new Vector2(0.73f, 1f),
            Vector2.zero,
            Vector2.zero);
        academyValueHeaderText = CreateAnchoredText(
            header.transform,
            "Academy Value",
            string.Empty,
            20,
            TextColor,
            TextAnchor.MiddleRight,
            new Vector2(0.73f, 0.35f),
            Vector2.one,
            Vector2.zero,
            new Vector2(-18f, 0f));
        statusText = CreateAnchoredText(
            header.transform,
            "Status",
            "Welcome to your academy",
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            new Vector2(0f, 0f),
            Vector2.one,
            new Vector2(18f, 0f),
            new Vector2(-18f, 0f));
    }

    private void BuildBody(Transform parent)
    {
        GameObject body = new GameObject("Pages", typeof(RectTransform));
        body.transform.SetParent(parent, false);
        bodyRoot = body.GetComponent<RectTransform>();
        Stretch(
            bodyRoot,
            parent,
            new Vector2(0.025f, 0.13f),
            new Vector2(0.975f, 0.87f),
            Vector2.zero,
            Vector2.zero);
    }

    private void BuildNavigation(Transform parent)
    {
        GameObject navigation = CreatePanel(
            parent,
            "Navigation",
            PanelColor,
            new Vector2(0.025f, 0.02f),
            new Vector2(0.975f, 0.115f),
            Vector2.zero,
            Vector2.zero);

        string[] labels =
        {
            "Academy", "Upgrades", "Spirit Halls", "Couriers",
            "Essence / Ascension", "Research", "Trials", "Expeditions", "Settings"
        };
        for (int index = 0; index < labels.Length; index++)
        {
            string pageName = labels[index];
            Button button = CreateButton(
                navigation.transform,
                pageName + " Tab",
                pageName,
                delegate { ShowPage(pageName); },
                SecondaryColor,
                60f);

            RectTransform rect = button.GetComponent<RectTransform>();
            float width = 1f / labels.Length;
            Stretch(
                rect,
                navigation.transform,
                new Vector2(index * width, 0f),
                new Vector2((index + 1) * width, 1f),
                new Vector2(4f, 4f),
                new Vector2(-4f, -4f));
        }
    }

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

    private void BuildUpgradePage()
    {
        upgradeContent = CreatePage("Upgrades", "Academy Upgrades");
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

    private void BuildSpiritHallPage()
    {
        spiritHallContent = CreatePage("Spirit Halls", "Spirit Halls");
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

    private void BuildCourierPage()
    {
        courierContent = CreatePage("Couriers", "Couriers");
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
                    level >= AcademyResearch.MaximumLevel
                        ? "Maximum level"
                        : nextLevel > unlockedLevelCap
                            ? "Unlocks at Realm " + AcademyResearch.GetRealmRequiredForLevel(nextLevel)
                            : "Research  " + cost + " Awakening Sigils");
                purchaseButton.interactable = level < AcademyResearch.MaximumLevel
                    && nextLevel <= unlockedLevelCap
                    && Game.awakening_sigil_count >= cost;
            });
    }

    private void BuildTrialPage()
    {
            trialContent = CreatePage("Trials", "Academy Trials & Milestones");
            trialSummaryText = CreateTextElement(
                trialContent,
                "Trial Status",
                string.Empty,
                18,
                AccentColor,
                TextAnchor.MiddleLeft,
                52f);

            foreach (AcademyTrialType type in Enum.GetValues(typeof(AcademyTrialType)))
            {
                AddTrialCard(type);
            }

            Text milestoneText = CreateTextElement(
                trialContent,
                "Academy Milestones",
                string.Empty,
                17,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                70f);
            trialRefreshActions.Add(delegate
            {
                milestoneText.text = "Milestones earned: " + Game.completed_milestones
                    + " / " + Game.total_milestones
                    + "  |  Academy Marks: " + Game.academy_marks
                    + "\nMilestones: summon 10 / 100 spirits, deliver 1,000 essence, reach essence tier 5, ascend once.";
                if (Game.trial_state == AcademyTrialState.Active)
                {
                    AcademyTrialType activeType = (AcademyTrialType)Game.active_trial_type;
                    trialSummaryText.text = GetTrialTitle(activeType)
                        + " in progress: " + FormatNumber(Game.trial_progress)
                        + " / " + FormatNumber(Game.GetTrialTarget(activeType))
                        + "  |  " + FormatDuration(Game.trial_seconds_remaining) + " remaining";
                }
                else if (Game.trial_state == AcademyTrialState.Completed)
                {
                    trialSummaryText.text = "Trial complete! You earned an Academy Mark.";
                }
                else if (Game.trial_state == AcademyTrialState.Failed)
                {
                    trialSummaryText.text = "Trial time expired. Start another when ready.";
                }
                else
                {
                    trialSummaryText.text = "Complete a timed solo trial to earn an Academy Mark.";
                }
            });
    }

    private void AddTrialCard(AcademyTrialType type)
    {
            string title = GetTrialTitle(type);
            GameObject card = CreateCard(trialContent, title);
            Text detail = CreateTextElement(
                card.transform,
                title + " Details",
                string.Empty,
                16,
                MutedTextColor,
                TextAnchor.MiddleLeft,
                34f);
            Button startButton = CreateButton(
                card.transform,
                title + " Start",
                "Start Trial",
                delegate { ShowPurchaseResult(Game.StartTrial(type)); },
                SecondaryColor,
                48f);

            trialRefreshActions.Add(delegate
            {
                decimal target = Game.GetTrialTarget(type);
                detail.text = GetTrialDescription(type) + "  |  Goal: " + FormatNumber(target)
                    + "  |  Time limit: 10 minutes";
                bool anotherTrialActive = Game.trial_state == AcademyTrialState.Active;
                SetButtonText(
                    startButton,
                    anotherTrialActive && Game.active_trial_type == (int)type
                        ? "Trial in progress"
                        : "Start Trial");
                startButton.interactable = !anotherTrialActive;
            });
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
                    expeditionSummaryText.text = "Send five housed spirits on a 10-minute expedition. "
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
                34f);
            Button craftButton = CreateButton(
                card.transform,
                title + " Craft",
                string.Empty,
                delegate { ShowPurchaseResult(Game.CraftRelic(type)); },
                SecondaryColor,
                48f);

            expeditionRefreshActions.Add(delegate
            {
                bool crafted = Game.IsRelicCrafted(type);
                detail.text = GetRelicDescription(type)
                    + "  |  Cost: " + Game.GetRelicMarkCost(type) + " Academy Marks, "
                    + Game.GetRelicShardCost(type) + " Resonance Shards";
                SetButtonText(craftButton, crafted ? "Crafted" : "Craft Relic");
                craftButton.interactable = !crafted
                    && Game.academy_marks >= Game.GetRelicMarkCost(type)
                    && Game.resonance_shards >= Game.GetRelicShardCost(type);
            });
    }

    private void BuildSettingsPage()
    {
        settingsContent = CreatePage("Settings", "Settings");

        GameObject audioCard = CreateCard(settingsContent, "Audio");
        CreateTextElement(
            audioCard.transform,
            "Audio Description",
            "Master volume affects all game audio",
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);

        audioVolumeSlider = CreateSlider(audioCard.transform);
        audioVolumeSlider.value = savedAudioVolume;
        audioVolumeSlider.onValueChanged.AddListener(SetAudioVolume);

        muteButton = CreateButton(
            audioCard.transform,
            "Mute Audio",
            "Mute",
            ToggleAudioMute,
            SecondaryColor,
            50f);

        CreateButton(
            settingsContent,
            "Open Lifetime Stats",
            "View Lifetime Stats",
            delegate
            {
                lifetimeStatsOverlay.SetActive(true);
                RefreshLifetimeStats();
            },
            AccentColor,
            56f);

        GameObject accountCard = CreateCard(settingsContent, "Account and Cloud Saves");
        accountStatusText = CreateTextElement(
            accountCard.transform,
            "Account Status",
            GetAccountStatus(),
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            42f);
        CreateTextElement(
            accountCard.transform,
            "Cloud Save Guidance",
            "Cloud saves are private to your PlayFab account. Choose explicitly before replacing this device's save.",
            14,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            48f);
        signInSteamButton = CreateButton(
            accountCard.transform,
            "Sign In With Steam",
            "Sign in with Steam",
            delegate
            {
                accountService.BeginSteamSignIn(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        signInGoogleButton = CreateButton(
            accountCard.transform,
            "Sign In With Google",
            "Sign in with Google",
            delegate
            {
                accountService.BeginGoogleSignIn(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        signOutButton = CreateButton(
            accountCard.transform,
            "Sign Out",
            "Sign out on this device",
            delegate
            {
                accountService.SignOut(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        linkSteamButton = CreateButton(
            accountCard.transform,
            "Link Steam Account",
            "Link Steam to this account",
            delegate
            {
                accountService.BeginSteamLink(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        linkGoogleButton = CreateButton(
            accountCard.transform,
            "Link Google Account",
            "Link Google to this account",
            delegate
            {
                accountService.BeginGoogleLink(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        refreshCloudButton = CreateButton(
            accountCard.transform,
            "Refresh Cloud Save",
            "Check cloud save",
            delegate
            {
                accountService.RefreshCloudSave(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        loadCloudButton = CreateButton(
            accountCard.transform,
            "Load Cloud Save",
            "Load cloud save on this device",
            delegate
            {
                accountService.LoadCloudSave(Game, OnAccountRequestCompleted);
            },
            AccentColor,
            48f);
        uploadCloudButton = CreateButton(
            accountCard.transform,
            "Upload Local Save",
            "Replace cloud save with this device",
            delegate
            {
                accountService.UploadLocalSave(Game, OnAccountRequestCompleted);
            },
            AccentColor,
            48f);
    }

    private void BuildLifetimeStatsOverlay(Transform parent)
    {
        lifetimeStatsOverlay = CreatePanel(
            parent,
            "Lifetime Stats Overlay",
            new Color(0.02f, 0.03f, 0.025f, 0.90f),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        GameObject card = CreatePanel(
            lifetimeStatsOverlay.transform,
            "Lifetime Stats Card",
            PanelColor,
            new Vector2(0.18f, 0.14f),
            new Vector2(0.82f, 0.86f),
            Vector2.zero,
            Vector2.zero);
        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 20, 20);
        layout.spacing = 12f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        CreateTextElement(
            card.transform,
            "Lifetime Stats Title",
            "Lifetime Stats",
            28,
            AccentColor,
            TextAnchor.MiddleCenter,
            48f);
        lifetimeStatsText = CreateTextElement(
            card.transform,
            "Lifetime Stats Values",
            string.Empty,
            19,
            TextColor,
            TextAnchor.UpperLeft,
            250f);
        CreateButton(
            card.transform,
            "Close Lifetime Stats",
            "Close",
            delegate { lifetimeStatsOverlay.SetActive(false); },
            SecondaryColor,
            50f);

        lifetimeStatsOverlay.SetActive(false);
    }

    // --- Reusable UI element factories ---
    private Transform CreatePage(string pageName, string title)
    {
        GameObject page = CreatePanel(
            bodyRoot,
            pageName + " Page",
            PanelColor,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);
        pages.Add(pageName, page);

        CreateAnchoredText(
            page.transform,
            pageName + " Title",
            title,
            27,
            AccentColor,
            TextAnchor.MiddleLeft,
            new Vector2(0f, 0.87f),
            Vector2.one,
            new Vector2(22f, 0f),
            new Vector2(-22f, 0f));

        Transform content = CreateScrollContent(page.transform);
        GameObject scrollObject = content.parent.parent.gameObject;
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        Stretch(
            scrollRect,
            page.transform,
            Vector2.zero,
            new Vector2(1f, 0.87f),
            new Vector2(10f, 8f),
            new Vector2(-10f, -2f));

        page.SetActive(false);
        return content;
    }

    private Transform CreateScrollContent(Transform parent)
    {
        GameObject scrollObject = new GameObject(
            "Scroll View",
            typeof(RectTransform),
            typeof(ScrollRect));
        scrollObject.transform.SetParent(parent, false);

        GameObject viewportObject = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(Image),
            typeof(Mask));
        viewportObject.transform.SetParent(scrollObject.transform, false);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        Stretch(viewportRect, scrollObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.sprite = placeholderSprite;
        viewportImage.color = new Color(1f, 1f, 1f, 0.035f);
        viewportObject.GetComponent<Mask>().showMaskGraphic = false;

        GameObject contentObject = new GameObject("Content", typeof(RectTransform));
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        return contentObject.transform;
    }

    private GameObject CreateCard(Transform parent, string name)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);
        Image image = card.GetComponent<Image>();
        image.sprite = placeholderSprite;
        image.color = CardColor;

        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 10, 10);
        layout.spacing = 7f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        LayoutElement element = card.AddComponent<LayoutElement>();
        element.minHeight = 72f;
        return card;
    }

    private Transform CreateHorizontalRow(Transform parent, string name, float height)
    {
        GameObject row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        LayoutElement element = row.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.flexibleWidth = 1f;
        return row.transform;
    }

    private Image CreateIconCell(Transform parent, string label, Color tint, Sprite sprite)
    {
        GameObject cell = new GameObject(label + " Icon", typeof(RectTransform));
        cell.transform.SetParent(parent, false);
        VerticalLayoutGroup layout = cell.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        cell.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject iconObject = new GameObject(label + " Sprite", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(cell.transform, false);
        Image icon = iconObject.GetComponent<Image>();
        icon.preserveAspect = true;
        icon.sprite = sprite == null ? placeholderSprite : sprite;
        icon.color = sprite == null ? tint : Color.white;
        iconObject.AddComponent<LayoutElement>().preferredHeight = 64f;

        CreateTextElement(
            cell.transform,
            label + " Label",
            label,
            14,
            MutedTextColor,
            TextAnchor.MiddleCenter,
            25f);
        return icon;
    }

    private GameObject CreatePanel(
        Transform parent,
        string name,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        Stretch(rect, parent, anchorMin, anchorMax, offsetMin, offsetMax);
        Image image = panel.GetComponent<Image>();
        image.sprite = placeholderSprite;
        image.color = color;
        return panel;
    }

    private Text CreateTextElement(
        Transform parent,
        string name,
        string value,
        int fontSize,
        Color color,
        TextAnchor alignment,
        float preferredHeight)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        ConfigureText(text, value, fontSize, color, alignment);
        LayoutElement element = textObject.GetComponent<LayoutElement>();
        element.preferredHeight = preferredHeight;
        element.flexibleWidth = 1f;
        return text;
    }

    private Text CreateAnchoredText(
        Transform parent,
        string name,
        string value,
        int fontSize,
        Color color,
        TextAnchor alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        ConfigureText(text, value, fontSize, color, alignment);
        Stretch(
            textObject.GetComponent<RectTransform>(),
            parent,
            anchorMin,
            anchorMax,
            offsetMin,
            offsetMax);
        return text;
    }

    private void ConfigureText(Text text, string value, int fontSize, Color color, TextAnchor alignment)
    {
        text.font = uiFont;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
    }

    private Button CreateButton(
        Transform parent,
        string name,
        string label,
        Action onClick,
        Color color,
        float preferredHeight)
    {
        GameObject buttonObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = placeholderSprite;
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(color.r, color.g, color.b, 0.42f);
        button.colors = colors;

        LayoutElement element = buttonObject.GetComponent<LayoutElement>();
        element.preferredHeight = preferredHeight;
        element.minHeight = preferredHeight;
        element.flexibleWidth = 1f;

        Text text = CreateAnchoredText(
            buttonObject.transform,
            "Label",
            label,
            17,
            TextColor,
            TextAnchor.MiddleCenter,
            Vector2.zero,
            Vector2.one,
            new Vector2(8f, 4f),
            new Vector2(-8f, -4f));
        text.fontStyle = FontStyle.Bold;

        if (onClick != null)
        {
            button.onClick.AddListener(delegate { onClick(); });
        }

        return button;
    }

    private Slider CreateSlider(Transform parent)
    {
        GameObject sliderObject = new GameObject(
            "Master Volume Slider",
            typeof(RectTransform),
            typeof(Image),
            typeof(Slider),
            typeof(LayoutElement));
        sliderObject.transform.SetParent(parent, false);
        Image background = sliderObject.GetComponent<Image>();
        background.sprite = placeholderSprite;
        background.color = new Color(0.07f, 0.10f, 0.08f, 1f);

        LayoutElement element = sliderObject.GetComponent<LayoutElement>();
        element.preferredHeight = 34f;
        element.flexibleWidth = 1f;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        Stretch(
            fillArea.GetComponent<RectTransform>(),
            sliderObject.transform,
            new Vector2(0f, 0.25f),
            new Vector2(1f, 0.75f),
            new Vector2(8f, 0f),
            new Vector2(-8f, 0f));

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Stretch(fillRect, fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImage = fillObject.GetComponent<Image>();
        fillImage.sprite = placeholderSprite;
        fillImage.color = AccentColor;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        Stretch(
            handleArea.GetComponent<RectTransform>(),
            sliderObject.transform,
            Vector2.zero,
            Vector2.one,
            new Vector2(10f, 0f),
            new Vector2(-10f, 0f));

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(24f, 30f);
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.sprite = placeholderSprite;
        handleImage.color = TextColor;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        return slider;
    }

    // --- UI state refresh and user actions ---
    private void RefreshAll()
    {
        RefreshHeader();
        RefreshAcademyPage();
        RefreshEssencePage();
        RunRefreshActions(upgradeRefreshActions);
        RunRefreshActions(spiritHallRefreshActions);
        RunRefreshActions(courierRefreshActions);
        RunRefreshActions(researchRefreshActions);
        RunRefreshActions(trialRefreshActions);
        RunRefreshActions(expeditionRefreshActions);
        RefreshLifetimeStats();
        if (muteButton != null)
        {
            SetButtonText(muteButton, audioMuted ? "Unmute Audio" : "Mute Audio");
        }

        RefreshAccountControls();
    }

    private string GetAccountStatus()
    {
        return accountService == null
            ? "Account service is unavailable."
            : accountService.AccountStatus;
    }

    private void OnAccountRequestCompleted(bool success, string message)
    {
        if (accountStatusText != null)
        {
            accountStatusText.text = GetAccountStatus();
        }

        ShowStatusMessage(message);
        RefreshAccountControls();
    }

    private void RefreshAccountControls()
    {
        if (accountService == null)
        {
            return;
        }

        if (accountStatusText != null)
        {
            accountStatusText.text = accountService.AccountStatus;
        }

        bool signedIn = accountService.IsSignedIn;
        bool ready = signedIn && !accountService.IsBusy;
        if (signInSteamButton != null)
        {
            signInSteamButton.interactable = !signedIn && !accountService.IsBusy;
        }

        if (signInGoogleButton != null)
        {
            signInGoogleButton.interactable = !signedIn && !accountService.IsBusy;
        }

        if (signOutButton != null)
        {
            signOutButton.interactable = signedIn && !accountService.IsBusy;
        }

        if (linkSteamButton != null)
        {
            linkSteamButton.interactable = ready;
        }

        if (linkGoogleButton != null)
        {
            linkGoogleButton.interactable = ready;
        }

        if (refreshCloudButton != null)
        {
            refreshCloudButton.interactable = ready;
        }

        if (loadCloudButton != null)
        {
            loadCloudButton.interactable = ready && accountService.HasCloudSave;
        }

        if (uploadCloudButton != null)
        {
            uploadCloudButton.interactable = ready;
        }
    }

    private void RefreshHeader()
    {
        moneyText.text = "Money  " + FormatCurrency(Game.money);
        awakeningSigilText.text = "Awakening Sigils  " + FormatNumber(Game.awakening_sigil_count);
        essenceHeaderText.text = Game.essenceTemplate.name + "  "
            + FormatCurrency(Game.essenceTemplate.base_value);
        academyValueHeaderText.text = "Academy Value  " + FormatCurrency(Game.GetAcademyValue());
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
                maxEssenceTier
                    ? "Maximum Essence Tier"
                    : "Sell Academy & Upgrade to Essence Tier " + (currentTier + 1));
            essenceUpgradeButton.interactable = !maxEssenceTier && academyValue >= requirement;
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
                currentTier < GameManager.MinimumEssenceTierForAscension
                    ? "Ascension Locked"
                    : "Ascension & Return to Essence Tier 1");
            ascensionButton.interactable = currentTier >= GameManager.MinimumEssenceTierForAscension;
        }
    }

    private void RefreshLifetimeStats()
    {
        if (lifetimeStatsText == null || lifetimeStatsOverlay == null || !lifetimeStatsOverlay.activeSelf)
        {
            return;
        }

        lifetimeStatsText.text =
            "Lifetime earnings: " + FormatCurrency(Game.lifetime_earnings)
            + "\nLifetime Spirit Essence delivered: " + FormatNumber(Game.lifetime_essence_delivered)
            + "\nLifetime spirits summoned: " + FormatNumber(Game.lifetime_spirits_summoned)
            + "\nLifetime academy spending: " + FormatCurrency(Game.lifetime_academy_spending)
            + "\nAscensions: " + FormatNumber(Game.lifetime_ascensions)
            + "\nAwakening Sigils: " + FormatNumber(Game.awakening_sigil_count)
            + "\nHighest essence tier: " + Game.maximum_essence_tier_reached
            + "\nAcademy Marks: " + Game.academy_marks
            + "\nResonance Shards: " + Game.resonance_shards
            + "\nTime played: " + FormatDuration(Game.lifetime_playtime_seconds);
    }

    private void RebuildDataPages()
    {
        BuildUpgradePage();
        BuildSpiritHallPage();
        BuildCourierPage();

        displayedUpgradeTier = Game.upgrades.upgrade_tier;
        displayedSpiritHallCount = Game.spiritHalls.Count;
        displayedCourierCount = Game.couriers.Count;
        displayedEssenceTier = Game.current_essence_tier;
    }

    private void RunRefreshActions(List<Action> actions)
    {
        for (int index = 0; index < actions.Count; index++)
        {
            actions[index]();
        }
    }

    private void ShowPage(string pageName)
    {
        foreach (KeyValuePair<string, GameObject> page in pages)
        {
            page.Value.SetActive(page.Key == pageName);
        }
    }

    private void ShowPurchaseResult(UpgradePurchaseResult result)
    {
        switch (result)
        {
            case UpgradePurchaseResult.Purchased:
                statusText.text = "Purchase complete";
                break;
            case UpgradePurchaseResult.TierLocked:
                statusText.text = "This upgrade tier is locked";
                break;
            case UpgradePurchaseResult.UpgradeUnavailable:
                statusText.text = "This upgrade is unavailable";
                break;
            case UpgradePurchaseResult.MaxLevelReached:
                statusText.text = "Maximum level reached";
                break;
            case UpgradePurchaseResult.InsufficientFunds:
                statusText.text = "Not enough money";
                break;
            case UpgradePurchaseResult.InsufficientSpirits:
                statusText.text = "You need more spirits in the Spirit Halls";
                break;
            default:
                statusText.text = "Purchase failed";
                break;
        }
    }

    private void SetAudioVolume(float volume)
    {
        savedAudioVolume = volume;
        PlayerPrefs.SetFloat("SpiritAcademy.AudioVolume", savedAudioVolume);
        if (!audioMuted)
        {
            AudioListener.volume = volume;
        }

        PlayerPrefs.Save();
    }

    private void ToggleAudioMute()
    {
        audioMuted = !audioMuted;
        PlayerPrefs.SetInt("SpiritAcademy.AudioMuted", audioMuted ? 1 : 0);
        AudioListener.volume = audioMuted ? 0f : audioVolumeSlider.value;
        SetButtonText(muteButton, audioMuted ? "Unmute Audio" : "Mute Audio");
        PlayerPrefs.Save();
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("Event System");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private Sprite GetCurrentEssenceSprite()
    {
        int spriteIndex = Game.current_essence_tier - 1;
        if (essenceTierSprites == null || spriteIndex < 0 || spriteIndex >= essenceTierSprites.Length)
        {
            return null;
        }

        return essenceTierSprites[spriteIndex];
    }

    private static Sprite CreatePlaceholderSprite()
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateSpiritPlaceholderSprite()
    {
        const int size = 24;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels(new Color[size * size]);

        Color featherColor = new Color(0.98f, 0.78f, 0.24f, 1f);
        Color wingColor = new Color(1f, 0.90f, 0.48f, 1f);
        Color beakColor = new Color(0.95f, 0.35f, 0.12f, 1f);
        Color eyeColor = new Color(0.12f, 0.10f, 0.08f, 1f);
        DrawEllipse(texture, 10, 10, 7, 5, featherColor);
        DrawEllipse(texture, 17, 16, 4, 4, featherColor);
        DrawEllipse(texture, 9, 10, 3, 2, wingColor);
        texture.SetPixel(15, 20, beakColor);
        texture.SetPixel(16, 21, beakColor);
        texture.SetPixel(18, 17, eyeColor);
        texture.SetPixel(21, 16, beakColor);
        texture.SetPixel(22, 16, beakColor);
        texture.SetPixel(9, 3, beakColor);
        texture.SetPixel(15, 3, beakColor);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateSpiritHallPlaceholderSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels(new Color[size * size]);

        Color wallColor = new Color(0.72f, 0.48f, 0.28f, 1f);
        Color roofColor = new Color(0.48f, 0.20f, 0.14f, 1f);
        Color doorColor = new Color(0.27f, 0.15f, 0.10f, 1f);
        Color windowColor = new Color(0.98f, 0.83f, 0.43f, 1f);

        for (int x = 6; x <= 25; x++)
        {
            for (int y = 4; y <= 17; y++)
            {
                texture.SetPixel(x, y, wallColor);
            }
        }

        for (int y = 17; y <= 28; y++)
        {
            int halfWidth = 11 - (y - 17);
            for (int x = 16 - halfWidth; x <= 16 + halfWidth; x++)
            {
                texture.SetPixel(x, y, roofColor);
            }
        }

        for (int x = 13; x <= 18; x++)
        {
            for (int y = 4; y <= 12; y++)
            {
                texture.SetPixel(x, y, doorColor);
            }
        }

        texture.SetPixel(9, 12, windowColor);
        texture.SetPixel(10, 12, windowColor);
        texture.SetPixel(22, 12, windowColor);
        texture.SetPixel(23, 12, windowColor);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f));
    }

    private static void DrawEllipse(
        Texture2D texture,
        int centerX,
        int centerY,
        int radiusX,
        int radiusY,
        Color color)
    {
        for (int x = centerX - radiusX; x <= centerX + radiusX; x++)
        {
            for (int y = centerY - radiusY; y <= centerY + radiusY; y++)
            {
                double normalizedX = (double)(x - centerX) / radiusX;
                double normalizedY = (double)(y - centerY) / radiusY;
                if (normalizedX * normalizedX + normalizedY * normalizedY <= 1d)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }
    }

    private static void ClearChildren(Transform parent)
    {
        for (int index = parent.childCount - 1; index >= 0; index--)
        {
            Destroy(parent.GetChild(index).gameObject);
        }
    }

    private static void Stretch(
        RectTransform rect,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        if (parent != null && rect.parent != parent)
        {
            rect.SetParent(parent, false);
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void SetButtonText(Button button, string value)
    {
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = value;
        }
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

    private static string FormatCurrency(decimal value)
    {
        return "$" + FormatCompact(value);
    }

    private static string FormatNumber(decimal value)
    {
        return FormatCompact(value);
    }

    private static string FormatCompact(decimal value)
    {
        decimal absolute = Math.Abs(value);
        if (absolute >= 1000000000000000000000000000m)
        {
            return FormatScaled(value, 1000000000000000000000000000m, "Oc");
        }

        if (absolute >= 1000000000000000000000000m)
        {
            return FormatScaled(value, 1000000000000000000000000m, "Sp");
        }

        if (absolute >= 1000000000000000000000m)
        {
            return FormatScaled(value, 1000000000000000000000m, "Sx");
        }

        if (absolute >= 1000000000000000000m)
        {
            return FormatScaled(value, 1000000000000000000m, "Qi");
        }

        if (absolute >= 1000000000000000m)
        {
            return FormatScaled(value, 1000000000000000m, "Qa");
        }

        if (absolute >= 1000000000000m)
        {
            return FormatScaled(value, 1000000000000m, "T");
        }

        if (absolute >= 1000000000m)
        {
            return FormatScaled(value, 1000000000m, "B");
        }

        if (absolute >= 1000000m)
        {
            return FormatScaled(value, 1000000m, "M");
        }

        if (absolute >= 1000m)
        {
            return (value / 1000m).ToString("0.##", CultureInfo.InvariantCulture) + "K";
        }

        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string FormatScaled(decimal value, decimal scale, string suffix)
    {
        return (value / scale).ToString("0.00", CultureInfo.InvariantCulture) + suffix;
    }

    private static string FormatDuration(decimal seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds((double)seconds);
        if (time.TotalDays >= 1d)
        {
            return ((int)time.TotalDays) + "d " + time.Hours + "h " + time.Minutes + "m";
        }

        if (time.TotalHours >= 1d)
        {
            return ((int)time.TotalHours) + "h " + time.Minutes + "m";
        }

        return time.Minutes + "m " + time.Seconds + "s";
    }
}
