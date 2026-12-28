using UnityEngine;
using TMPro;

public class BTD8_Game_Manager : MonoBehaviour
{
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
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (difficulty == 0)
        {
            maxHealth = 200;
        }
        if (difficulty == 1)
        {
            maxHealth = 150;
        }
        else
        {
            maxHealth = 100;
        }
        health = maxHealth;
    }

    public void Die()
    {
        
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

    public void UpdateUI()
    {
        healthText.text = "Health: " + health + "/" + maxHealth;
        moneyText.text = "$" + money;
        roundText.text = "Round: " + round;
    }

    // Update is called once per frame
    void Update()
    {
        UpdateUI();
    }
}
