using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the BTD8 card hand UI at runtime (bottom-center hand, selected-card
/// Place/Dump/Cancel controls, cursor-mode hint and status line).
/// </summary>
public class BTD8_Card_UI : MonoBehaviour
{
    private const float CardWidth = 212f;
    private const float CardHeight = 164f;
    private const float CardSpacing = 12f;

    private class CardSlot
    {
        public RectTransform root;
        public Image background;
        public Button cardButton;
        public TMP_Text titleText;
        public TMP_Text costText;
        public TMP_Text descText;
        public GameObject controlsRoot;
        public Button placeButton;
        public Button dumpButton;
        public Button cancelButton;
    }

    private BTD8_Card_Manager manager;
    private GameObject canvasRoot;
    private TMP_FontAsset fontAsset;
    private TMP_Text hintText;
    private TMP_Text statusText;
    private CardSlot[] slots;
    private bool built;

    private static readonly Color EmptyColor = new Color(0.1f, 0.11f, 0.15f, 0.7f);

    public void Initialize(BTD8_Card_Manager cardManager)
    {
        manager = cardManager;
        if (!built)
        {
            Build();
        }
        Refresh();
    }

    private void OnDestroy()
    {
        if (canvasRoot != null)
        {
            Destroy(canvasRoot);
            canvasRoot = null;
        }
    }

    // ------------------------------------------------------------------
    // UI construction
    // ------------------------------------------------------------------
    private void Build()
    {
        fontAsset = TMP_Settings.defaultFontAsset;
        if (fontAsset == null)
        {
            fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }

        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        canvasRoot = new GameObject("BTD8 Card UI");
        Canvas canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        canvasRoot.AddComponent<GraphicRaycaster>();

        // Hint and status lines live just above the hand panel.
        hintText = CreateText(
            "HintText", canvasRoot.transform,
            "Tab: Cursor Mode", 20f, new Color(0.86f, 0.9f, 1f, 0.95f),
            TextAlignmentOptions.Center, false);
        ConfigureRect(hintText.rectTransform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 212f), new Vector2(1200f, 28f));
        hintText.textWrappingMode = TextWrappingModes.NoWrap;

        statusText = CreateText(
            "StatusText", canvasRoot.transform,
            "", 20f, new Color(1f, 0.82f, 0.3f, 1f),
            TextAlignmentOptions.Center, true);
        ConfigureRect(statusText.rectTransform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 242f), new Vector2(1200f, 28f));
        statusText.textWrappingMode = TextWrappingModes.NoWrap;

        // Hand panel background.
        GameObject panelObject = new GameObject("HandPanel", typeof(RectTransform));
        panelObject.transform.SetParent(canvasRoot.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        ConfigureRect(panelRect,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 16f), new Vector2(1160f, 188f));
        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0.05f, 0.06f, 0.09f, 0.82f);
        panelImage.raycastTarget = false;

        int slotCount = manager != null && manager.hand != null ? Mathf.Max(manager.hand.Length, 1) : 5;
        slotCount = Mathf.Min(slotCount, 9);
        slots = new CardSlot[slotCount];

        float totalWidth = slotCount * CardWidth + (slotCount - 1) * CardSpacing;
        float startX = -totalWidth * 0.5f + CardWidth * 0.5f;

        for (int i = 0; i < slotCount; i++)
        {
            int slotIndex = i;
            CardSlot slot = new CardSlot();
            slots[i] = slot;

            GameObject slotObject = new GameObject($"CardSlot{i}", typeof(RectTransform));
            slotObject.transform.SetParent(panelObject.transform, false);
            slot.root = slotObject.GetComponent<RectTransform>();
            ConfigureRect(slot.root,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(startX + i * (CardWidth + CardSpacing), 12f),
                new Vector2(CardWidth, CardHeight));

            slot.background = slotObject.AddComponent<Image>();
            slot.background.color = EmptyColor;
            slot.background.raycastTarget = true;

            slot.cardButton = slotObject.AddComponent<Button>();
            slot.cardButton.targetGraphic = slot.background;
            ColorBlock cardColors = slot.cardButton.colors;
            cardColors.normalColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cardColors.highlightedColor = Color.white;
            cardColors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cardColors.selectedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cardColors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            cardColors.colorMultiplier = 1f;
            cardColors.fadeDuration = 0.08f;
            slot.cardButton.colors = cardColors;
            slot.cardButton.onClick.AddListener(() =>
            {
                if (manager != null)
                {
                    manager.SelectCard(slotIndex);
                }
            });

            slot.titleText = CreateText(
                "Title", slotObject.transform, "Card", 24f, Color.white,
                TextAlignmentOptions.Center, true);
            ConfigureRect(slot.titleText.rectTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 122f), new Vector2(CardWidth - 16f, 32f));
            slot.titleText.enableAutoSizing = true;
            slot.titleText.fontSizeMin = 14f;
            slot.titleText.fontSizeMax = 24f;

            slot.costText = CreateText(
                "Cost", slotObject.transform, "$0", 19f, new Color(1f, 0.86f, 0.35f, 1f),
                TextAlignmentOptions.Center, true);
            ConfigureRect(slot.costText.rectTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(CardWidth - 16f, 24f));

            slot.descText = CreateText(
                "Description", slotObject.transform, "", 13f, new Color(0.84f, 0.88f, 0.96f, 1f),
                TextAlignmentOptions.Top, false);
            ConfigureRect(slot.descText.rectTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(CardWidth - 20f, 82f));
            slot.descText.textWrappingMode = TextWrappingModes.Normal;
            slot.descText.overflowMode = TextOverflowModes.Ellipsis;

            // Selected-card action buttons (Place / Dump / Cancel).
            GameObject controlsObject = new GameObject("Controls", typeof(RectTransform));
            controlsObject.transform.SetParent(slotObject.transform, false);
            slot.controlsRoot = controlsObject;
            RectTransform controlsRect = controlsObject.GetComponent<RectTransform>();
            controlsRect.anchorMin = new Vector2(0f, 0f);
            controlsRect.anchorMax = new Vector2(1f, 0f);
            controlsRect.pivot = new Vector2(0.5f, 0f);
            controlsRect.anchoredPosition = new Vector2(0f, 8f);
            controlsRect.sizeDelta = new Vector2(-16f, 82f);

            slot.placeButton = CreateButton(
                "PlaceButton", controlsObject.transform, "Place",
                new Color(0.18f, 0.62f, 0.3f, 1f), 16f);
            ConfigureRect(slot.placeButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-66f, 18f), new Vector2(62f, 48f));
            slot.placeButton.onClick.AddListener(() =>
            {
                if (manager != null)
                {
                    manager.PlaceSelected();
                }
            });

            slot.dumpButton = CreateButton(
                "DumpButton", controlsObject.transform, "Dump",
                new Color(0.7f, 0.48f, 0.14f, 1f), 16f);
            ConfigureRect(slot.dumpButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(62f, 48f));
            slot.dumpButton.onClick.AddListener(() =>
            {
                if (manager != null)
                {
                    manager.DumpCard();
                }
            });

            slot.cancelButton = CreateButton(
                "CancelButton", controlsObject.transform, "Cancel",
                new Color(0.6f, 0.2f, 0.2f, 1f), 14f);
            ConfigureRect(slot.cancelButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(66f, 18f), new Vector2(62f, 48f));
            slot.cancelButton.onClick.AddListener(() =>
            {
                if (manager != null)
                {
                    manager.CancelSelection();
                }
            });

            controlsObject.SetActive(false);
        }

        built = true;
    }

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        bool bold)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            text.font = fontAsset;
        }
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        if (bold)
        {
            text.fontStyle = FontStyles.Bold;
        }
        return text;
    }

    private Button CreateButton(string objectName, Transform parent, string label, Color color, float fontSize)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TMP_Text text = CreateText("Label", buttonObject.transform, label, fontSize, Color.white, TextAlignmentOptions.Center, true);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        return button;
    }

    private static void ConfigureRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
    }

    // ------------------------------------------------------------------
    // Refresh
    // ------------------------------------------------------------------
    public void Refresh()
    {
        if (!built || manager == null || slots == null)
        {
            return;
        }

        string[] hand = manager.hand;
        int selectedIndex = manager.SelectedHandIndex;

        for (int i = 0; i < slots.Length; i++)
        {
            CardSlot slot = slots[i];
            bool hasCard = hand != null && i < hand.Length && !string.IsNullOrEmpty(hand[i]);
            bool isSelected = hasCard && i == selectedIndex;

            slot.controlsRoot.SetActive(isSelected);
            slot.descText.gameObject.SetActive(hasCard && !isSelected);
            slot.cardButton.interactable = hasCard && !isSelected;

            if (!hasCard)
            {
                slot.background.color = EmptyColor;
                slot.titleText.text = "Empty";
                slot.titleText.color = new Color(0.5f, 0.52f, 0.58f, 0.8f);
                slot.costText.text = "";
                slot.descText.text = "";
                continue;
            }

            string card = hand[i];
            int cost = manager.GetTowerCost(card);
            slot.titleText.text = card;
            slot.titleText.color = Color.white;
            slot.costText.text = "$" + cost;
            bool affordable = manager.GameManager == null || manager.GameManager.CanAfford(cost);
            slot.costText.color = affordable
                ? new Color(1f, 0.86f, 0.35f, 1f)
                : new Color(1f, 0.42f, 0.42f, 1f);
            slot.descText.text = manager.GetTowerDescription(card);

            Color baseColor = GetTowerColor(card);
            Color cardColor = isSelected
                ? Color.Lerp(baseColor, Color.white, 0.22f)
                : baseColor * 0.82f;
            cardColor.a = 1f;
            slot.background.color = cardColor;
        }

        UpdateDynamicLabels();
    }

    private void UpdateDynamicLabels()
    {
        if (manager == null || hintText == null || statusText == null)
        {
            return;
        }

        PlayerMovementBTD8 player = manager.PlayerMovement;
        string toggleKey = player != null ? player.CursorModeToggleKey.ToString() : "Tab";
        string cursorState = player != null
            ? (player.CursorModeUnlocked ? "Cursor ON (click cards)" : "Cursor OFF (FPS aim)")
            : "Cursor";
        hintText.text = $"{toggleKey}: {cursorState}   |   Click a card or press 1-5   |   LMB/Enter: Place   |   Esc: Cancel";

        string status = manager.StatusMessage;
        if (string.IsNullOrEmpty(status) && manager.HasSelection)
        {
            manager.CanPlaceSelected(out string reason);
            if (!string.IsNullOrEmpty(reason) && reason != "No card selected")
            {
                status = reason;
            }
        }
        statusText.text = status;
        statusText.color = string.IsNullOrEmpty(manager.StatusMessage)
            ? new Color(1f, 0.82f, 0.3f, 1f)
            : new Color(1f, 0.55f, 0.35f, 1f);

        if (manager.HasSelection && slots != null && manager.SelectedHandIndex >= 0 && manager.SelectedHandIndex < slots.Length)
        {
            bool canPlace = manager.CanPlaceSelected(out _);
            CardSlot selectedSlot = slots[manager.SelectedHandIndex];
            if (selectedSlot.placeButton != null)
            {
                selectedSlot.placeButton.interactable = canPlace;
            }
        }
    }

    private void Update()
    {
        if (built && manager != null)
        {
            UpdateDynamicLabels();
        }
    }

    private static Color GetTowerColor(string towerName)
    {
        switch (towerName)
        {
            case "Pew":
                return new Color(0.24f, 0.45f, 0.62f, 1f);
            case "Shotgun":
                return new Color(0.52f, 0.36f, 0.2f, 1f);
            case "Ice":
                return new Color(0.28f, 0.55f, 0.72f, 1f);
            case "Fire":
                return new Color(0.66f, 0.3f, 0.18f, 1f);
            case "Sniper":
                return new Color(0.28f, 0.42f, 0.32f, 1f);
            case "Cannon":
                return new Color(0.42f, 0.38f, 0.35f, 1f);
            case "Magician":
                return new Color(0.46f, 0.28f, 0.64f, 1f);
            case "Machine Gun":
                return new Color(0.36f, 0.38f, 0.46f, 1f);
            case "Ring":
                return new Color(0.64f, 0.42f, 0.16f, 1f);
            case "Basic":
            default:
                return new Color(0.3f, 0.42f, 0.55f, 1f);
        }
    }
}
