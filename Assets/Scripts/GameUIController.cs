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
public partial class GameUIController : MonoBehaviour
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
    private GameManager displayedGame;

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

    // --- Frame refresh and dynamic page construction ---
    private void Update()
    {
        if (gameManagerBehaviour == null || gameManagerBehaviour.game_manager == null)
        {
            return;
        }

        if (displayedGame != Game
            || displayedUpgradeTier != Game.upgrades.upgrade_tier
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
            TextAnchor.MiddleRight,
            new Vector2(0.73f, 0.35f),
            Vector2.one,
            Vector2.zero,
            new Vector2(-18f, 0f));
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
            TextAnchor.MiddleLeft,
            new Vector2(0f, 0.35f),
            new Vector2(0.28f, 1f),
            new Vector2(18f, 0f),
            Vector2.zero);
        statusText = CreateAnchoredText(
            header.transform,
            "Status",
            "Welcome to your academy",
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            new Vector2(0f, 0f),
            new Vector2(0.65f, 0.35f),
            new Vector2(18f, 0f),
            new Vector2(-18f, 0f));
        BuildTrialHeader(header.transform);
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

    private void RefreshHeader()
    {
        moneyText.text = "Money  " + FormatCurrency(Game.money);
        awakeningSigilText.text = "Awakening Sigils  " + FormatNumber(Game.awakening_sigil_count);
        essenceHeaderText.text = Game.essenceTemplate.name + "  "
            + FormatCurrency(Game.essenceTemplate.base_value);
        academyValueHeaderText.text = "Academy Value  " + FormatCurrency(Game.GetAcademyValue());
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
        displayedGame = Game;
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
