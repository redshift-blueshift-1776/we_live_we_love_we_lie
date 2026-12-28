using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class BTD8_Game_Manager : MonoBehaviour
{
    public static BTD8_Game_Manager Instance { get; private set; }

    [SerializeField] private GameObject player;
    [SerializeField] private EndlessSpawner endlessSpawner;

    [Header("Game Stats")]
    public int health = 100;
    public int maxHealth = 100;
    public int money = 150;
    public int round = 1;
    public int difficulty = 0; // Easy: 0. Medium: 1. Hard: 2.
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private GameObject loseCanvas;

    [SerializeField] private bool debug = false;

    public Dictionary<string, int> towerCosts = new()
    {
        {"Basic", 50},
        {"Pew", 75},
        {"Shotgun", 150},
        {"Ice", 50},
        {"Fire", 100},
        {"Sniper", 125},
        {"Cannon", 200},
        {"Magician", 250},
        {"Machine Gun", 600},
        {"Ring", 900}
    };

    public GameObject PlayerObject => player;
    public EndlessSpawner EndlessSpawner => endlessSpawner;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        loseCanvas.SetActive(false);
        if (difficulty == 0)
        {
            maxHealth = 200;
        }
        else if (difficulty == 1)
        {
            maxHealth = 150;
        }
        else
        {
            maxHealth = 100;
        }
        health = maxHealth;

        if (debug)
        {
            maxHealth = 1000000;
            health = maxHealth;
            money = 1000000;
        }
    }

    public void Die()
    {
        if (loseCanvas != null)
        {
            loseCanvas.SetActive(true);
        }
    }

    public void SubtractHealth(int damage)
    {
        health -= damage;
        if (health < 0)
        {
            Die();
        }
    }

    public void IncreaseRound()
    {
        round++;
    }

    public void IncreaseMoney(int gain)
    {
        money += gain;
    }

    public bool CanAfford(int cost)
    {
        return cost <= 0 || money >= cost;
    }

    public bool SpendMoney(int cost)
    {
        if (cost < 0)
        {
            return false;
        }
        if (money < cost)
        {
            return false;
        }
        money -= cost;
        return true;
    }

    public int GetTowerCost(string towerName)
    {
        if (string.IsNullOrEmpty(towerName))
        {
            return 0;
        }
        if (towerCosts != null && towerCosts.TryGetValue(towerName, out int cost))
        {
            return cost;
        }
        TowerDefinition definition = BTD8_TowerCatalog.Get(towerName);
        if (definition != null)
        {
            if (towerCosts != null)
            {
                towerCosts[towerName] = definition.cost;
            }
            return definition.cost;
        }
        return 0;
    }

    public void UpdateUI()
    {
        if (healthText != null)
        {
            healthText.text = "Health: " + health + "/" + maxHealth;
        }
        if (moneyText != null)
        {
            moneyText.text = "$" + money;
        }
        if (roundText != null)
        {
            roundText.text = "Round: " + round;
        }
    }

    // Update is called once per frame
    void Update()
    {
        UpdateUI();
    }

    public void ToMenu()
    {
        // Will return to the BTD8 Menu once we make that
    }

    public void RestartGame()
    {
        // Reload scene
    }
}
