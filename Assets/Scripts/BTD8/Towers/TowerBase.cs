using UnityEngine;

public class TowerBase : MonoBehaviour
{
    public enum Targeting
    {
        First,
        Last,
        Strong,
        Directional
    }

    public int cost = 50;
    public float range = 50f;
    public float physicalRadius = 5f;
    public int damage = 1;
    public int pierce = 0;
    public float firePeriod = 3f;
    public string towerName = "Basic";
    public int[] upgrades = new int[4];
    public Targeting targeting;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        upgrades = new int[4];
        targeting = Targeting.First;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
