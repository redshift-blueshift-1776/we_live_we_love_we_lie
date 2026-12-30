using UnityEngine;

/// <summary>Basic tower: single aimed shot, generic damage/range/rate paths.</summary>
public class BasicTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Basic",
            displayName = "Basic",
            description = "Reliable all-rounder.",
            cost = 50,
            damage = 1,
            firePeriod = 0.8f,
            range = 50f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bullet,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Heavy Rounds", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Rapid Fire", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Overclock")
        };
        return def;
    }
}
