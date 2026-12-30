using System.Collections.Generic;
using UnityEngine;

/// <summary>Shotgun tower: aimed center pellet plus side rays along the spline.</summary>
public class ShotgunTower : TowerBase
{
    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Shotgun",
            displayName = "Shotgun",
            description = "Fires an aimed center pellet plus left/right pellets.",
            cost = 150,
            damage = 1,
            firePeriod = 1.2f,
            range = 35f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bullet,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Shotgun,
            projectileCount = 3,
            projectileSpreadAngle = 30f
        };

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Heavy Shells", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Pump Action", def.firePeriod, def.cost),
            TowerUpgradeFactory.SpecialPath(def, "Buckshot Storm")
        };
        return def;
    }

    protected override void StartAttack(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }
        FireShotgun(primary);
        ResetAttackTimer(EffectiveFirePeriod);
        RaiseFired(primary);
    }

    private void FireShotgun(BTD8_Slime primary)
    {
        GetAimDirection(primary, out Vector3 origin, out Vector3 aimDir);

        // Center projectile goes straight at the intended target.
        FireProjectile(origin, aimDir, primary);

        Vector3 flatAim = GetFlatDirection(aimDir, transform.forward).normalized;
        float halfAngle = EffectiveSpreadAngle > 0f
            ? Mathf.Max(1f, EffectiveSpreadAngle * 0.5f)
            : 15f;
        int count = Mathf.Max(1, EffectiveProjectileCount);
        if (count <= 1)
        {
            return;
        }

        List<Vector3> samples = GetSplineSamples();
        int remaining = count - 1;
        int pairs = remaining / 2;
        for (int pair = 1; pair <= pairs; pair++)
        {
            // Base Shotgun (3 pellets): 15 degrees left and 15 degrees right.
            // Extra pellets continue outward in symmetric pairs when upgraded.
            float angle = halfAngle * pair;
            Vector3 rightDir = Quaternion.AngleAxis(angle, Vector3.up) * flatAim;
            Vector3 leftDir = Quaternion.AngleAxis(-angle, Vector3.up) * flatAim;
            FireSplineRay(origin, rightDir, samples);
            FireSplineRay(origin, leftDir, samples);
        }
        if (remaining > 0 && remaining % 2 == 1)
        {
            // Odd extra pellet (e.g. 4 total) fires straight ahead along the aim.
            FireSplineRay(origin, flatAim, samples);
        }
    }
}
