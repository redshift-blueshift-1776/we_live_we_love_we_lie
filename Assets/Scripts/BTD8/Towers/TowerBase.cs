using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

public class TowerBase : MonoBehaviour
{
    public enum Targeting
    {
        First,
        Last,
        Strong,
        Directional
    }

    public enum ProjectileType
    {
        Bullet,
        Ice, // Can't damage white
        Fire,
        Bomb, // Can't damage black
        Magic, // Can't damage purple
        Omni // Omni can damage anything
    }

    public enum FiringPattern
    {
        Single,  // One aimed projectile per attack.
        Shotgun, // Aimed center projectile plus plane-rotated side rays intersected with the spline.
        Pew,     // Sequential aimed projectiles with a delay between each shot.
        Ring     // Aimed ring of projectiles (45 degrees apart for 8), rays intersected with the spline.
    }

    public const int DamagePath = 0;
    public const int RangePath = 1;
    public const int FireRatePath = 2;
    public const int SpecialPath = 3;
    public const int MaxTier = 4;

    [Header("Base Stats (placeholder values)")]
    public int cost = 50;
    public float range = 50f;
    public float physicalRadius = 5f;
    public int damage = 1;
    public int pierce = 0;
    public float firePeriod = 3f;
    public string towerName = "Basic";
    public int[] upgrades = new int[4]; // Only two can be nonzero, only one can be 3 or 4. Max 4 for each entry.
    public Targeting targeting;
    public ProjectileType projectileType;

    [Header("Tower-Specific Parameters")]
    public FiringPattern firingPattern = FiringPattern.Single;
    public int projectileCount = 1;
    [Tooltip("Total cone angle in degrees for Shotgun-style patterns.")]
    public float projectileSpreadAngle = 0f;
    [Tooltip("Delay between sequential shots for Pew-style bursts.")]
    [Min(0f)] public float burstInterval = 0.12f;
    [Tooltip("Half-angle of the cone in which Directional targeting will acquire slimes.")]
    [Range(1f, 180f)] public float directionalAimConeAngle = 35f;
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

    [Header("Visual / Combat")]
    [SerializeField] private GameObject container; // Container of the visual
    [SerializeField] private Transform turretPivot;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float targetAimHeight = 1.5f;
    [SerializeField] private float targetRefreshInterval = 0.1f;
    [SerializeField] private LayerMask lineOfSightMask = ~0;
    [SerializeField] private bool showTracers = true;
    [SerializeField] private float tracerDuration = 0.06f;
    [Tooltip("Horizontal distance from a spline/ray intersection at which a slime is considered hit.")]
    [SerializeField, Min(0.1f)] private float splineHitRadius = 4f;

    [Header("Abilities (Path 4 Tier 4)")]
    [SerializeField] private float abilityDuration = 8f;
    [SerializeField] private float abilityCooldown = 25f;
    [SerializeField] private float abilityDamageMultiplier = 2f;
    [SerializeField] private float abilityFirePeriodMultiplier = 0.5f;
    [SerializeField] private float abilityRangeMultiplier = 1.25f;

    [Header("Upgrades")]
    public int[] path1damages = new int[4]; // Path 1 is always damage. Values are totals at tier 1-4.
    public int[] path1Costs = new int[4];
    public float[] path2ranges = new float[4]; // Path 2 is always range. Values are totals at tier 1-4.
    public int[] path2Costs = new int[4];
    public float[] path3firePeriods = new float[4]; // Path 3 is always fire speed. Values are totals at tier 1-4.
    public int[] path3Costs = new int[4];
    // Path 4 is special and includes the tower's active ability at tier 4.
    public SpecialUpgradeTier[] path4Upgrades = new SpecialUpgradeTier[4];

    // ------------------------------------------------------------------
    // Effective stats (base + upgrades + temporary ability buffs)
    // ------------------------------------------------------------------
    public int EffectiveDamage { get; private set; }
    public float EffectiveRange { get; private set; }
    public float EffectiveFirePeriod { get; private set; }
    public int EffectivePierce { get; private set; }
    public int EffectiveProjectileCount { get; private set; }
    public float EffectiveSpreadAngle { get; private set; }
    public float EffectiveExplosionRadius { get; private set; }
    public float EffectiveSlowFactor { get; private set; }
    public float EffectiveSlowDuration { get; private set; }
    public float EffectiveBurnDps { get; private set; }
    public float EffectiveBurnDuration { get; private set; }
    public int EffectiveChainCount { get; private set; }
    public float EffectiveChainRange { get; private set; }
    public float EffectiveChainDamageMultiplier { get; private set; }
    public bool EffectiveIgnoresLineOfSight { get; private set; }
    public ProjectileType EffectiveProjectileType { get; private set; }

    public BTD8_Slime CurrentTarget { get; private set; }
    public Vector3 DirectionalAimDirection => directionalAimDirection;
    public FiringPattern Pattern => firingPattern;
    public float PlacementRadius => Mathf.Max(1f, physicalRadius);
    public float AimHeight => targetAimHeight;
    public float DirectionalAimConeAngle => directionalAimConeAngle;
    public Vector3 LineOfSightOrigin => GetMuzzlePosition();
    public bool IsBursting => burstShotsRemaining > 0;
    public float AbilityCooldownRemaining { get; private set; }
    public float AbilityTimeRemaining => abilityBuffRemaining;
    public bool HasAbility => GetUpgradeTier(SpecialPath) >= MaxTier;
    public bool AbilityReady => HasAbility && AbilityCooldownRemaining <= 0f && abilityBuffRemaining <= 0f;
    public bool AbilityActive => abilityBuffRemaining > 0f;
    public string AbilityName
    {
        get
        {
            SpecialUpgradeTier special = GetSpecialUpgrade(MaxTier - 1);
            return special != null && !string.IsNullOrEmpty(special.abilityName) ? special.abilityName : "Overclock";
        }
    }

    public event Action<TowerBase> OnUpgraded;
    public event Action<TowerBase> OnAbilityActivated;
    public event Action<TowerBase, BTD8_Slime> OnFired;

    // Base snapshots so upgrades can always be recalculated from scratch.
    private bool baseCaptured;
    private float baseRange;
    private int baseDamage;
    private int basePierce;
    private float baseFirePeriod;
    private int baseProjectileCount;
    private float baseSpreadAngle;
    private bool baseRadialSpread;
    private float baseExplosionRadius;
    private float basePierceRadius;
    private float baseSlowFactor;
    private float baseSlowDuration;
    private float baseBurnDps;
    private float baseBurnDuration;
    private int baseChainCount;
    private float baseChainRange;
    private float baseChainDamageMultiplier;
    private bool baseIgnoresLineOfSight;
    private ProjectileType baseProjectileType;

    private float attackTimer;
    private float targetRefreshTimer;
    private float abilityBuffRemaining;
    private bool updateScheduled;

    private Vector3 directionalAimDirection = Vector3.forward;
    private int burstShotsRemaining;
    private float burstTimer;
    private List<Vector3> cachedSplineSamples;
    private SplineContainer cachedSplineContainer;

    private static Material sharedTracerMaterial;

    // ------------------------------------------------------------------
    // Unity lifecycle
    // ------------------------------------------------------------------
    private void Awake()
    {
        directionalAimDirection = GetFlatDirection(transform.forward, Vector3.forward);
        EnsureVisualReferences();
        NormalizeContainers();
        CaptureBaseStats();
        ApplyUpgrades();
    }

    private void Start()
    {
        EnsureVisualReferences();
        if (!baseCaptured)
        {
            NormalizeContainers();
            CaptureBaseStats();
            ApplyUpgrades();
        }

        // A pre-placed tower in the scene uses the prefab's empty upgrade
        // tables; pull the catalog definition so it can be inspected/upgraded.
        if (!string.IsNullOrEmpty(towerName) && HasEmptyUpgradeConfiguration())
        {
            TowerDefinition definition = BTD8_TowerCatalog.Get(towerName);
            if (definition != null)
            {
                ApplyDefinition(definition);
            }
        }
    }

    private bool HasEmptyUpgradeConfiguration()
    {
        bool anyConfigured = HasAnyNonZero(path1Costs)
            || HasAnyNonZero(path1damages)
            || HasAnyNonZero(path2Costs)
            || HasAnyNonZero(path2ranges)
            || HasAnyNonZero(path3Costs)
            || HasAnyNonZero(path3firePeriods);
        if (anyConfigured)
        {
            return false;
        }
        if (path4Upgrades != null)
        {
            for (int i = 0; i < path4Upgrades.Length; i++)
            {
                if (path4Upgrades[i] != null && path4Upgrades[i].cost > 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static bool HasAnyNonZero(int[] values)
    {
        if (values == null) return false;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] != 0) return true;
        }
        return false;
    }

    private static bool HasAnyNonZero(float[] values)
    {
        if (values == null) return false;
        for (int i = 0; i < values.Length; i++)
        {
            if (Mathf.Abs(values[i]) > 0.0001f) return true;
        }
        return false;
    }

    private void Update()
    {
        if (!baseCaptured)
        {
            NormalizeContainers();
            CaptureBaseStats();
            ApplyUpgrades();
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (AbilityCooldownRemaining > 0f)
        {
            AbilityCooldownRemaining = Mathf.Max(0f, AbilityCooldownRemaining - dt);
        }

        if (abilityBuffRemaining > 0f)
        {
            abilityBuffRemaining = Mathf.Max(0f, abilityBuffRemaining - dt);
            if (abilityBuffRemaining <= 0f)
            {
                ApplyUpgrades();
            }
        }

        attackTimer -= dt;
        targetRefreshTimer -= dt;

        if (burstShotsRemaining > 0)
        {
            UpdateBurst(dt);
            return;
        }

        if (CurrentTarget == null || !IsTargetValid(CurrentTarget) || targetRefreshTimer <= 0f)
        {
            CurrentTarget = SelectTarget();
            targetRefreshTimer = Mathf.Max(0.02f, targetRefreshInterval);
        }

        if (CurrentTarget != null)
        {
            RotateTowards(GetAimPoint(CurrentTarget), dt);
            if (attackTimer <= 0f)
            {
                StartAttack(CurrentTarget);
            }
        }
        else
        {
            if (targeting == Targeting.Directional)
            {
                Vector3 aimPoint = GetMuzzlePosition() + directionalAimDirection * 10f;
                RotateTowards(aimPoint, dt);
            }
            if (attackTimer < 0f)
            {
                attackTimer = 0f;
            }
        }
    }

    // ------------------------------------------------------------------
    // Setup / definition
    // ------------------------------------------------------------------
    public void ApplyDefinition(TowerDefinition def)
    {
        if (def == null)
        {
            return;
        }

        towerName = def.towerName;
        cost = def.cost;
        range = def.range;
        physicalRadius = def.physicalRadius;
        damage = def.damage;
        pierce = def.pierce;
        firePeriod = def.firePeriod;
        targeting = def.defaultTargeting;
        projectileType = def.projectileType;
        firingPattern = def.firingPattern;
        burstInterval = Mathf.Max(0f, def.burstInterval);
        directionalAimConeAngle = Mathf.Clamp(def.directionalAimConeAngle, 1f, 180f);

        projectileCount = Mathf.Max(1, def.projectileCount);
        projectileSpreadAngle = Mathf.Max(0f, def.projectileSpreadAngle);
        radialSpread = def.radialSpread;
        explosionRadius = Mathf.Max(0f, def.explosionRadius);
        pierceRadius = Mathf.Max(0.05f, def.pierceRadius);
        slowFactor = Mathf.Clamp01(def.slowFactor);
        slowDuration = Mathf.Max(0f, def.slowDuration);
        burnDps = Mathf.Max(0f, def.burnDps);
        burnDuration = Mathf.Max(0f, def.burnDuration);
        chainCount = Mathf.Max(0, def.chainCount);
        chainRange = Mathf.Max(0f, def.chainRange);
        chainDamageMultiplier = Mathf.Max(0f, def.chainDamageMultiplier);
        ignoresLineOfSight = def.ignoresLineOfSight;

        path1damages = CopyInts(def.path1Damages);
        path1Costs = CopyInts(def.path1Costs);
        path2ranges = CopyFloats(def.path2Ranges);
        path2Costs = CopyInts(def.path2Costs);
        path3firePeriods = CopyFloats(def.path3FirePeriods);
        path3Costs = CopyInts(def.path3Costs);
        path4Upgrades = CloneSpecials(def.path4Upgrades);

        upgrades = new int[4];
        attackTimer = 0f;
        targetRefreshTimer = 0f;
        abilityBuffRemaining = 0f;
        AbilityCooldownRemaining = 0f;
        burstShotsRemaining = 0;
        burstTimer = 0f;
        CurrentTarget = null;
        directionalAimDirection = GetFlatDirection(transform.forward, Vector3.forward);
        cachedSplineSamples = null;
        cachedSplineContainer = null;

        EnsureVisualReferences();
        NormalizeContainers();
        CaptureBaseStats();
        ApplyUpgrades();
    }

    // ------------------------------------------------------------------
    // Targeting mode / directional aim
    // ------------------------------------------------------------------
    public void SetTargeting(Targeting mode)
    {
        targeting = mode;
        targetRefreshTimer = 0f;
        CurrentTarget = null;
    }

    public void CycleTargeting()
    {
        Targeting next;
        switch (targeting)
        {
            case Targeting.First: next = Targeting.Last; break;
            case Targeting.Last: next = Targeting.Strong; break;
            case Targeting.Strong: next = Targeting.Directional; break;
            case Targeting.Directional:
            default: next = Targeting.First; break;
        }
        SetTargeting(next);
    }

    public void SetDirectionalAim(Vector3 worldDirection)
    {
        Vector3 flat = GetFlatDirection(worldDirection, Vector3.zero);
        if (flat.sqrMagnitude < 0.0001f)
        {
            return;
        }
        directionalAimDirection = flat.normalized;
        targetRefreshTimer = 0f;
    }

    private static Vector3 GetFlatDirection(Vector3 direction, Vector3 fallback)
    {
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f)
        {
            flat = Vector3.ProjectOnPlane(fallback, Vector3.up);
        }
        return flat;
    }

    /// <summary>True when a world point is inside this tower's effective range and line of sight.</summary>
    public bool CanReachPoint(Vector3 worldPoint)
    {
        Vector3 origin = transform.position;
        Vector3 delta = worldPoint - origin;
        if (delta.sqrMagnitude > EffectiveRange * EffectiveRange)
        {
            return false;
        }
        if (targeting == Targeting.Directional && !IsInsideAimCone(worldPoint))
        {
            return false;
        }
        if (EffectiveIgnoresLineOfSight)
        {
            return true;
        }
        return !IsLineBlocked(GetMuzzlePosition(), worldPoint + Vector3.up * targetAimHeight);
    }

    private static int[] CopyInts(int[] source)
    {
        int[] result = new int[MaxTier];
        if (source != null)
        {
            for (int i = 0; i < MaxTier && i < source.Length; i++)
            {
                result[i] = source[i];
            }
        }
        return result;
    }

    private static float[] CopyFloats(float[] source)
    {
        float[] result = new float[MaxTier];
        if (source != null)
        {
            for (int i = 0; i < MaxTier && i < source.Length; i++)
            {
                result[i] = source[i];
            }
        }
        return result;
    }

    private static SpecialUpgradeTier[] CloneSpecials(SpecialUpgradeTier[] source)
    {
        SpecialUpgradeTier[] result = new SpecialUpgradeTier[MaxTier];
        if (source == null)
        {
            return result;
        }
        for (int i = 0; i < MaxTier && i < source.Length; i++)
        {
            result[i] = source[i] != null ? source[i].Clone() : null;
        }
        return result;
    }

    private void EnsureVisualReferences()
    {
        if (container == null)
        {
            Transform found = transform.Find("Container");
            if (found == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child != null && child != transform && child.name == "Container")
                    {
                        found = child;
                        break;
                    }
                }
            }
            if (found != null)
            {
                container = found.gameObject;
            }
        }

        if (turretPivot == null)
        {
            if (container != null)
            {
                turretPivot = container.transform;
            }
            else
            {
                Transform found = transform.Find("Container");
                if (found != null)
                {
                    turretPivot = found;
                }
                else if (transform.childCount > 0)
                {
                    turretPivot = transform.GetChild(0);
                }
            }
        }
    }

    private void NormalizeContainers()
    {
        if (upgrades == null || upgrades.Length != MaxTier)
        {
            upgrades = CopyInts(upgrades);
        }
        if (path1damages == null || path1damages.Length != MaxTier) path1damages = CopyInts(path1damages);
        if (path1Costs == null || path1Costs.Length != MaxTier) path1Costs = CopyInts(path1Costs);
        if (path2ranges == null || path2ranges.Length != MaxTier) path2ranges = CopyFloats(path2ranges);
        if (path2Costs == null || path2Costs.Length != MaxTier) path2Costs = CopyInts(path2Costs);
        if (path3firePeriods == null || path3firePeriods.Length != MaxTier) path3firePeriods = CopyFloats(path3firePeriods);
        if (path3Costs == null || path3Costs.Length != MaxTier) path3Costs = CopyInts(path3Costs);
        if (path4Upgrades == null || path4Upgrades.Length != MaxTier) path4Upgrades = CloneSpecials(path4Upgrades);
    }

    private void CaptureBaseStats()
    {
        baseRange = range;
        baseDamage = damage;
        basePierce = pierce;
        baseFirePeriod = firePeriod;
        baseProjectileCount = Mathf.Max(1, projectileCount);
        baseSpreadAngle = Mathf.Max(0f, projectileSpreadAngle);
        baseRadialSpread = radialSpread;
        baseExplosionRadius = Mathf.Max(0f, explosionRadius);
        basePierceRadius = Mathf.Max(0.05f, pierceRadius);
        baseSlowFactor = Mathf.Clamp01(slowFactor);
        baseSlowDuration = Mathf.Max(0f, slowDuration);
        baseBurnDps = Mathf.Max(0f, burnDps);
        baseBurnDuration = Mathf.Max(0f, burnDuration);
        baseChainCount = Mathf.Max(0, chainCount);
        baseChainRange = Mathf.Max(0f, chainRange);
        baseChainDamageMultiplier = Mathf.Max(0f, chainDamageMultiplier);
        baseIgnoresLineOfSight = ignoresLineOfSight;
        baseProjectileType = projectileType;
        baseCaptured = true;
    }

    // ------------------------------------------------------------------
    // Upgrades
    // ------------------------------------------------------------------
    public int GetUpgradeTier(int pathIndex)
    {
        if (upgrades == null || pathIndex < 0 || pathIndex >= MaxTier)
        {
            return 0;
        }
        return Mathf.Clamp(upgrades[pathIndex], 0, MaxTier);
    }

    public SpecialUpgradeTier GetSpecialUpgrade(int tierIndex)
    {
        if (path4Upgrades == null || tierIndex < 0 || tierIndex >= path4Upgrades.Length)
        {
            return null;
        }
        return path4Upgrades[tierIndex];
    }

    /// <summary>Cost for the next tier of a path, or 0 if maxed/invalid.</summary>
    public int GetNextUpgradeCost(int pathIndex)
    {
        int nextTier = GetUpgradeTier(pathIndex) + 1;
        if (nextTier > MaxTier)
        {
            return 0;
        }
        int idx = nextTier - 1;
        switch (pathIndex)
        {
            case DamagePath:
                return path1Costs != null && idx < path1Costs.Length ? Mathf.Max(0, path1Costs[idx]) : 0;
            case RangePath:
                return path2Costs != null && idx < path2Costs.Length ? Mathf.Max(0, path2Costs[idx]) : 0;
            case FireRatePath:
                return path3Costs != null && idx < path3Costs.Length ? Mathf.Max(0, path3Costs[idx]) : 0;
            case SpecialPath:
                SpecialUpgradeTier special = GetSpecialUpgrade(idx);
                return special != null ? Mathf.Max(0, special.cost) : 0;
            default:
                return 0;
        }
    }

    /// <summary>
    /// Checks the 4x4 rules: at most two paths can be nonzero and only one path
    /// may reach tier 3 or 4.
    /// </summary>
    public bool CanUpgradePath(int pathIndex, out string reason)
    {
        reason = "";
        if (upgrades == null || pathIndex < 0 || pathIndex >= MaxTier)
        {
            reason = "Invalid upgrade path";
            return false;
        }

        int current = GetUpgradeTier(pathIndex);
        if (current >= MaxTier)
        {
            reason = "Already maxed";
            return false;
        }

        if (current == 0)
        {
            int nonzeroPaths = 0;
            for (int i = 0; i < MaxTier; i++)
            {
                if (GetUpgradeTier(i) > 0)
                {
                    nonzeroPaths++;
                }
            }
            if (nonzeroPaths >= 2)
            {
                reason = "Only two upgrade paths are allowed";
                return false;
            }
        }

        int nextTier = current + 1;
        if (nextTier >= 3)
        {
            for (int i = 0; i < MaxTier; i++)
            {
                if (i != pathIndex && GetUpgradeTier(i) >= 3)
                {
                    reason = "Another path is already tier 3 or higher";
                    return false;
                }
            }
        }

        return true;
    }

    public bool CanPurchaseUpgrade(int pathIndex, out string reason)
    {
        if (!CanUpgradePath(pathIndex, out reason))
        {
            return false;
        }

        int upgradeCost = GetNextUpgradeCost(pathIndex);
        if (upgradeCost <= 0)
        {
            reason = "Upgrade not configured";
            return false;
        }
        BTD8_Game_Manager manager = BTD8_Game_Manager.Instance;
        if (manager != null && !manager.CanAfford(upgradeCost))
        {
            reason = "Not enough money";
            return false;
        }

        reason = "";
        return true;
    }

    public bool TryUpgradePath(int pathIndex)
    {
        if (!CanPurchaseUpgrade(pathIndex, out _))
        {
            return false;
        }

        int upgradeCost = GetNextUpgradeCost(pathIndex);
        BTD8_Game_Manager manager = BTD8_Game_Manager.Instance;
        if (manager != null && !manager.SpendMoney(upgradeCost))
        {
            return false;
        }

        upgrades[pathIndex] = Mathf.Min(MaxTier, GetUpgradeTier(pathIndex) + 1);
        ApplyUpgrades();
        OnUpgraded?.Invoke(this);
        return true;
    }

    /// <summary>Recalculates effective stats from base stats, upgrades and active ability buffs.</summary>
    public void ApplyUpgrades()
    {
        if (!baseCaptured)
        {
            return;
        }

        int effDamage = baseDamage;
        int tier1 = GetUpgradeTier(DamagePath);
        if (tier1 > 0 && path1damages != null && tier1 <= path1damages.Length)
        {
            effDamage = path1damages[tier1 - 1];
        }

        float effRange = baseRange;
        int tier2 = GetUpgradeTier(RangePath);
        if (tier2 > 0 && path2ranges != null && tier2 <= path2ranges.Length)
        {
            effRange = path2ranges[tier2 - 1];
        }

        float effFirePeriod = baseFirePeriod;
        int tier3 = GetUpgradeTier(FireRatePath);
        if (tier3 > 0 && path3firePeriods != null && tier3 <= path3firePeriods.Length)
        {
            effFirePeriod = path3firePeriods[tier3 - 1];
        }

        int effPierce = basePierce;
        int effProjectileCount = baseProjectileCount;
        float effSpread = baseSpreadAngle;
        float effExplosionRadius = baseExplosionRadius;
        float effSlowFactor = baseSlowFactor;
        float effSlowDuration = baseSlowDuration;
        float effBurnDps = baseBurnDps;
        float effBurnDuration = baseBurnDuration;
        int effChainCount = baseChainCount;
        float effChainRange = baseChainRange;
        bool effIgnoresLos = baseIgnoresLineOfSight;
        ProjectileType effProjectileType = baseProjectileType;

        int tier4 = GetUpgradeTier(SpecialPath);
        for (int i = 0; i < tier4 && i < MaxTier; i++)
        {
            SpecialUpgradeTier special = GetSpecialUpgrade(i);
            if (special == null)
            {
                continue;
            }
            effDamage += special.damageBonus;
            effRange += special.rangeBonus;
            float fireMult = special.firePeriodMultiplier <= 0f ? 1f : special.firePeriodMultiplier;
            effFirePeriod *= fireMult;
            effProjectileCount += special.projectileCountBonus;
            effSpread += special.projectileSpreadAngleBonus;
            effPierce += special.pierceBonus;
            effExplosionRadius += special.explosionRadiusBonus;
            effSlowFactor += special.slowFactorBonus;
            effSlowDuration += special.slowDurationBonus;
            effBurnDps += special.burnDpsBonus;
            effBurnDuration += special.burnDurationBonus;
            effChainCount += special.chainCountBonus;
            effChainRange += special.chainRangeBonus;
            if (special.overrideIgnoresLineOfSight)
            {
                effIgnoresLos = special.ignoresLineOfSight;
            }
            if (special.overrideProjectileType)
            {
                effProjectileType = special.projectileType;
            }
        }

        if (abilityBuffRemaining > 0f)
        {
            effDamage = Mathf.RoundToInt(effDamage * Mathf.Max(0.01f, abilityDamageMultiplier));
            effFirePeriod *= Mathf.Max(0.05f, abilityFirePeriodMultiplier);
            effRange *= Mathf.Max(0.05f, abilityRangeMultiplier);
        }

        EffectiveDamage = Mathf.Max(0, effDamage);
        EffectiveRange = Mathf.Max(0.1f, effRange);
        EffectiveFirePeriod = Mathf.Max(0.02f, effFirePeriod);
        EffectivePierce = Mathf.Max(0, effPierce);
        EffectiveProjectileCount = Mathf.Max(1, effProjectileCount);
        EffectiveSpreadAngle = Mathf.Max(0f, effSpread);
        EffectiveExplosionRadius = Mathf.Max(0f, effExplosionRadius);
        EffectiveSlowFactor = Mathf.Clamp(effSlowFactor, 0f, 0.95f);
        EffectiveSlowDuration = Mathf.Max(0f, effSlowDuration);
        EffectiveBurnDps = Mathf.Max(0f, effBurnDps);
        EffectiveBurnDuration = Mathf.Max(0f, effBurnDuration);
        EffectiveChainCount = Mathf.Max(0, effChainCount);
        EffectiveChainRange = Mathf.Max(0f, effChainRange);
        EffectiveChainDamageMultiplier = Mathf.Max(0f, baseChainDamageMultiplier);
        EffectiveIgnoresLineOfSight = effIgnoresLos;
        EffectiveProjectileType = effProjectileType;
    }

    // ------------------------------------------------------------------
    // Abilities
    // ------------------------------------------------------------------
    public bool ActivateAbility()
    {
        if (!HasAbility || AbilityCooldownRemaining > 0f || abilityBuffRemaining > 0f)
        {
            return false;
        }

        abilityBuffRemaining = Mathf.Max(0.1f, abilityDuration);
        AbilityCooldownRemaining = Mathf.Max(abilityBuffRemaining, abilityCooldown);
        ApplyUpgrades();
        OnAbilityActivated?.Invoke(this);
        return true;
    }

    // ------------------------------------------------------------------
    // Damage rules
    // ------------------------------------------------------------------
    public bool AttemptDamage(BTD8_Slime slime, int damage)
    {
        return AttemptDamage(slime, damage, EffectiveProjectileType);
    }

    public bool AttemptDamage(BTD8_Slime slime, int damage, ProjectileType type)
    {
        if (slime == null)
        {
            return false;
        }
        return CanDamageType(slime.Type, type);
    }

    public static bool CanDamageType(SlimeType slimeType, ProjectileType type)
    {
        switch (type)
        {
            case ProjectileType.Bomb:
                return slimeType != SlimeType.Black && slimeType != SlimeType.Zebra;
            case ProjectileType.Ice:
                return slimeType != SlimeType.White && slimeType != SlimeType.Zebra;
            case ProjectileType.Bullet:
                return slimeType != SlimeType.Lead;
            case ProjectileType.Magic:
                return slimeType != SlimeType.Purple;
            case ProjectileType.Omni:
            case ProjectileType.Fire:
            default:
                return true;
        }
    }

    // ------------------------------------------------------------------
    // Targeting
    // ------------------------------------------------------------------
    private bool IsTargetValid(BTD8_Slime slime)
    {
        if (slime == null || !slime.IsAlive || !slime.gameObject.activeInHierarchy)
        {
            return false;
        }
        if (!CanDamageType(slime.Type, EffectiveProjectileType))
        {
            return false;
        }
        Vector3 delta = slime.transform.position - transform.position;
        if (delta.sqrMagnitude > EffectiveRange * EffectiveRange)
        {
            return false;
        }
        if (targeting == Targeting.Directional && !IsInsideAimCone(slime.transform.position))
        {
            return false;
        }
        return true;
    }

    private bool IsInsideAimCone(Vector3 worldPosition)
    {
        float cone = Mathf.Clamp(directionalAimConeAngle, 1f, 180f);
        if (cone >= 179.9f)
        {
            return true;
        }
        Vector3 toTarget = Vector3.ProjectOnPlane(worldPosition - transform.position, Vector3.up);
        if (toTarget.sqrMagnitude < 0.0001f)
        {
            return true;
        }
        float threshold = Mathf.Cos(cone * Mathf.Deg2Rad);
        return Vector3.Dot(toTarget.normalized, directionalAimDirection) >= threshold;
    }

    private BTD8_Slime SelectTarget()
    {
        List<BTD8_Slime> candidates = GatherCandidates();
        return candidates.Count > 0 ? candidates[0] : null;
    }

    private List<BTD8_Slime> GatherCandidates()
    {
        List<BTD8_Slime> candidates = new List<BTD8_Slime>();
        float rangeSqr = EffectiveRange * EffectiveRange;
        Vector3 origin = transform.position;
        Vector3 losOrigin = GetMuzzlePosition();

        foreach (BTD8_Slime slime in GetAllSlimes())
        {
            if (slime == null || !slime.IsAlive || !slime.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (!CanDamageType(slime.Type, EffectiveProjectileType))
            {
                continue;
            }
            Vector3 slimePos = slime.transform.position;
            if ((slimePos - origin).sqrMagnitude > rangeSqr)
            {
                continue;
            }
            if (targeting == Targeting.Directional && !IsInsideAimCone(slimePos))
            {
                continue;
            }
            if (!EffectiveIgnoresLineOfSight && IsLineBlocked(losOrigin, GetAimPoint(slime)))
            {
                continue;
            }
            candidates.Add(slime);
        }

        SortCandidates(candidates);
        return candidates;
    }

    private void SortCandidates(List<BTD8_Slime> candidates)
    {
        if (candidates.Count <= 1)
        {
            return;
        }

        Vector3 flatForward;
        if (targeting == Targeting.Directional)
        {
            flatForward = directionalAimDirection;
        }
        else
        {
            flatForward = Vector3.ProjectOnPlane(CurrentForward(), transform.up);
            if (flatForward.sqrMagnitude < 0.0001f)
            {
                flatForward = Vector3.ProjectOnPlane(transform.forward, transform.up);
            }
        }
        if (flatForward.sqrMagnitude < 0.0001f)
        {
            flatForward = Vector3.forward;
        }
        flatForward.Normalize();

        candidates.Sort((a, b) =>
        {
            float scoreA = GetTargetingScore(a, flatForward);
            float scoreB = GetTargetingScore(b, flatForward);
            int compare = scoreB.CompareTo(scoreA);
            if (compare != 0)
            {
                return compare;
            }
            return b.SplineProgress.CompareTo(a.SplineProgress);
        });
    }

    private float GetTargetingScore(BTD8_Slime slime, Vector3 flatForward)
    {
        switch (targeting)
        {
            case Targeting.Last:
                return -slime.SplineProgress;
            case Targeting.Strong:
                return slime.CurrentHealth * 1000f + slime.SplineProgress;
            case Targeting.Directional:
                Vector3 toSlime = Vector3.ProjectOnPlane(slime.transform.position - transform.position, Vector3.up);
                if (toSlime.sqrMagnitude < 0.0001f)
                {
                    return 1f;
                }
                return Vector3.Dot(toSlime.normalized, flatForward);
            case Targeting.First:
            default:
                return slime.SplineProgress;
        }
    }

    private Vector3 CurrentForward()
    {
        Transform pivot = turretPivot != null ? turretPivot : transform;
        return pivot.forward;
    }

    private static IEnumerable<BTD8_Slime> GetAllSlimes()
    {
        EndlessSpawner spawner = EndlessSpawner.Instance;
        if (spawner != null)
        {
            List<GameObject> enemies = spawner.enemies;
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    GameObject go = enemies[i];
                    if (go == null)
                    {
                        continue;
                    }
                    BTD8_Slime slime = go.GetComponent<BTD8_Slime>();
                    if (slime != null)
                    {
                        yield return slime;
                    }
                }
            }
            yield break;
        }

        BTD8_Slime[] found = FindObjectsByType<BTD8_Slime>(FindObjectsSortMode.None);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] != null)
            {
                yield return found[i];
            }
        }
    }

    private bool IsLineBlocked(Vector3 origin, Vector3 targetPoint)
    {
        Vector3 delta = targetPoint - origin;
        float distance = delta.magnitude;
        if (distance < 0.02f)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            delta / distance,
            distance,
            lineOfSightMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null)
            {
                continue;
            }
            if (hitCollider.transform.IsChildOf(transform))
            {
                continue; // Own tower colliders never block this tower.
            }
            if (hitCollider.GetComponentInParent<BTD8_Slime>() != null)
            {
                continue; // Slimes are targets, not cover.
            }
            if (hitCollider.GetComponentInParent<PlayerMovementBTD8>() != null)
            {
                continue; // The player does not block tower shots.
            }
            return true;
        }

        return false;
    }

    private Vector3 GetAimPoint(BTD8_Slime slime)
    {
        return slime.transform.position + Vector3.up * targetAimHeight;
    }

    private Vector3 GetMuzzlePosition()
    {
        if (muzzle != null)
        {
            return muzzle.position;
        }
        Transform pivot = turretPivot != null ? turretPivot : transform;
        return pivot.position + pivot.up * 2.2f + pivot.forward * 1.8f;
    }

    private void RotateTowards(Vector3 aimPoint, float dt)
    {
        Transform pivot = turretPivot;
        if (pivot == null || turnSpeed <= 0f)
        {
            return;
        }

        Vector3 toTarget = aimPoint - pivot.position;
        toTarget = Vector3.ProjectOnPlane(toTarget, transform.up);
        if (toTarget.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion desired = Quaternion.LookRotation(toTarget.normalized, transform.up);
        pivot.rotation = Quaternion.RotateTowards(pivot.rotation, desired, turnSpeed * dt);
    }

    // ------------------------------------------------------------------
    // Firing (projectiles are treated as infinite speed / hitscan for now)
    // ------------------------------------------------------------------
    private void StartAttack(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

        switch (firingPattern)
        {
            case FiringPattern.Pew:
            {
                int count = Mathf.Max(1, EffectiveProjectileCount);
                FirePewShot(primary);
                burstShotsRemaining = count - 1;
                burstTimer = Mathf.Max(0f, burstInterval);
                attackTimer = Mathf.Max(
                    0.02f,
                    EffectiveFirePeriod + Mathf.Max(0f, burstInterval) * (count - 1));
                OnFired?.Invoke(this, primary);
                break;
            }
            case FiringPattern.Shotgun:
                FireShotgun(primary);
                attackTimer = Mathf.Max(0.02f, EffectiveFirePeriod);
                OnFired?.Invoke(this, primary);
                break;
            case FiringPattern.Ring:
                FireRing(primary);
                attackTimer = Mathf.Max(0.02f, EffectiveFirePeriod);
                OnFired?.Invoke(this, primary);
                break;
            case FiringPattern.Single:
            default:
                FireSingle(primary);
                attackTimer = Mathf.Max(0.02f, EffectiveFirePeriod);
                OnFired?.Invoke(this, primary);
                break;
        }
    }

    private void UpdateBurst(float dt)
    {
        if (CurrentTarget == null || !IsTargetValid(CurrentTarget))
        {
            CurrentTarget = SelectTarget();
            targetRefreshTimer = Mathf.Max(0.02f, targetRefreshInterval);
        }
        if (CurrentTarget == null)
        {
            burstShotsRemaining = 0;
            attackTimer = 0f;
            return;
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
    }

    private void GetAimDirection(BTD8_Slime primary, out Vector3 origin, out Vector3 direction)
    {
        origin = GetMuzzlePosition();
        direction = GetAimPoint(primary) - origin;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = transform.forward;
        }
        direction.Normalize();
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

    private void FireSingle(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

        GetAimDirection(primary, out Vector3 origin, out Vector3 aimDir);
        int count = Mathf.Max(1, EffectiveProjectileCount);

        if (count <= 1)
        {
            FireProjectile(origin, aimDir, primary);
            return;
        }

        List<BTD8_Slime> candidates = GatherCandidates();
        float maxAngle = EffectiveSpreadAngle > 0f
            ? Mathf.Max(EffectiveSpreadAngle * 0.5f, 4f)
            : 15f;
        List<BTD8_Slime> extraTargets = new List<BTD8_Slime>();
        for (int i = 0; i < candidates.Count; i++)
        {
            BTD8_Slime candidate = candidates[i];
            if (candidate == null || candidate == primary)
            {
                continue;
            }
            Vector3 toCandidate = GetAimPoint(candidate) - origin;
            if (toCandidate.sqrMagnitude < 0.0001f)
            {
                continue;
            }
            if (Vector3.Angle(aimDir, toCandidate.normalized) <= maxAngle)
            {
                extraTargets.Add(candidate);
            }
        }

        int extraIndex = 0;
        for (int i = 0; i < count; i++)
        {
            BTD8_Slime target = primary;
            if (i > 0)
            {
                if (extraIndex < extraTargets.Count)
                {
                    target = extraTargets[extraIndex++];
                }
                else
                {
                    target = primary;
                }
            }
            if (target == null)
            {
                continue;
            }
            Vector3 targetDir = GetAimPoint(target) - origin;
            if (targetDir.sqrMagnitude < 0.0001f)
            {
                targetDir = aimDir;
            }
            targetDir.Normalize();
            FireProjectile(origin, targetDir, target);
        }
    }

    private void FireShotgun(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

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

    private void FireRing(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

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

    private void FireSplineRay(Vector3 origin, Vector3 direction, List<Vector3> splineSamples)
    {
        Vector3 flatDir = GetFlatDirection(direction, transform.forward);
        if (flatDir.sqrMagnitude < 0.0001f)
        {
            return;
        }
        flatDir.Normalize();

        Vector3 endPoint = origin + direction.normalized * Mathf.Min(EffectiveRange, 100f);
        if (splineSamples != null
            && splineSamples.Count >= 2
            && BTD8SplineUtility.RaycastSplineXZ(
                new Ray(origin, flatDir),
                splineSamples,
                EffectiveRange,
                out Vector3 hitPoint,
                out _))
        {
            endPoint = hitPoint + Vector3.up * targetAimHeight;

            List<BTD8_Slime> hitSlimes = GetSlimesNearPoint(hitPoint, splineHitRadius);
            HashSet<BTD8_Slime> hitThisProjectile = new HashSet<BTD8_Slime>();
            BTD8_Slime firstHit = null;
            for (int i = 0; i < hitSlimes.Count; i++)
            {
                BTD8_Slime slime = hitSlimes[i];
                if (HitSlime(slime, EffectiveDamage, hitThisProjectile) && firstHit == null)
                {
                    firstHit = slime;
                }
            }
            if (firstHit != null)
            {
                TryChain(firstHit, EffectiveDamage, hitThisProjectile);
            }
        }

        SpawnTracer(origin, endPoint);
    }

    private List<Vector3> GetSplineSamples()
    {
        SplineContainer spline = BTD8SplineUtility.FindUsableSpline();
        if (spline == null)
        {
            cachedSplineContainer = null;
            cachedSplineSamples = null;
            return null;
        }

        if (cachedSplineSamples == null || cachedSplineContainer == null || cachedSplineContainer != spline)
        {
            cachedSplineContainer = spline;
            cachedSplineSamples = new List<Vector3>(401);
            BTD8SplineUtility.SampleSpline(spline, 401, cachedSplineSamples);
        }
        return cachedSplineSamples;
    }

    private List<BTD8_Slime> GetSlimesNearPoint(Vector3 point, float radius)
    {
        List<BTD8_Slime> result = new List<BTD8_Slime>();
        float radiusSqr = radius * radius;
        foreach (BTD8_Slime slime in GetAllSlimes())
        {
            if (slime == null || !slime.IsAlive || !slime.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (!CanDamageType(slime.Type, EffectiveProjectileType))
            {
                continue;
            }
            Vector3 slimePos = slime.transform.position;
            float dx = slimePos.x - point.x;
            float dz = slimePos.z - point.z;
            if (dx * dx + dz * dz <= radiusSqr)
            {
                result.Add(slime);
            }
        }
        result.Sort((a, b) =>
        {
            Vector3 pa = a.transform.position;
            Vector3 pb = b.transform.position;
            float da = (pa.x - point.x) * (pa.x - point.x) + (pa.z - point.z) * (pa.z - point.z);
            float db = (pb.x - point.x) * (pb.x - point.x) + (pb.z - point.z) * (pb.z - point.z);
            return da.CompareTo(db);
        });
        return result;
    }

    private void FireProjectile(Vector3 origin, Vector3 direction, BTD8_Slime primary)
    {
        int dmg = EffectiveDamage;
        if (dmg <= 0 || primary == null)
        {
            return;
        }

        HashSet<BTD8_Slime> hitThisProjectile = new HashSet<BTD8_Slime>();

        if (EffectiveExplosionRadius > 0f)
        {
            Vector3 center = primary.transform.position;
            SpawnTracer(origin, GetAimPoint(primary));
            List<BTD8_Slime> splash = GetSlimesInRadius(center, EffectiveExplosionRadius);
            for (int i = 0; i < splash.Count; i++)
            {
                HitSlime(splash[i], dmg, hitThisProjectile);
            }
            if (!hitThisProjectile.Contains(primary))
            {
                HitSlime(primary, dmg, hitThisProjectile);
            }
            TryChain(primary, dmg, hitThisProjectile);
            return;
        }

        if (EffectivePierce > 0)
        {
            List<BTD8_Slime> pierceTargets = GetPierceTargets(origin, direction, primary);
            int maxHits = 1 + EffectivePierce;
            int hits = 0;
            Vector3 endPoint = GetAimPoint(primary);

            if (HitSlime(primary, dmg, hitThisProjectile))
            {
                hits++;
            }

            for (int i = 0; i < pierceTargets.Count && hits < maxHits; i++)
            {
                BTD8_Slime candidate = pierceTargets[i];
                if (candidate == null || candidate == primary)
                {
                    continue;
                }
                if (HitSlime(candidate, dmg, hitThisProjectile))
                {
                    hits++;
                    endPoint = GetAimPoint(candidate);
                }
            }

            SpawnTracer(origin, endPoint);
            TryChain(primary, dmg, hitThisProjectile);
            return;
        }

        HitSlime(primary, dmg, hitThisProjectile);
        SpawnTracer(origin, GetAimPoint(primary));
        TryChain(primary, dmg, hitThisProjectile);
    }

    private bool HitSlime(BTD8_Slime slime, int dmg, HashSet<BTD8_Slime> alreadyHit)
    {
        if (slime == null || !slime.IsAlive || alreadyHit.Contains(slime))
        {
            return false;
        }
        if (!AttemptDamage(slime, dmg))
        {
            return false;
        }

        alreadyHit.Add(slime);
        ApplyStatusEffects(slime);
        slime.TakeDamage(dmg);
        return true;
    }

    private void ApplyStatusEffects(BTD8_Slime slime)
    {
        if (slime == null || !slime.IsAlive)
        {
            return;
        }
        if (EffectiveSlowFactor > 0f && EffectiveSlowDuration > 0f)
        {
            slime.ApplySlow(1f - Mathf.Clamp(EffectiveSlowFactor, 0f, 0.95f), EffectiveSlowDuration);
        }
        if (EffectiveBurnDps > 0f && EffectiveBurnDuration > 0f)
        {
            slime.ApplyBurn(EffectiveBurnDps, EffectiveBurnDuration);
        }
    }

    private List<BTD8_Slime> GetSlimesInRadius(Vector3 center, float radius)
    {
        List<BTD8_Slime> result = new List<BTD8_Slime>();
        float radiusSqr = radius * radius;
        foreach (BTD8_Slime slime in GetAllSlimes())
        {
            if (slime == null || !slime.IsAlive || !slime.gameObject.activeInHierarchy)
            {
                continue;
            }
            if ((slime.transform.position - center).sqrMagnitude <= radiusSqr)
            {
                result.Add(slime);
            }
        }
        result.Sort((a, b) =>
            (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
        return result;
    }

    private List<BTD8_Slime> GetPierceTargets(Vector3 origin, Vector3 direction, BTD8_Slime primary)
    {
        List<BTD8_Slime> result = new List<BTD8_Slime>();
        float maxDistance = EffectiveRange + 2f;
        float maxPerp = Mathf.Max(0.25f, basePierceRadius);

        foreach (BTD8_Slime slime in GetAllSlimes())
        {
            if (slime == null || slime == primary || !slime.IsAlive || !slime.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (!CanDamageType(slime.Type, EffectiveProjectileType))
            {
                continue;
            }
            Vector3 toSlime = slime.transform.position - origin;
            float along = Vector3.Dot(toSlime, direction);
            if (along <= 0.05f || along > maxDistance)
            {
                continue;
            }
            float perpendicular = (toSlime - direction * along).magnitude;
            if (perpendicular <= maxPerp)
            {
                result.Add(slime);
            }
        }

        result.Sort((a, b) =>
            Vector3.Dot(a.transform.position - origin, direction)
                .CompareTo(Vector3.Dot(b.transform.position - origin, direction)));
        return result;
    }

    private void TryChain(BTD8_Slime from, int baseDamage, HashSet<BTD8_Slime> alreadyHit)
    {
        if (from == null || EffectiveChainCount <= 0)
        {
            return;
        }

        float range = Mathf.Max(0.1f, EffectiveChainRange);
        float rangeSqr = range * range;
        int chainDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * EffectiveChainDamageMultiplier));
        BTD8_Slime current = from;

        for (int chain = 0; chain < EffectiveChainCount; chain++)
        {
            BTD8_Slime next = null;
            float bestDistanceSqr = float.MaxValue;

            foreach (BTD8_Slime candidate in GetAllSlimes())
            {
                if (candidate == null || !candidate.IsAlive || alreadyHit.Contains(candidate))
                {
                    continue;
                }
                if (!CanDamageType(candidate.Type, EffectiveProjectileType))
                {
                    continue;
                }
                float distanceSqr = (candidate.transform.position - current.transform.position).sqrMagnitude;
                if (distanceSqr > rangeSqr || distanceSqr >= bestDistanceSqr)
                {
                    continue;
                }
                bestDistanceSqr = distanceSqr;
                next = candidate;
            }

            if (next == null)
            {
                break;
            }

            Vector3 fromPoint = GetAimPoint(current);
            if (HitSlime(next, chainDamage, alreadyHit))
            {
                SpawnTracer(fromPoint, GetAimPoint(next));
            }
            current = next;
        }
    }

    private void SpawnTracer(Vector3 from, Vector3 to)
    {
        if (!showTracers)
        {
            return;
        }

        GameObject tracerObject = new GameObject("BTD8_TowerTracer");
        LineRenderer line = tracerObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.startWidth = 0.14f;
        line.endWidth = 0.06f;
        line.numCapVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.textureMode = LineTextureMode.Stretch;

        Color color = GetProjectileColor(EffectiveProjectileType);
        line.startColor = color;
        line.endColor = color;

        if (sharedTracerMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader != null)
            {
                sharedTracerMaterial = new Material(shader);
            }
        }
        if (sharedTracerMaterial != null)
        {
            line.sharedMaterial = sharedTracerMaterial;
        }

        Destroy(tracerObject, Mathf.Max(0.01f, tracerDuration));
    }

    private static Color GetProjectileColor(ProjectileType type)
    {
        switch (type)
        {
            case ProjectileType.Ice:
                return new Color(0.45f, 0.85f, 1f, 1f);
            case ProjectileType.Fire:
                return new Color(1f, 0.5f, 0.12f, 1f);
            case ProjectileType.Bomb:
                return new Color(0.95f, 0.75f, 0.2f, 1f);
            case ProjectileType.Magic:
                return new Color(0.75f, 0.4f, 1f, 1f);
            case ProjectileType.Omni:
                return new Color(1f, 1f, 1f, 1f);
            case ProjectileType.Bullet:
            default:
                return new Color(1f, 0.9f, 0.45f, 1f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Range preview for the selected tower (uses current effective range when playing,
        // otherwise the serialized range).
        float previewRange = Application.isPlaying && EffectiveRange > 0f ? EffectiveRange : range;
        Gizmos.color = new Color(0.25f, 0.9f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, previewRange);
    }
}
