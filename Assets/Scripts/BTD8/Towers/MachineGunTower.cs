using UnityEngine;

/// <summary>Machine Gun tower: very fast single-target fire rate.</summary>
public class MachineGunTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Machine Gun",
            displayName = "Machine Gun",
            description = "Very fast fire rate.",
            cost = 600,
            damage = 1,
            firePeriod = 0.08f,
            range = 55f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bullet,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            projectileCount = 1,
            projectileSpreadAngle = 5f
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Heavy Caliber", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Trigger Finger", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Suppressing Fire")
        };
        return def;
    }
}
