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
    public string StatusMessage { get; private set; } = "";
    public float StatusMessageUntil { get; private set; }
    public BTD8_Card_UI CardUI { get; private set; }
    public BTD8_Game_Manager GameManager => gameManager;
    public PlayerMovementBTD8 PlayerMovement => playerMovement;

    public event Action OnStateChanged;

    private bool subscribedToPlayer;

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
        TowerBase towerBase = placedTower.GetComponent<TowerBase>();
        if (towerBase == null)
        {
            towerBase = placedTower.AddComponent<TowerBase>();
        }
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
            for (int i = 0; i < towerPrefabs.Count; i++)
            {
                TowerPrefabEntry entry = towerPrefabs[i];
                if (entry != null && entry.prefab != null &&
                    string.Equals(entry.towerName, towerName, StringComparison.OrdinalIgnoreCase))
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
