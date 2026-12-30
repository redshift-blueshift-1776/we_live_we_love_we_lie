using System;
using UnityEngine;

/// <summary>
/// One purchasable tier on an upgrade path. Bonuses are cumulative across all
/// purchased tiers on every path; firePeriodMultiplier multiplies the current
/// period (lower is faster). A tier can optionally grant the tower's active
/// ability, override its projectile type, or ignore line of sight.
/// </summary>
[Serializable]
public class UpgradeTier
{
    public int cost = 100;

    [Tooltip("Optional custom UI text. Leave empty to auto-generate from the bonuses below.")]
    [TextArea] public string description = "";

    // Stat changes applied by this tier.
    public int damageBonus = 0;
    public float rangeBonus = 0f;
    [Tooltip("Multiplies the tower's fire period. Lower is faster. 1 = no change.")]
    public float firePeriodMultiplier = 1f;
    public int projectileCountBonus = 0;
    public float projectileSpreadAngleBonus = 0f;
    public int pierceBonus = 0;
    public float explosionRadiusBonus = 0f;
    public float slowFactorBonus = 0f;
    public float slowDurationBonus = 0f;
    public float burnDpsBonus = 0f;
    public float burnDurationBonus = 0f;
    public int chainCountBonus = 0;
    public float chainRangeBonus = 0f;
    public bool overrideIgnoresLineOfSight = false;
    public bool ignoresLineOfSight = false;

    [Header("Projectile Override")]
    public bool overrideProjectileType = false;
    public TowerBase.ProjectileType projectileType = TowerBase.ProjectileType.Bullet;

    [Header("Ability")]
    [Tooltip("Unlocking this tier grants the tower's active ability.")]
    public bool grantsAbility = false;
    public string abilityName = "";
    [TextArea] public string abilityDescription = "";

    public UpgradeTier Clone()
    {
        return (UpgradeTier)MemberwiseClone();
    }
}

/// <summary>
/// A named upgrade path with four tiers. Towers can define any four paths they
/// want (for example Sniper uses a Pierce path instead of Range), so the UI and
/// purchasing flow never need to hard-code what each path does.
/// </summary>
[Serializable]
public class UpgradePath
{
    public string pathName = "Upgrade";
    [TextArea] public string description = "";
    public UpgradeTier[] tiers = new UpgradeTier[4];

    public UpgradeTier GetTier(int tierIndex)
    {
        if (tiers == null || tierIndex < 0 || tierIndex >= tiers.Length)
        {
            return null;
        }
        return tiers[tierIndex];
    }

    public UpgradePath Clone()
    {
        UpgradePath copy = new UpgradePath
        {
            pathName = pathName,
            description = description,
            tiers = new UpgradeTier[4]
        };
        if (tiers != null)
        {
            for (int i = 0; i < copy.tiers.Length && i < tiers.Length; i++)
            {
                copy.tiers[i] = tiers[i] != null ? tiers[i].Clone() : null;
            }
        }
        return copy;
    }
}

/// <summary>
/// Inspector-friendly description of a tower type: base stats, tower-specific
/// projectile parameters and placeholder upgrade paths.
/// </summary>
[Serializable]
public class TowerDefinition
{
    [Header("Identity")]
    public string towerName = "Basic";
    public string displayName = "Basic";
    [TextArea] public string description = "";
    public int cost = 50;

    [Header("Base Combat")]
    public float range = 50f;
    public float physicalRadius = 5f;
    public int damage = 1;
    public int pierce = 0;
    public float firePeriod = 1f;
    public TowerBase.Targeting defaultTargeting = TowerBase.Targeting.First;
    public TowerBase.ProjectileType projectileType = TowerBase.ProjectileType.Bullet;

    [Header("Tower-Specific Parameters")]
    public TowerBase.FiringPattern firingPattern = TowerBase.FiringPattern.Single;
    public int projectileCount = 1;
    [Tooltip("Total cone angle in degrees for multi-projectile towers.")]
    public float projectileSpreadAngle = 0f;
    [Tooltip("Delay between sequential shots for Pew-style bursts.")]
    public float burstInterval = 0.12f;
    [Tooltip("Half-angle of the cone used by Directional targeting.")]
    public float directionalAimConeAngle = 35f;
    [Tooltip("Legacy radial flag kept for serialized data compatibility.")]
    public bool radialSpread = false;
    public float explosionRadius = 0f;
    public float pierceRadius = 1.5f;
    [Tooltip("Fraction of movement speed removed while slowed (0.4 = 40% slower).")]
    public float slowFactor = 0f;
    public float slowDuration = 0f;
    public float burnDps = 0f;
    public float burnDuration = 0f;
    public int chainCount = 0;
    public float chainRange = 0f;
    public float chainDamageMultiplier = 0.5f;
    public bool ignoresLineOfSight = false;

    [Header("Upgrade Paths (4 paths x 4 tiers)")]
    public UpgradePath[] upgradePaths = new UpgradePath[4];
}
