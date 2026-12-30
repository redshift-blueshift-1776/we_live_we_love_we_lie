using UnityEngine;

/// <summary>Pew tower: fires a sequential burst of aimed shots.</summary>
public class PewTower : TowerBase
{
    private int burstShotsRemaining;
    private float burstTimer;

    public override bool IsBursting => burstShotsRemaining > 0;

    public static TowerDefinition CreateDefinition()
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = "Pew",
            displayName = "Pew",
            description = "Fires a sequential burst of aimed shots.",
            cost = 75,
            damage = 2,
            firePeriod = 1.0f,
            range = 60f,
            physicalRadius = 5f,
            projectileType = TowerBase.ProjectileType.Bullet,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = TowerBase.FiringPattern.Pew,
            projectileCount = 3,
            burstInterval = 0.12f
        };

        UpgradePath special = TowerUpgradeFactory.SpecialPath(def, "Rapid Volley");
        // Pew's sequential shot count grows with its special path upgrades.
        if (special.tiers.Length > 0 && special.tiers[0] != null)
        {
            special.tiers[0].projectileCountBonus = Mathf.Max(special.tiers[0].projectileCountBonus, 1);
            special.tiers[0].pierceBonus = 5;
        }
        if (special.tiers.Length > 2 && special.tiers[2] != null)
        {
            special.tiers[2].projectileCountBonus += 1;
            special.tiers[0].pierceBonus = 10;
        }

        def.upgradePaths = new UpgradePath[]
        {
            TowerUpgradeFactory.DamagePath("Heavy Bolts", def.damage, def.cost),
            TowerUpgradeFactory.RangePath("Long Range", def.range, def.cost),
            TowerUpgradeFactory.FireRatePath("Rapid Fire", def.firePeriod, def.cost),
            special
        };
        return def;
    }

    protected override void StartAttack(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

        int count = Mathf.Max(1, EffectiveProjectileCount);
        FirePewShot(primary);
        burstShotsRemaining = count - 1;
        burstTimer = Mathf.Max(0f, burstInterval);
        ResetAttackTimer(EffectiveFirePeriod + Mathf.Max(0f, burstInterval) * (count - 1));
        RaiseFired(primary);
    }

    protected override bool TickAttackOverride(float dt)
    {
        if (burstShotsRemaining <= 0)
        {
            return false;
        }

        if (CurrentTarget == null || !IsTargetValid(CurrentTarget))
        {
            CurrentTarget = SelectTarget();
        }
        if (CurrentTarget == null)
        {
            burstShotsRemaining = 0;
            attackTimer = 0f;
            return true;
        }

        RotateTowards(GetAimPoint(CurrentTarget), dt);
        burstTimer -= dt;

        while (burstShotsRemaining > 0 && burstTimer <= 0f)
        {
            if (CurrentTarget == null || !IsTargetValid(CurrentTarget))
            {
                CurrentTarget = SelectTarget();
            }
            if (CurrentTarget == null)
            {
                burstShotsRemaining = 0;
                break;
            }

            FirePewShot(CurrentTarget);
            burstShotsRemaining--;
            burstTimer += Mathf.Max(0f, burstInterval);
        }

        return true;
    }

    private void FirePewShot(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }
        GetAimDirection(primary, out Vector3 origin, out Vector3 direction);
        FireProjectile(origin, direction, primary);
    }
}
