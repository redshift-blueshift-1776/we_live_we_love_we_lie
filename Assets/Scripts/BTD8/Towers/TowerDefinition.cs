using System;
using UnityEngine;

/// <summary>
/// Path 4 (special) upgrade tier data. Each tier is applied cumulatively on top of
/// the previous path 4 tiers when computing a tower's effective stats.
/// </summary>
[Serializable]
public class SpecialUpgradeTier
{
    public int cost = 100;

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
    [Tooltip("Tier 4 of path 4 is expected to grant the tower's active ability.")]
    public bool grantsAbility = false;
    public string abilityName = "";
    [TextArea] public string abilityDescription = "";

    public SpecialUpgradeTier Clone()
    {
        return (SpecialUpgradeTier)MemberwiseClone();
    }
}

/// <summary>
/// Inspector-friendly description of a tower type: base stats, tower-specific
/// projectile parameters and placeholder upgrade values.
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

    [Header("Upgrade Values (tiers 1-4)")]
    public int[] path1Damages = new int[4];
    public int[] path1Costs = new int[4];
    public float[] path2Ranges = new float[4];
    public int[] path2Costs = new int[4];
    public float[] path3FirePeriods = new float[4];
    public int[] path3Costs = new int[4];
    public SpecialUpgradeTier[] path4Upgrades = new SpecialUpgradeTier[0];
}
