using System.Collections.Generic;
using UnityEngine;

/// <summary>Ring tower: fires an aimed ring of rays that sweep the track.</summary>
public class RingTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Ring",
            displayName = "Ring",
            description = "Fires an aimed ring of rays that sweep the track.",
            cost = 900,
            damage = 2,
            firePeriod = 1.2f,
            range = 50f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Fire,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Ring,
            projectileCount = 8,
            pierce = 1
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Searing Rays", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Rapid Ring", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Ring of Fire")
        };
        return def;
    }

    protected override void StartAttack(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }
        FireRing(primary);
        ResetAttackTimer(EffectiveFirePeriod);
        RaiseFired(primary);
    }

    private void FireRing(BTD8_Slime primary)
    {
        GetAimDirection(primary, out Vector3 origin, out Vector3 aimDir);
        Vector3 flatAim = GetFlatDirection(aimDir, transform.forward).normalized;
        int count = Mathf.Max(1, EffectiveProjectileCount);
        float step = 360f / count;
        List<Vector3> samples = GetSplineSamples();

        for (int i = 0; i < count; i++)
        {
            Vector3 rayDir = Quaternion.AngleAxis(step * i, Vector3.up) * flatAim;
            FireSplineRay(origin, rayDir, samples);
        }
    }
}
