using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TowerPrefabEntry
{
    public string towerName;
    public GameObject prefab;
}

public class BTD8_Card_Manager : MonoBehaviour
{
    [SerializeField] private int numPlayableCards = 5;

    public string[] deck = new string[]
    {
      "Basic",
      "Basic",
      "Basic",
      "Pew",
      "Shotgun",
      "Ice",
      "Fire",
      "Sniper",
      "Cannon",
      "Magician",
      "Machine Gun",
      "Ring"
    };

    public string[] hand = new string[5];

    [Header("References")]
    [SerializeField] private BTD8_Game_Manager gameManager;
    [SerializeField] private PlayerMovementBTD8 playerMovement;
    [SerializeField] private List<TowerPrefabEntry> towerPrefabs = new List<TowerPrefabEntry>();
    [SerializeField] private GameObject fallbackTowerPrefab;

    public int SelectedHandIndex { get; private set; } = -1;
    public bool HasSelection => SelectedHandIndex >= 0 && hand != null && SelectedHandIndex < hand.Length && !string.IsNullOrEmpty(hand[SelectedHandIndex]);
    public string SelectedTowerName => HasSelection ? hand[SelectedHandIndex] : null;
    public TowerBase SelectedTower { get; private set; }
    public string StatusMessage { get; private set; } = "";
    public float StatusMessageUntil { get; private set; }
    public BTD8_Card_UI CardUI { get; private set; }
    public BTD8_Game_Manager GameManager => gameManager;
    public PlayerMovementBTD8 PlayerMovement => playerMovement;

    public event Action OnStateChanged;

    private bool subscribedToPlayer;
    private bool subscribedToTowerSelection;

    private void Awake()
    {
        ResolveReferences();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ResolveReferences();

        if (numPlayableCards < 1)
        {
            numPlayableCards = 1;
        }
        if (hand == null || hand.Length != numPlayableCards)
        {
            Array.Resize(ref hand, numPlayableCards);
        }
        for (int i = 0; i < hand.Length; i++)
        {
            hand[i] = null;
        }
        if (deck == null)
        {
            deck = Array.Empty<string>();
        }

        ShuffleDeck();
        RefillHand();

        if (playerMovement != null && !subscribedToPlayer)
        {
            playerMovement.PlaceRequested += PlaceSelected;
            subscribedToPlayer = true;
        }
        if (playerMovement != null && !subscribedToTowerSelection)
        {
            playerMovement.TowerSelectionChanged += HandleTowerSelectionChanged;
            subscribedToTowerSelection = true;
            SelectedTower = playerMovement.SelectedTower;
        }

        CardUI = GetComponent<BTD8_Card_UI>();
        if (CardUI == null)
        {
            CardUI = gameObject.AddComponent<BTD8_Card_UI>();
        }
        CardUI.Initialize(this);

        NotifyStateChanged();
    }

    private void OnDestroy()
    {
        if (playerMovement != null && subscribedToPlayer)
        {
            playerMovement.PlaceRequested -= PlaceSelected;
            subscribedToPlayer = false;
        }
        if (playerMovement != null && subscribedToTowerSelection)
        {
            playerMovement.TowerSelectionChanged -= HandleTowerSelectionChanged;
            subscribedToTowerSelection = false;
        }
    }

    private void ResolveReferences()
    {
        if (gameManager == null)
        {
            gameManager = BTD8_Game_Manager.Instance != null
                ? BTD8_Game_Manager.Instance
                : FindFirstObjectByType<BTD8_Game_Manager>();
        }
        if (playerMovement == null && gameManager != null && gameManager.PlayerObject != null)
        {
            playerMovement = gameManager.PlayerObject.GetComponent<PlayerMovementBTD8>();
        }
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovementBTD8>();
        }
        if (fallbackTowerPrefab == null && playerMovement != null)
        {
            fallbackTowerPrefab = playerMovement.BasicTowerPrefab;
        }
    }

    // ------------------------------------------------------------------
    // Deck / hand
    // ------------------------------------------------------------------
    public void ShuffleDeck()
    {
        if (deck == null)
        {
            return;
        }
        int n = deck.Length;
        while (n > 1)
        {
            n--;
            int k = UnityEngine.Random.Range(0, n + 1);
            string value = deck[k];
            deck[k] = deck[n];
            deck[n] = value;
        }
    }

    /// <summary>Draws a card from the top of the deck into the first empty hand slot.</summary>
    public void DrawCard()
    {
        int slot = FindEmptyHandSlot();
        if (slot < 0 || deck == null || deck.Length == 0)
        {
            return;
        }

        string card = deck[0];
        string[] newDeck = new string[deck.Length - 1];
        if (newDeck.Length > 0)
        {
            Array.Copy(deck, 1, newDeck, 0, newDeck.Length);
        }
        deck = newDeck;
        hand[slot] = card;
    }

    private void RefillHand()
    {
        while (FindEmptyHandSlot() >= 0 && deck != null && deck.Length > 0)
        {
            DrawCard();
        }
    }

    private int FindEmptyHandSlot()
    {
        if (hand == null)
        {
            return -1;
        }
        for (int i = 0; i < hand.Length; i++)
        {
            if (string.IsNullOrEmpty(hand[i]))
            {
                return i;
            }
        }
        return -1;
    }

    private void MoveCardToBackOfDeck(string card)
    {
        if (string.IsNullOrEmpty(card))
        {
            return;
        }
        int length = deck != null ? deck.Length : 0;
        string[] newDeck = new string[length + 1];
        if (length > 0)
        {
            Array.Copy(deck, 0, newDeck, 0, length);
        }
        newDeck[length] = card;
        deck = newDeck;
    }

    // ------------------------------------------------------------------
    // Card selection flow
    // ------------------------------------------------------------------
    public void SelectCard(int handIndex)
    {
        if (hand == null || handIndex < 0 || handIndex >= hand.Length)
        {
            return;
        }
        string card = hand[handIndex];
        if (string.IsNullOrEmpty(card))
        {
            return;
        }

        // Selecting a hand card leaves the tower upgrade view.
        if (SelectedTower != null && playerMovement != null)
        {
            playerMovement.SetSelectedTower(null);
        }

        SelectedHandIndex = handIndex;
        TryGetTowerPrefab(card, out GameObject prefab);
        if (playerMovement != null)
        {
            playerMovement.BeginTowerPlacement(card, prefab);
        }
        SetStatus("");
        NotifyStateChanged();
    }

    /// <summary>Cancel placement mode without changing the hand or deck.</summary>
    public void CancelSelection()
    {
        if (!HasSelection)
        {
            return;
        }
        SelectedHandIndex = -1;
        if (playerMovement != null)
        {
            playerMovement.CancelTowerPlacement();
        }
        SetStatus("");
        NotifyStateChanged();
    }

    /// <summary>Dump the selected card to the back of the deck and draw a replacement.</summary>
    public void DumpCard()
    {
        if (!HasSelection)
        {
            return;
        }

        string card = hand[SelectedHandIndex];
        hand[SelectedHandIndex] = null;
        SelectedHandIndex = -1;

        if (playerMovement != null)
        {
            playerMovement.CancelTowerPlacement();
        }

        MoveCardToBackOfDeck(card);
        RefillHand();
        SetStatus("");
        NotifyStateChanged();
    }

    public void PlaceSelected()
    {
        if (!HasSelection)
        {
            return;
        }

        string card = hand[SelectedHandIndex];
        int cardCost = GetTowerCost(card);

        if (gameManager != null && !gameManager.CanAfford(cardCost))
        {
            SetStatus("Not enough money!");
            return;
        }
        if (playerMovement == null)
        {
            SetStatus("No player found.");
            return;
        }
        if (!playerMovement.HasPlacementTarget)
        {
            SetStatus("Aim at the ground to place.");
            return;
        }
        if (!playerMovement.PlacementValid)
        {
            SetStatus("Invalid placement.");
            return;
        }

        if (!playerMovement.TryPlaceCurrentTower(out GameObject placedTower) || placedTower == null)
        {
            SetStatus("Invalid placement.");
            return;
        }

        if (gameManager != null)
        {
            gameManager.SpendMoney(cardCost);
        }

        TowerDefinition definition = BTD8_TowerCatalog.Get(card);
        TowerBase towerBase = EnsureTowerComponent(placedTower, card);
        if (definition != null)
        {
            towerBase.ApplyDefinition(definition);
        }
        else
        {
            towerBase.towerName = card;
        }
        towerBase.cost = cardCost;

        hand[SelectedHandIndex] = null;
        SelectedHandIndex = -1;
        playerMovement.CancelTowerPlacement();
        MoveCardToBackOfDeck(card);
        RefillHand();

        SetStatus("");
        NotifyStateChanged();
    }

    /// <summary>
    /// Ensures a placed object has the per-tower component class matching its
    /// card (all current visuals share the Basic prefab, so the component is
    /// swapped to e.g. SniperTower/IceTower at placement time).
    /// </summary>
    private static TowerBase EnsureTowerComponent(GameObject placedTower, string card)
    {
        Type desiredType = BTD8_TowerCatalog.GetComponentType(card) ?? typeof(BasicTower);
        TowerBase existing = placedTower.GetComponent<TowerBase>();
        if (existing != null && existing.GetType() == desiredType)
        {
            return existing;
        }

        if (existing != null)
        {
            // Remove immediately so the old class cannot run for a frame or
            // stay as the component returned by GetComponent<TowerBase>().
            DestroyImmediate(existing);
        }

        TowerBase added = placedTower.AddComponent(desiredType) as TowerBase;
        if (added == null)
        {
            added = placedTower.AddComponent<BasicTower>();
        }
        return added;
    }

    public bool CanPlaceSelected(out string reason)
    {
        reason = "";
        if (!HasSelection)
        {
            reason = "No card selected";
            return false;
        }

        string card = SelectedTowerName;
        int cardCost = GetTowerCost(card);
        if (gameManager != null && !gameManager.CanAfford(cardCost))
        {
            reason = "Not enough money";
            return false;
        }
        if (playerMovement == null)
        {
            reason = "No player found";
            return false;
        }
        if (!playerMovement.PlacementModeActive)
        {
            reason = "Placement mode inactive";
            return false;
        }
        if (!playerMovement.HasPlacementTarget)
        {
            reason = "Aim at the ground";
            return false;
        }
        if (!playerMovement.PlacementValid)
        {
            reason = "Invalid placement";
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------
    // Tower selection / upgrades / utilities
    // ------------------------------------------------------------------
    private void HandleTowerSelectionChanged(TowerBase tower)
    {
        if (SelectedTower == tower)
        {
            return;
        }

        if (tower != null && HasSelection)
        {
            SelectedHandIndex = -1;
            if (playerMovement != null)
            {
                playerMovement.CancelTowerPlacement();
            }
        }

        SelectedTower = tower;
        SetStatus("");
        NotifyStateChanged();
    }

    public void CloseTowerSelection()
    {
        if (playerMovement != null)
        {
            playerMovement.SetSelectedTower(null);
        }
    }

    public bool TryUpgradeSelected(int pathIndex)
    {
        if (SelectedTower == null)
        {
            return false;
        }
        if (!SelectedTower.CanPurchaseUpgrade(pathIndex, out string reason))
        {
            SetStatus(reason);
            NotifyStateChanged();
            return false;
        }
        if (!SelectedTower.TryUpgradePath(pathIndex))
        {
            SetStatus("Upgrade failed.");
            NotifyStateChanged();
            return false;
        }
        SetStatus(SelectedTower.GetUpgradePathName(pathIndex) + " upgraded!");
        NotifyStateChanged();
        return true;
    }

    public void ActivateSelectedAbility()
    {
        if (SelectedTower == null)
        {
            return;
        }
        if (!SelectedTower.HasAbility)
        {
            SetStatus("Unlock Special tier IV first.");
            NotifyStateChanged();
            return;
        }
        if (!SelectedTower.ActivateAbility())
        {
            SetStatus(SelectedTower.AbilityActive ? "Ability already active." : "Ability on cooldown.");
            NotifyStateChanged();
            return;
        }
        SetStatus(SelectedTower.AbilityName + " activated!");
        NotifyStateChanged();
    }

    public void CycleSelectedTargeting()
    {
        if (SelectedTower == null)
        {
            return;
        }
        SelectedTower.CycleTargeting();
        SetStatus("Targeting: " + SelectedTower.targeting);
        NotifyStateChanged();
    }

    public void BeginSelectedDirectionalAim()
    {
        if (SelectedTower == null || playerMovement == null)
        {
            return;
        }
        playerMovement.BeginDirectionalAim(SelectedTower);
        if (playerMovement.DirectionalAimActive)
        {
            SetStatus("Aim mode: look around, LMB/Interact confirm, RMB/Esc cancel.");
        }
        else
        {
            SetStatus("Aim mode cancelled.");
        }
        NotifyStateChanged();
    }

    public void BeginSelectedTowerMove()
    {
        if (SelectedTower == null || playerMovement == null)
        {
            return;
        }
        playerMovement.BeginTowerMove(SelectedTower);
        if (playerMovement.TowerMoveActive)
        {
            SetStatus("Move mode: aim at the ground, LMB/Interact confirm, RMB/Esc cancel.");
        }
        else
        {
            SetStatus("Move mode cancelled.");
        }
        NotifyStateChanged();
    }

    public void SetMoney(int amount)
    {
        if (gameManager == null)
        {
            gameManager = BTD8_Game_Manager.Instance;
        }
        if (gameManager == null)
        {
            SetStatus("No game manager found.");
            NotifyStateChanged();
            return;
        }
        gameManager.SetMoney(amount);
        SetStatus("Money set to $" + gameManager.Money);
        NotifyStateChanged();
    }

    // ------------------------------------------------------------------
    // Tower info / prefab lookup
    // ------------------------------------------------------------------
    public int GetTowerCost(string towerName)
    {
        if (gameManager != null)
        {
            int managerCost = gameManager.GetTowerCost(towerName);
            if (managerCost > 0)
            {
                return managerCost;
            }
        }
        TowerDefinition def = BTD8_TowerCatalog.Get(towerName);
        return def != null ? def.cost : 0;
    }

    public string GetTowerDescription(string towerName)
    {
        TowerDefinition def = BTD8_TowerCatalog.Get(towerName);
        return def != null ? def.description : "";
    }

    public bool TryGetTowerPrefab(string towerName, out GameObject prefab)
    {
        prefab = null;
        if (string.IsNullOrEmpty(towerName))
        {
            return false;
        }

        if (towerPrefabs != null)
        {
            string requestedKey = BTD8_TowerCatalog.NormalizeKey(towerName);
            for (int i = 0; i < towerPrefabs.Count; i++)
            {
                TowerPrefabEntry entry = towerPrefabs[i];
                if (entry == null || entry.prefab == null)
                {
                    continue;
                }
                string entryKey = BTD8_TowerCatalog.NormalizeKey(entry.towerName ?? "");
                if (entryKey == requestedKey || IsAliasPair(entryKey, requestedKey))
                {
                    prefab = entry.prefab;
                    return true;
                }
            }
        }

        string clean = towerName.Replace(" ", "");
        prefab = Resources.Load<GameObject>("BTD8/Towers/" + clean);
        if (prefab == null)
        {
            prefab = Resources.Load<GameObject>("BTD8/Towers/" + towerName);
        }
        if (prefab != null)
        {
            return true;
        }

        if (fallbackTowerPrefab == null && playerMovement != null)
        {
            fallbackTowerPrefab = playerMovement.BasicTowerPrefab;
        }
        prefab = fallbackTowerPrefab;
        return prefab != null;
    }

    private static bool IsAliasPair(string a, string b)
    {
        // The GM prefab entry is named "Wizard" while the card/catalog uses
        // "Magician"; both refer to the same wizard-model tower prefab.
        return (a == "wizard" && b == "magician") || (a == "magician" && b == "wizard");
    }

    public void SetStatus(string message, float seconds = 2.5f)
    {
        StatusMessage = message ?? "";
        StatusMessageUntil = string.IsNullOrEmpty(StatusMessage) ? 0f : Time.unscaledTime + Mathf.Max(0.1f, seconds);
    }

    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke();
        if (CardUI != null)
        {
            CardUI.Refresh();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!string.IsNullOrEmpty(StatusMessage) && StatusMessageUntil > 0f && Time.unscaledTime > StatusMessageUntil)
        {
            StatusMessage = "";
            StatusMessageUntil = 0f;
        }

        // While the set-money numeric entry is open (or just closed via Esc),
        // its keys belong to the UI.
        if (CardUI != null && (CardUI.MoneyEntryOpen || CardUI.MoneyEntryInputBlocked))
        {
            return;
        }
        // Aim/move modes own their confirm/cancel keys (handled by PlayerMovementBTD8).
        if (playerMovement != null && (playerMovement.DirectionalAimActive || playerMovement.TowerMoveActive))
        {
            return;
        }

        // Optional keyboard shortcuts (work in both cursor and locked modes).
        if (!HasSelection)
        {
            for (int i = 0; i < numPlayableCards && i < 9; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                {
                    SelectCard(i);
                    break;
                }
            }

            if (SelectedTower != null
                && Input.GetKeyDown(KeyCode.Escape)
                && (playerMovement == null || !playerMovement.BlockSelectionEscape))
            {
                CloseTowerSelection();
            }
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelSelection();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                PlaceSelected();
            }
        }
    }
}
