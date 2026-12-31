using UnityEngine;

/// <summary>Magician tower: chains magic between slimes and ignores blocking towers.</summary>
public class MagicianTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Magician",
            displayName = "Magician",
            description = "Chains magic between slimes and ignores towers blocking shots.",
            cost = 250,
            damage = 3,
            firePeriod = 1.0f,
            range = 55f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Magic,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            chainCount = 2,
            chainRange = 20f,
            ignoresLineOfSight = true
        };

        UpgradePath special = TowerUpgradeFactory.SpecialPath(def, "Grand Finale");
        // Magician's special tier IV becomes Omni (can now damage Purple slimes).
        if (special.tiers.Length >= 4 && special.tiers[3] != null)
        {
            special.tiers[3].overrideProjectileType = true;
            special.tiers[3].projectileType = TowerBase.ProjectileType.Omni;
        }

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Arcane Power", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Rapid Cast", def.firePeriod, def.cost),
            special
        };
        return def;
    }
}
