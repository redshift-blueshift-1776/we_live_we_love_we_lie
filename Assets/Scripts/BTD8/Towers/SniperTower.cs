using UnityEngine;

/// <summary>
/// Sniper tower: unlimited range, so it gets no range path. Instead it uses a
/// Pierce path and a Shrapnel Shot special path (plus the Focus Fire ability).
/// </summary>
public class SniperTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Sniper",
            displayName = "Sniper",
            description = "Extreme-range shots that pierce targets. Shrapnel upgrades add splash.",
            cost = 125,
            damage = 4,
            firePeriod = 2.0f,
            range = 5000f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bullet,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            pierce = 2,
            pierceRadius = 1f
        };

        UpgradePath special = TowerUpgradeFactory.SpecialPath(def, "Focus Fire");
        // Shrapnel Shot: splashes damage around the primary target.
        float[] shrapnel =
        {
            5f,
            5f,
            6f,
            6f
        };
        for (int i = 0; i < special.tiers.Length && i < shrapnel.Length; i++)
        {
            if (special.tiers[i] != null)
            {
                special.tiers[i].explosionRadiusBonus += shrapnel[i];
            }
        }
        special.description = "Shrapnel Shot: hits splash damage around the target.";

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("High-Caliber", def.damage, def.cost),
            TowerUpgradeFactory.PiercePath("Piercing Bolts", def.cost),
            TowerUpgradeFactory.FireRatePath("Quick Bolt", def.firePeriod, def.cost),
            special
        };
        return def;
    }
}
