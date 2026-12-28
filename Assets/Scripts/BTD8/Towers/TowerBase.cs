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

    public enum ProjectileType
    {
        Bullet,
        Ice, // Can't damage white
        Fire,
        Bomb, // Can't damage black
        Magic, // Can't damage purple
        Omni // Omni can damage anything
    }

    public int cost = 50;
    public float range = 50f;
    public float physicalRadius = 5f;
    public int damage = 1;
    public int pierce = 0;
    public float firePeriod = 3f;
    public string towerName = "Basic";
    public int[] upgrades = new int[4]; // Only two can be nonzero, only one can be 3 or 4. Max 4 for each entry.
    public Targeting targeting;
    public ProjectileType projectileType;
    [SerializeField] private GameObject container; // Container of the visual

    [Header("Upgrades")]
    public int[] path1damages; // Path 1 will always be for damage
    public int[] path2ranges; // Path 2 will always be for range
    public int[] path3firePeriods; // Path 3 will always be for fire speed
    // Path 4 will be special and will include an ability as the last upgrade.
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        upgrades = new int[4];
        targeting = Targeting.First;
    }

    public bool AttemptDamage(BTD8_Slime slime, int damage)
    {
        if (slime.Type == SlimeType.Black && projectileType == ProjectileType.Bomb)
        {
            return false;
        }
        if (slime.Type == SlimeType.Zebra && projectileType == ProjectileType.Bomb)
        {
            return false;
        }
        if (slime.Type == SlimeType.White && projectileType == ProjectileType.Ice)
        {
            return false;
        }
        if (slime.Type == SlimeType.Zebra && projectileType == ProjectileType.Ice)
        {
            return false;
        }
        if (slime.Type == SlimeType.Lead && projectileType == ProjectileType.Bullet)
        {
            return false;
        }
        return true;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
