using UnityEngine;

/// <summary>
/// Ice tower: fires normally at 0 base damage to slow slimes. Only its damage
/// path (Frost Bite) adds damage; the special path never adds damage on its own.
/// </summary>
public class IceTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Ice",
            displayName = "Ice",
            description = "Slows slimes. Deals no damage until upgraded. Cannot affect White or Zebra.",
            cost = 50,
            damage = 0,
            firePeriod = 1.0f,
            range = 75f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Ice,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Single,
            slowFactor = 0.4f,
            slowDuration = 2f
        };

        def.upgradePaths = new UpgradePath[]
        {
            // Base damage is 0; this path unlocks 1/2/3/4 damage.
            TowerUpgradeFactory.DamagePathWithTotals("Frost Bite", def.damage, def.cost, new[] { 1, 2, 3, 4 }),
            TowerUpgradeFactory.RangePath("Cryo Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Cold Snap", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Deep Freeze", includeDamageBonus: false)
        };
        return def;
    }
}
