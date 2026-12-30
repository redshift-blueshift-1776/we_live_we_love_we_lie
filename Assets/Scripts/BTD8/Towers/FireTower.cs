using UnityEngine;

/// <summary>Fire tower: applies burn damage over time.</summary>
public class FireTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Fire",
            displayName = "Fire",
            description = "Sets slimes on fire for damage over time.",
            cost = 100,
            damage = 1,
            firePeriod = 1.2f,
            range = 45f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Fire,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            burnDps = 1f,
            burnDuration = 3f
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Hotter Flames", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Rapid Fire", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Inferno")
        };
        return def;
    }
}
