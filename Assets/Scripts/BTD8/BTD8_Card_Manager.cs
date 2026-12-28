using UnityEngine;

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

    public void ShuffleDeck()
    {
        int n = deck.Length;
        while (n > 1)
        {
            n--;
            int k = UnityEngine.Random.Range(0, n + 1);
            string value = deck[k];
            deck[k] = deck[n];
            deck[n] = value;
        }
        return;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Draws a card from deck and puts it into hand. Should call tower place.
    public void DrawCard()
    {
        
    }

    public void DumpCard()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
