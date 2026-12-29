using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the BTD8 bottom-center UI at runtime. The same panel spot shows either
/// the card hand (Place/Dump/Cancel) or the selected tower's 4-path upgrade
/// panel, plus a top-right F2 numeric "set money" tool.
/// </summary>
public class BTD8_Card_UI : MonoBehaviour
{
    private const float CardWidth = 212f;
    private const float CardHeight = 164f;
    private const float CardSpacing = 12f;
    private const float PanelWidth = 1160f;
    private const float PanelHeight = 188f;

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

    // Bottom-center hand panel (shared screen spot with towerPanel).
    private GameObject handPanel;

    // Bottom-center selected-tower upgrade panel.
    private GameObject towerPanel;
    private TMP_Text towerNameText;
    private TMP_Text towerSubtitleText;
    private TMP_Text towerStatsText;
    private readonly TMP_Text[] upgradeHeaders = new TMP_Text[4];
    private readonly TMP_Text[] upgradeTiers = new TMP_Text[4];
    private readonly TMP_Text[] upgradeValues = new TMP_Text[4];
    private readonly Button[] upgradeButtons = new Button[4];
    private readonly TMP_Text[] upgradeButtonLabels = new TMP_Text[4];
    private Button abilityButton;
    private TMP_Text abilityButtonLabel;
    private Button targetingButton;
    private TMP_Text targetingButtonLabel;
    private Button aimButton;
    private TMP_Text aimButtonLabel;
    private Button moveButton;
    private TMP_Text moveButtonLabel;
    private Button closeTowerButton;
    private TMP_Text towerHintText;

    // Top-right set-money numeric entry.
    private Button moneyOpenButton;
    private GameObject moneyEntryModal;
    private GameObject moneyPanel;
    private TMP_Text moneyDisplayText;
    private bool moneyEntryOpen;
    private string moneyEntryBuffer = "";
    private bool moneyEntryReplaceOnNextDigit;
    private bool cursorWasUnlockedBeforeMoneyEntry;
    private float moneyEntryBlockUntil;
    private int lastSeenMoney = int.MinValue;

    // Touch UI helper: MobileSuperCheat has no dedicated cursor button, so BTD8
    // provides one while MobileSuperCheat is active. It only toggles the cursor
    // state; it does not touch MobileSuperCheat's joystick/look/interact fields.
    private Button mobileCursorButton;
    private TMP_Text mobileCursorButtonLabel;

    public bool MoneyEntryOpen => moneyEntryOpen;
    public bool MoneyEntryInputBlocked => Time.unscaledTime < moneyEntryBlockUntil;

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

        // Hint and status lines live just above the bottom panel.
        hintText = CreateText(
            "HintText", canvasRoot.transform,
            "Tab: Cursor Mode", 18f, new Color(0.86f, 0.9f, 1f, 0.95f),
            TextAlignmentOptions.Center, false);
        ConfigureRect(hintText.rectTransform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 212f), new Vector2(1760f, 28f));
        hintText.textWrappingMode = TextWrappingModes.NoWrap;

        statusText = CreateText(
            "StatusText", canvasRoot.transform,
            "", 20f, new Color(1f, 0.82f, 0.3f, 1f),
            TextAlignmentOptions.Center, true);
        ConfigureRect(statusText.rectTransform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 242f), new Vector2(1400f, 28f));
        statusText.textWrappingMode = TextWrappingModes.NoWrap;

        // Hand panel background (shared spot for the upgrade panel too).
        GameObject panelObject = new GameObject("HandPanel", typeof(RectTransform));
        panelObject.transform.SetParent(canvasRoot.transform, false);
        handPanel = panelObject;
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        ConfigureRect(panelRect,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 16f), new Vector2(PanelWidth, PanelHeight));
        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0.05f, 0.06f, 0.09f, 0.82f);
        // Block world clicks behind the bottom HUD panel while in cursor mode.
        panelImage.raycastTarget = true;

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

        BuildTowerPanel();
        BuildMoneyEntryUI();
        built = true;
    }

    private void BuildTowerPanel()
    {
        GameObject panelObject = new GameObject("TowerPanel", typeof(RectTransform));
        panelObject.transform.SetParent(canvasRoot.transform, false);
        towerPanel = panelObject;
        RectTransform rect = panelObject.GetComponent<RectTransform>();
        ConfigureRect(rect,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 16f), new Vector2(PanelWidth, PanelHeight));
        Image background = panelObject.AddComponent<Image>();
        background.color = new Color(0.05f, 0.07f, 0.11f, 0.92f);
        background.raycastTarget = true;

        // Left info column.
        towerNameText = CreateText(
            "TowerName", panelObject.transform, "Tower", 24f, Color.white,
            TextAlignmentOptions.BottomLeft, true);
        PlaceBottomLeft(towerNameText.rectTransform, 14f, 148f, 236f, 30f);

        towerSubtitleText = CreateText(
            "TowerSubtitle", panelObject.transform, "", 13f, new Color(0.7f, 0.82f, 0.98f, 1f),
            TextAlignmentOptions.TopLeft, false);
        PlaceBottomLeft(towerSubtitleText.rectTransform, 14f, 126f, 236f, 22f);
        towerSubtitleText.textWrappingMode = TextWrappingModes.NoWrap;

        towerStatsText = CreateText(
            "TowerStats", panelObject.transform, "", 14f, new Color(0.88f, 0.92f, 1f, 1f),
            TextAlignmentOptions.TopLeft, false);
        PlaceBottomLeft(towerStatsText.rectTransform, 14f, 30f, 236f, 94f);
        towerStatsText.textWrappingMode = TextWrappingModes.Normal;
        towerStatsText.lineSpacing = 2f;

        // Four upgrade path columns.
        for (int i = 0; i < 4; i++)
        {
            int pathIndex = i;
            float x = 262f + i * 168f;
            string pathName = BTD8_Card_Manager.GetPathName(i);

            upgradeHeaders[i] = CreateText(
                "PathHeader" + i, panelObject.transform, pathName, 15f, Color.white,
                TextAlignmentOptions.Center, true);
            PlaceBottomLeft(upgradeHeaders[i].rectTransform, x, 160f, 160f, 22f);

            upgradeTiers[i] = CreateText(
                "PathTier" + i, panelObject.transform, "Tier 0/4", 13f,
                new Color(1f, 0.85f, 0.4f, 1f), TextAlignmentOptions.Center, false);
            PlaceBottomLeft(upgradeTiers[i].rectTransform, x, 138f, 160f, 18f);

            upgradeValues[i] = CreateText(
                "PathValue" + i, panelObject.transform, "", 12f,
                new Color(0.84f, 0.88f, 0.96f, 1f), TextAlignmentOptions.Top, false);
            PlaceBottomLeft(upgradeValues[i].rectTransform, x + 4f, 60f, 152f, 74f);
            upgradeValues[i].textWrappingMode = TextWrappingModes.Normal;
            upgradeValues[i].overflowMode = TextOverflowModes.Ellipsis;

            Button button = CreateButton(
                "PathButton" + i, panelObject.transform, "$0",
                new Color(0.16f, 0.42f, 0.62f, 1f), 14f);
            PlaceBottomLeft(button.GetComponent<RectTransform>(), x + 6f, 12f, 148f, 42f);
            button.onClick.AddListener(() =>
            {
                if (manager != null)
                {
                    manager.TryUpgradeSelected(pathIndex);
                }
            });
            upgradeButtons[i] = button;
            upgradeButtonLabels[i] = button.GetComponentInChildren<TMP_Text>();
        }

        // Right action column.
        abilityButton = CreateButton(
            "AbilityButton", panelObject.transform, "Ability",
            new Color(0.46f, 0.26f, 0.62f, 1f), 13f);
        PlaceBottomLeft(abilityButton.GetComponent<RectTransform>(), 946f, 140f, 200f, 38f);
        abilityButton.onClick.AddListener(() =>
        {
            if (manager != null)
            {
                manager.ActivateSelectedAbility();
            }
        });
        abilityButtonLabel = abilityButton.GetComponentInChildren<TMP_Text>();

        targetingButton = CreateButton(
            "TargetingButton", panelObject.transform, "Target: First",
            new Color(0.25f, 0.4f, 0.52f, 1f), 13f);
        PlaceBottomLeft(targetingButton.GetComponent<RectTransform>(), 946f, 98f, 98f, 34f);
        targetingButton.onClick.AddListener(() =>
        {
            if (manager != null)
            {
                manager.CycleSelectedTargeting();
            }
        });
        targetingButtonLabel = targetingButton.GetComponentInChildren<TMP_Text>();

        aimButton = CreateButton(
            "AimButton", panelObject.transform, "Aim Direction",
            new Color(0.58f, 0.34f, 0.2f, 1f), 13f);
        PlaceBottomLeft(aimButton.GetComponent<RectTransform>(), 1048f, 98f, 98f, 34f);
        aimButton.onClick.AddListener(() =>
        {
            if (manager != null)
            {
                manager.BeginSelectedDirectionalAim();
            }
        });
        aimButtonLabel = aimButton.GetComponentInChildren<TMP_Text>();

        moveButton = CreateButton(
            "MoveButton", panelObject.transform, "Move Tower",
            new Color(0.24f, 0.46f, 0.34f, 1f), 13f);
        PlaceBottomLeft(moveButton.GetComponent<RectTransform>(), 946f, 58f, 98f, 34f);
        moveButton.onClick.AddListener(() =>
        {
            if (manager != null)
            {
                manager.BeginSelectedTowerMove();
            }
        });
        moveButtonLabel = moveButton.GetComponentInChildren<TMP_Text>();

        closeTowerButton = CreateButton(
            "CloseTowerButton", panelObject.transform, "Close",
            new Color(0.56f, 0.2f, 0.2f, 1f), 13f);
        PlaceBottomLeft(closeTowerButton.GetComponent<RectTransform>(), 1048f, 58f, 98f, 34f);
        closeTowerButton.onClick.AddListener(() =>
        {
            if (manager != null)
            {
                manager.CloseTowerSelection();
            }
        });

        towerHintText = CreateText(
            "TowerHint", panelObject.transform,
            "Aim/Move lock the cursor: LMB or Interact confirms, RMB/Esc cancels.",
            11f, new Color(0.72f, 0.78f, 0.88f, 1f), TextAlignmentOptions.Top, false);
        PlaceBottomLeft(towerHintText.rectTransform, 946f, 12f, 200f, 38f);
        towerHintText.textWrappingMode = TextWrappingModes.Normal;
        towerHintText.overflowMode = TextOverflowModes.Ellipsis;

        towerPanel.SetActive(false);
    }

    private void BuildMoneyEntryUI()
    {
        moneyOpenButton = CreateButton(
            "SetMoneyButton", canvasRoot.transform, "Set Money (F2)",
            new Color(0.22f, 0.36f, 0.52f, 1f), 15f);
        ConfigureRect(moneyOpenButton.GetComponent<RectTransform>(),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-16f, -16f), new Vector2(172f, 40f));
        moneyOpenButton.onClick.AddListener(OpenMoneyEntry);

        mobileCursorButton = CreateButton(
            "MobileCursorButton", canvasRoot.transform, "Cursor: FPS",
            new Color(0.22f, 0.36f, 0.52f, 1f), 15f);
        ConfigureRect(mobileCursorButton.GetComponent<RectTransform>(),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-196f, -16f), new Vector2(156f, 40f));
        mobileCursorButton.onClick.AddListener(() =>
        {
            PlayerMovementBTD8 player = manager != null ? manager.PlayerMovement : null;
            if (player != null && !player.DirectionalAimActive && !player.TowerMoveActive)
            {
                player.ToggleCursorMode();
            }
        });
        mobileCursorButtonLabel = mobileCursorButton.GetComponentInChildren<TMP_Text>();
        mobileCursorButton.gameObject.SetActive(false);

        // Full-screen dimmer/blocker so only the money entry panel receives UI
        // clicks while it is open.
        moneyEntryModal = new GameObject("MoneyEntryModal", typeof(RectTransform));
        moneyEntryModal.transform.SetParent(canvasRoot.transform, false);
        RectTransform modalRect = moneyEntryModal.GetComponent<RectTransform>();
        modalRect.anchorMin = Vector2.zero;
        modalRect.anchorMax = Vector2.one;
        modalRect.pivot = new Vector2(0.5f, 0.5f);
        modalRect.offsetMin = Vector2.zero;
        modalRect.offsetMax = Vector2.zero;
        Image modalImage = moneyEntryModal.AddComponent<Image>();
        modalImage.color = new Color(0f, 0f, 0f, 0.35f);
        modalImage.raycastTarget = true;
        moneyEntryModal.SetActive(false);

        moneyPanel = new GameObject("MoneyPanel", typeof(RectTransform));
        moneyPanel.transform.SetParent(canvasRoot.transform, false);
        RectTransform panelRect = moneyPanel.GetComponent<RectTransform>();
        ConfigureRect(panelRect,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-16f, -64f), new Vector2(252f, 280f));
        Image panelImage = moneyPanel.AddComponent<Image>();
        panelImage.color = new Color(0.04f, 0.06f, 0.1f, 0.97f);
        panelImage.raycastTarget = true;

        TMP_Text title = CreateText(
            "MoneyTitle", moneyPanel.transform, "Set Money", 17f, Color.white,
            TextAlignmentOptions.Center, true);
        PlaceBottomLeft(title.rectTransform, 8f, 250f, 236f, 24f);

        GameObject displayObject = new GameObject("DisplayBox", typeof(RectTransform));
        displayObject.transform.SetParent(moneyPanel.transform, false);
        RectTransform displayRect = displayObject.GetComponent<RectTransform>();
        PlaceBottomLeft(displayRect, 8f, 212f, 236f, 32f);
        Image displayImage = displayObject.AddComponent<Image>();
        displayImage.color = new Color(0.12f, 0.16f, 0.22f, 1f);
        displayImage.raycastTarget = true;

        moneyDisplayText = CreateText(
            "MoneyDisplay", displayObject.transform, "$0", 20f,
            new Color(1f, 0.88f, 0.4f, 1f), TextAlignmentOptions.Center, true);
        RectTransform displayTextRect = moneyDisplayText.rectTransform;
        displayTextRect.anchorMin = Vector2.zero;
        displayTextRect.anchorMax = Vector2.one;
        displayTextRect.pivot = new Vector2(0.5f, 0.5f);
        displayTextRect.offsetMin = Vector2.zero;
        displayTextRect.offsetMax = Vector2.zero;

        string[] keys = { "1", "2", "3", "<-", "4", "5", "6", "C", "7", "8", "9", "0" };
        for (int i = 0; i < keys.Length; i++)
        {
            string keyLabel = keys[i];
            int row = i / 4;
            int col = i % 4;
            float x = 8f + col * 60f;
            float y = 174f - row * 38f;
            Color keyColor = keyLabel == "<-" || keyLabel == "C"
                ? new Color(0.48f, 0.32f, 0.22f, 1f)
                : new Color(0.18f, 0.28f, 0.4f, 1f);
            Button keyButton = CreateButton(
                "MoneyKey" + i, moneyPanel.transform, keyLabel, keyColor, 16f);
            PlaceBottomLeft(keyButton.GetComponent<RectTransform>(), x, y, 56f, 34f);
            keyButton.onClick.AddListener(() => HandleMoneyKey(keyLabel));
        }

        Button cancelButton = CreateButton(
            "MoneyCancel", moneyPanel.transform, "Cancel",
            new Color(0.56f, 0.2f, 0.2f, 1f), 14f);
        PlaceBottomLeft(cancelButton.GetComponent<RectTransform>(), 8f, 14f, 114f, 38f);
        cancelButton.onClick.AddListener(CloseMoneyEntry);

        Button applyButton = CreateButton(
            "MoneyApply", moneyPanel.transform, "Apply",
            new Color(0.18f, 0.62f, 0.3f, 1f), 14f);
        PlaceBottomLeft(applyButton.GetComponent<RectTransform>(), 130f, 14f, 114f, 38f);
        applyButton.onClick.AddListener(ApplyMoneyEntry);

        moneyPanel.SetActive(false);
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

    private static void PlaceBottomLeft(RectTransform rectTransform, float x, float y, float width, float height)
    {
        ConfigureRect(rectTransform, Vector2.zero, Vector2.zero, Vector2.zero,
            new Vector2(x, y), new Vector2(width, height));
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

        TowerBase selectedTower = manager.SelectedTower;
        bool showTowerPanel = selectedTower != null;
        if (handPanel != null)
        {
            handPanel.SetActive(!showTowerPanel);
        }
        if (towerPanel != null)
        {
            towerPanel.SetActive(showTowerPanel);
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

        lastSeenMoney = manager.GameManager != null ? manager.GameManager.Money : 0;
        if (showTowerPanel)
        {
            RefreshTowerPanel(selectedTower);
        }
        UpdateDynamicLabels();
    }

    private void RefreshTowerPanel(TowerBase tower)
    {
        if (tower == null || towerNameText == null)
        {
            return;
        }

        towerNameText.text = string.IsNullOrEmpty(tower.towerName) ? "Tower" : tower.towerName;
        towerSubtitleText.text = $"{tower.Pattern} | {tower.EffectiveProjectileType}";
        if (tower.Pattern != TowerBase.FiringPattern.Single)
        {
            towerSubtitleText.text += $" | x{tower.EffectiveProjectileCount}";
        }
        towerStatsText.text =
            $"Damage: {tower.EffectiveDamage}    Pierce: {tower.EffectivePierce}\n" +
            $"Range: {tower.EffectiveRange:0.#}    Fire: {tower.EffectiveFirePeriod:0.00}s\n" +
            $"Splash: {tower.EffectiveExplosionRadius:0.#}    Shots: {tower.EffectiveProjectileCount}\n" +
            $"Move radius: {tower.PlacementRadius:0.#}";

        for (int path = 0; path < 4; path++)
        {
            int tier = tower.GetUpgradeTier(path);
            bool maxed = tier >= TowerBase.MaxTier;
            int nextCost = tower.GetNextUpgradeCost(path);
            bool canPurchase = tower.CanPurchaseUpgrade(path, out string reason);

            if (upgradeTiers[path] != null)
            {
                upgradeTiers[path].text = $"Tier {tier}/4";
            }
            if (upgradeValues[path] != null)
            {
                upgradeValues[path].text = GetPathValueText(tower, path, tier, maxed);
            }

            Button button = upgradeButtons[path];
            TMP_Text label = upgradeButtonLabels[path];
            if (button == null || label == null)
            {
                continue;
            }

            if (maxed)
            {
                button.interactable = false;
                label.text = "MAX";
                label.color = new Color(0.6f, 0.95f, 0.65f, 1f);
            }
            else if (canPurchase)
            {
                button.interactable = true;
                label.text = "$" + nextCost;
                label.color = Color.white;
            }
            else
            {
                button.interactable = false;
                if (reason == "Not enough money")
                {
                    label.text = "$" + nextCost;
                    label.color = new Color(1f, 0.5f, 0.45f, 1f);
                }
                else if (reason == "Only two upgrade paths are allowed")
                {
                    label.text = "2 Paths Max";
                    label.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                }
                else if (reason == "Another path is already tier 3 or higher")
                {
                    label.text = "Tier III Lock";
                    label.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                }
                else
                {
                    label.text = string.IsNullOrEmpty(reason) ? "Locked" : reason;
                    label.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                }
            }
        }

        if (abilityButton != null && abilityButtonLabel != null)
        {
            if (!tower.HasAbility)
            {
                abilityButton.interactable = false;
                abilityButtonLabel.text = "Ability: Special Tier IV";
                abilityButtonLabel.color = new Color(0.75f, 0.75f, 0.8f, 1f);
            }
            else if (tower.AbilityActive)
            {
                abilityButton.interactable = false;
                abilityButtonLabel.text = $"{tower.AbilityName} {tower.AbilityTimeRemaining:0.0}s";
                abilityButtonLabel.color = new Color(0.65f, 1f, 0.85f, 1f);
            }
            else if (tower.AbilityCooldownRemaining > 0f)
            {
                abilityButton.interactable = false;
                abilityButtonLabel.text = $"{tower.AbilityName} CD {tower.AbilityCooldownRemaining:0.0}s";
                abilityButtonLabel.color = new Color(1f, 0.85f, 0.5f, 1f);
            }
            else
            {
                abilityButton.interactable = true;
                abilityButtonLabel.text = $"Use: {tower.AbilityName}";
                abilityButtonLabel.color = Color.white;
            }
        }

        PlayerMovementBTD8 player = manager != null ? manager.PlayerMovement : null;
        if (targetingButton != null && targetingButtonLabel != null)
        {
            targetingButtonLabel.text = "Target: " + tower.targeting;
        }
        if (aimButton != null && aimButtonLabel != null)
        {
            bool aiming = player != null && player.DirectionalAimActive;
            aimButton.interactable = player != null;
            aimButtonLabel.text = aiming ? "Aiming..." : "Aim Direction";
            aimButtonLabel.color = aiming ? new Color(1f, 0.85f, 0.45f, 1f) : Color.white;
        }
        if (moveButton != null && moveButtonLabel != null)
        {
            bool moving = player != null && player.TowerMoveActive;
            moveButton.interactable = player != null;
            moveButtonLabel.text = moving ? "Moving..." : "Move Tower";
            moveButtonLabel.color = moving ? new Color(1f, 0.85f, 0.45f, 1f) : Color.white;
        }
    }

    private static string GetPathValueText(TowerBase tower, int path, int tier, bool maxed)
    {
        switch (path)
        {
            case TowerBase.DamagePath:
            {
                int next = (!maxed && tower.path1damages != null && tier < tower.path1damages.Length)
                    ? tower.path1damages[tier] : -1;
                return next > 0
                    ? $"Dmg {tower.EffectiveDamage} -> {next}"
                    : $"Dmg {tower.EffectiveDamage}\n(MAX)";
            }
            case TowerBase.RangePath:
            {
                float next = (!maxed && tower.path2ranges != null && tier < tower.path2ranges.Length)
                    ? tower.path2ranges[tier] : -1f;
                return next > 0f
                    ? $"Range {tower.EffectiveRange:0.#} -> {next:0.#}"
                    : $"Range {tower.EffectiveRange:0.#}\n(MAX)";
            }
            case TowerBase.FireRatePath:
            {
                float next = (!maxed && tower.path3firePeriods != null && tier < tower.path3firePeriods.Length)
                    ? tower.path3firePeriods[tier] : -1f;
                return next > 0f
                    ? $"Rate {tower.EffectiveFirePeriod:0.00}s -> {next:0.00}s"
                    : $"Rate {tower.EffectiveFirePeriod:0.00}s\n(MAX)";
            }
            case TowerBase.SpecialPath:
            default:
            {
                if (maxed)
                {
                    return "Ability:\n" + tower.AbilityName;
                }
                SpecialUpgradeTier next = tower.GetSpecialUpgrade(tier);
                return "Next: " + DescribeSpecial(next);
            }
        }
    }

    private static string DescribeSpecial(SpecialUpgradeTier s)
    {
        if (s == null)
        {
            return "-";
        }
        List<string> parts = new List<string>();
        if (s.damageBonus != 0) parts.Add("+" + s.damageBonus + " dmg");
        if (s.rangeBonus != 0f) parts.Add("+" + s.rangeBonus.ToString("0.#") + " rng");
        if (s.projectileCountBonus != 0) parts.Add("+" + s.projectileCountBonus + " shot");
        if (s.projectileSpreadAngleBonus != 0f) parts.Add("+" + s.projectileSpreadAngleBonus.ToString("0.#") + " deg");
        if (s.pierceBonus != 0) parts.Add("+" + s.pierceBonus + " pierce");
        if (s.explosionRadiusBonus != 0f) parts.Add("+" + s.explosionRadiusBonus.ToString("0.#") + " splash");
        if (s.slowFactorBonus != 0f) parts.Add("+slow");
        if (s.slowDurationBonus != 0f) parts.Add("+" + s.slowDurationBonus.ToString("0.#") + "s slow");
        if (s.burnDpsBonus != 0f) parts.Add("+" + s.burnDpsBonus.ToString("0.#") + " burn");
        if (s.burnDurationBonus != 0f) parts.Add("+" + s.burnDurationBonus.ToString("0.#") + "s burn");
        if (s.chainCountBonus != 0) parts.Add("+" + s.chainCountBonus + " chain");
        if (s.chainRangeBonus != 0f) parts.Add("+" + s.chainRangeBonus.ToString("0.#") + " chain rng");
        if (s.firePeriodMultiplier > 0f && Mathf.Abs(s.firePeriodMultiplier - 1f) > 0.001f)
        {
            parts.Add("x" + s.firePeriodMultiplier.ToString("0.##") + " fire");
        }
        if (s.overrideIgnoresLineOfSight)
        {
            parts.Add(s.ignoresLineOfSight ? "no LOS block" : "needs LOS");
        }
        if (s.overrideProjectileType)
        {
            parts.Add("type -> " + s.projectileType);
        }
        if (s.grantsAbility)
        {
            parts.Add("Ability: " + (string.IsNullOrEmpty(s.abilityName) ? "Special" : s.abilityName));
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "Upgrade";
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
            ? (player.CursorModeUnlocked ? "ON (click UI)" : "OFF (FPS aim)")
            : "Cursor";

        if (player != null && player.DirectionalAimActive)
        {
            hintText.text = "AIM MODE: Move mouse to aim  |  LMB / Enter / Interact: confirm  |  RMB / Esc: cancel";
        }
        else if (player != null && player.TowerMoveActive)
        {
            hintText.text = "MOVE MODE: Aim at the ground  |  LMB / Enter / Interact: confirm  |  RMB / Esc: cancel";
        }
        else if (manager.SelectedTower != null)
        {
            hintText.text = $"{toggleKey}: Cursor {cursorState}  |  Click an upgrade button  |  Esc: Close tower";
        }
        else
        {
            hintText.text = $"{toggleKey}: Cursor {cursorState}  |  Click a card or press 1-5  |  LMB/Enter: Place  |  Esc: Cancel  |  Click a tower to upgrade  |  F2: Set Money";
        }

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

        if (manager.SelectedTower != null)
        {
            RefreshTowerPanel(manager.SelectedTower);
        }

        if (mobileCursorButton != null)
        {
            bool showMobileButton = MobileSuperCheat.Instance != null
                && MobileSuperCheat.Instance.mobileSuperCheat;
            if (mobileCursorButton.gameObject.activeSelf != showMobileButton)
            {
                mobileCursorButton.gameObject.SetActive(showMobileButton);
            }
            if (showMobileButton)
            {
                bool aimingOrMoving = player != null
                    && (player.DirectionalAimActive || player.TowerMoveActive);
                mobileCursorButton.interactable = player != null && !aimingOrMoving;
                if (mobileCursorButtonLabel != null)
                {
                    mobileCursorButtonLabel.text = player != null && player.CursorModeUnlocked
                        ? "Cursor: UI"
                        : "Cursor: FPS";
                }
            }
        }
    }

    private void Update()
    {
        if (!built || manager == null)
        {
            return;
        }
        HandleMoneyEntryInput();

        int currentMoney = manager.GameManager != null ? manager.GameManager.Money : 0;
        if (currentMoney != lastSeenMoney)
        {
            // Keeps hand-card affordability / upgrade buttons in sync with
            // money changes from kills, waves, purchases and Set Money.
            Refresh();
            return;
        }
        UpdateDynamicLabels();
    }

    // ------------------------------------------------------------------
    // Set-money numeric entry
    // ------------------------------------------------------------------
    private void OpenMoneyEntry()
    {
        if (moneyEntryOpen)
        {
            return;
        }
        PlayerMovementBTD8 player = manager != null ? manager.PlayerMovement : null;
        if (player != null && (player.DirectionalAimActive || player.TowerMoveActive))
        {
            return;
        }

        moneyEntryOpen = true;
        moneyEntryBlockUntil = Time.unscaledTime + 0.15f;
        cursorWasUnlockedBeforeMoneyEntry = player != null && player.CursorModeUnlocked;
        if (player != null && !player.CursorModeUnlocked)
        {
            player.SetCursorMode(true);
        }

        int current = manager != null && manager.GameManager != null ? manager.GameManager.Money : 0;
        moneyEntryBuffer = Mathf.Max(0, current).ToString();
        moneyEntryReplaceOnNextDigit = true;
        if (moneyEntryModal != null)
        {
            moneyEntryModal.SetActive(true);
        }
        if (moneyPanel != null)
        {
            moneyPanel.SetActive(true);
        }
        UpdateMoneyDisplay();
    }

    private void CloseMoneyEntry()
    {
        if (!moneyEntryOpen)
        {
            return;
        }
        moneyEntryOpen = false;
        moneyEntryBlockUntil = Time.unscaledTime + 0.15f;
        if (moneyEntryModal != null)
        {
            moneyEntryModal.SetActive(false);
        }
        if (moneyPanel != null)
        {
            moneyPanel.SetActive(false);
        }
        PlayerMovementBTD8 player = manager != null ? manager.PlayerMovement : null;
        if (player != null && !cursorWasUnlockedBeforeMoneyEntry && player.CursorModeUnlocked)
        {
            player.SetCursorMode(false);
        }
    }

    private void UpdateMoneyDisplay()
    {
        if (moneyDisplayText != null)
        {
            string display = string.IsNullOrEmpty(moneyEntryBuffer) ? "0" : moneyEntryBuffer;
            moneyDisplayText.text = "$" + display;
        }
    }

    private void HandleMoneyKey(string key)
    {
        if (key == "<-")
        {
            BackspaceMoneyEntry();
            return;
        }
        if (key == "C")
        {
            moneyEntryBuffer = "";
            moneyEntryReplaceOnNextDigit = false;
            UpdateMoneyDisplay();
            return;
        }
        if (moneyEntryReplaceOnNextDigit)
        {
            moneyEntryBuffer = "";
            moneyEntryReplaceOnNextDigit = false;
        }
        if (moneyEntryBuffer.Length < 9)
        {
            moneyEntryBuffer += key;
        }
        UpdateMoneyDisplay();
    }

    private void BackspaceMoneyEntry()
    {
        if (moneyEntryReplaceOnNextDigit)
        {
            moneyEntryBuffer = "";
            moneyEntryReplaceOnNextDigit = false;
        }
        else if (moneyEntryBuffer.Length > 0)
        {
            moneyEntryBuffer = moneyEntryBuffer.Substring(0, moneyEntryBuffer.Length - 1);
        }
        UpdateMoneyDisplay();
    }

    private void ApplyMoneyEntry()
    {
        if (string.IsNullOrEmpty(moneyEntryBuffer))
        {
            if (manager != null)
            {
                manager.SetStatus("Enter an amount.");
            }
            return;
        }
        if (!long.TryParse(moneyEntryBuffer, out long parsed))
        {
            return;
        }
        if (parsed < 0L) parsed = 0L;
        if (parsed > 999999999L) parsed = 999999999L;
        int amount = (int)parsed;
        CloseMoneyEntry();
        if (manager != null)
        {
            manager.SetMoney(amount);
        }
    }

    private void HandleMoneyEntryInput()
    {
        if (Input.GetKeyDown(KeyCode.F2))
        {
            if (moneyEntryOpen)
            {
                CloseMoneyEntry();
            }
            else
            {
                OpenMoneyEntry();
            }
            return;
        }
        if (!moneyEntryOpen)
        {
            return;
        }

        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i))
                || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i)))
            {
                HandleMoneyKey(i.ToString());
            }
        }

        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            BackspaceMoneyEntry();
        }
        else if (Input.GetKeyDown(KeyCode.Delete))
        {
            moneyEntryBuffer = "";
            moneyEntryReplaceOnNextDigit = false;
            UpdateMoneyDisplay();
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ApplyMoneyEntry();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMoneyEntry();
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
