using UnityEngine;

/// <summary>Cannon tower: large explosive splash, blocked by Black/Zebra slimes.</summary>
public class CannonTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Cannon",
            displayName = "Cannon",
            description = "Large explosive splash. Cannot damage Black or Zebra.",
            cost = 200,
            damage = 3,
            firePeriod = 2.0f,
            range = 60f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bomb,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            explosionRadius = 25f
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Bigger Bombs", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Faster Fuse", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Cluster Barrage")
        };
        return def;
    }
}
