using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

/// <summary>
/// Shared tower machinery: targeting, upgrades, abilities, status effects and
/// hitscan projectile helpers. Each concrete tower lives in its own file/class
/// (BasicTower, SniperTower, PewTower, ...) and supplies its base stats, its
/// own four upgrade paths, and any tower-specific attack behavior.
/// </summary>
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
        Ice, // Can't damage white or zebra
        Fire,
        Bomb, // Can't damage black or zebra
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

    // Path slot indices. The actual meaning/name of each path is tower-specific.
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
    public int[] upgrades = new int[4]; // Tiers 0-4 for each of the four paths.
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
    [SerializeField] protected GameObject container; // Container of the visual
    [SerializeField] protected Transform turretPivot;
    [SerializeField] protected Transform muzzle;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float targetAimHeight = 1.5f;
    [SerializeField] private float targetRefreshInterval = 0.1f;
    [SerializeField] private LayerMask lineOfSightMask = ~0;
    [SerializeField] private bool showTracers = true;
    [SerializeField] private float tracerDuration = 0.06f;
    [Tooltip("Horizontal distance from a spline/ray intersection at which a slime is considered hit.")]
    [SerializeField, Min(0.1f)] private float splineHitRadius = 4f;

    [Header("Abilities (Tier 4)")]
    [SerializeField] private float abilityDuration = 8f;
    [SerializeField] private float abilityCooldown = 25f;
    [SerializeField] private float abilityDamageMultiplier = 2f;
    [SerializeField] private float abilityFirePeriodMultiplier = 0.5f;
    [SerializeField] private float abilityRangeMultiplier = 1.25f;

    [Header("Upgrade Paths")]
    [Tooltip("Four tower-specific upgrade paths, each with four tiers. Filled from the tower's definition when placed.")]
    public UpgradePath[] upgradePaths = new UpgradePath[4];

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

    public BTD8_Slime CurrentTarget { get; protected set; }
    public Vector3 DirectionalAimDirection => directionalAimDirection;
    public FiringPattern Pattern => firingPattern;
    public float PlacementRadius => Mathf.Max(1f, physicalRadius);
    public float AimHeight => targetAimHeight;
    public float DirectionalAimConeAngle => directionalAimConeAngle;
    public Vector3 LineOfSightOrigin => GetMuzzlePosition();
    public virtual bool IsBursting => false;
    public float AbilityCooldownRemaining { get; private set; }
    public float AbilityTimeRemaining => abilityBuffRemaining;
    public bool HasAbility => FindUnlockedAbility(out _, out _);
    public bool AbilityReady => HasAbility && AbilityCooldownRemaining <= 0f && abilityBuffRemaining <= 0f;
    public bool AbilityActive => abilityBuffRemaining > 0f;
    public string AbilityName
    {
        get
        {
            if (FindUnlockedAbility(out _, out UpgradeTier tier)
                && tier != null
                && !string.IsNullOrEmpty(tier.abilityName))
            {
                return tier.abilityName;
            }
            return "Overclock";
        }
    }

    public string AbilityDescription
    {
        get
        {
            if (FindUnlockedAbility(out _, out UpgradeTier tier)
                && tier != null
                && !string.IsNullOrEmpty(tier.abilityDescription))
            {
                return tier.abilityDescription;
            }
            return "";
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

    protected float attackTimer;
    private float targetRefreshTimer;
    private float abilityBuffRemaining;

    private Vector3 directionalAimDirection = Vector3.forward;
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
        // tables; pull the matching catalog definition so it can be
        // inspected/upgraded.
        if (HasEmptyUpgradeConfiguration())
        {
            // Prefer the component class (e.g. MagicianTower -> Magician) so a
            // pre-placed tower is configured from its own class even if the
            // prefab still carries a generic placeholder towerName.
            TowerDefinition definition = BTD8_TowerCatalog.GetForComponent(GetType());
            if (definition == null)
            {
                definition = BTD8_TowerCatalog.Get(towerName);
            }
            if (definition != null)
            {
                ApplyDefinition(definition);
            }
        }
    }

    private bool HasEmptyUpgradeConfiguration()
    {
        if (upgradePaths == null || upgradePaths.Length == 0)
        {
            return true;
        }
        for (int p = 0; p < upgradePaths.Length; p++)
        {
            UpgradePath path = upgradePaths[p];
            if (path == null || path.tiers == null)
            {
                continue;
            }
            for (int t = 0; t < path.tiers.Length; t++)
            {
                if (path.tiers[t] != null && path.tiers[t].cost > 0)
                {
                    return false;
                }
            }
        }
        return true;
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

        if (TickAttackOverride(dt))
        {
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

    /// <summary>
    /// Towers with multi-frame attacks (currently PewTower) can take over the
    /// attack loop while active. Return true to skip the normal single attack.
    /// </summary>
    protected virtual bool TickAttackOverride(float dt)
    {
        return false;
    }

    /// <summary>Default attack: one aimed shot (subclasses override for bursts/rings/etc.).</summary>
    protected virtual void StartAttack(BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }
        FireSingle(primary);
        ResetAttackTimer(EffectiveFirePeriod);
        RaiseFired(primary);
    }

    protected void ResetAttackTimer(float seconds)
    {
        attackTimer = Mathf.Max(0.02f, seconds);
    }

    protected void RaiseFired(BTD8_Slime primary)
    {
        OnFired?.Invoke(this, primary);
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

        upgradePaths = ClonePaths(def.upgradePaths);
        upgrades = new int[MaxTier];
        attackTimer = 0f;
        targetRefreshTimer = 0f;
        abilityBuffRemaining = 0f;
        AbilityCooldownRemaining = 0f;
        CurrentTarget = null;
        directionalAimDirection = GetFlatDirection(transform.forward, Vector3.forward);
        cachedSplineSamples = null;
        cachedSplineContainer = null;

        EnsureVisualReferences();
        NormalizeContainers();
        CaptureBaseStats();
        ApplyUpgrades();
    }

    private static UpgradePath[] ClonePaths(UpgradePath[] source)
    {
        UpgradePath[] result = new UpgradePath[MaxTier];
        if (source == null)
        {
            return result;
        }
        for (int i = 0; i < MaxTier; i++)
        {
            UpgradePath path = i < source.Length && source[i] != null
                ? source[i].Clone()
                : NewEmptyPath(i);
            result[i] = NormalizePath(path, i);
        }
        return result;
    }

    private static UpgradePath NewEmptyPath(int index)
    {
        UpgradePath path = TowerUpgradeFactory.NewPath("Path " + (index + 1));
        foreach (UpgradeTier tier in path.tiers)
        {
            tier.cost = 0;
        }
        return path;
    }

    private static UpgradePath NormalizePath(UpgradePath path, int index)
    {
        if (path == null)
        {
            return NewEmptyPath(index);
        }
        if (string.IsNullOrEmpty(path.pathName))
        {
            path.pathName = "Path " + (index + 1);
        }
        if (path.tiers == null)
        {
            path.tiers = new UpgradeTier[MaxTier];
        }
        if (path.tiers.Length != MaxTier)
        {
            UpgradeTier[] resized = new UpgradeTier[MaxTier];
            for (int i = 0; i < MaxTier; i++)
            {
                resized[i] = i < path.tiers.Length && path.tiers[i] != null
                    ? path.tiers[i]
                    : new UpgradeTier { cost = 0 };
            }
            path.tiers = resized;
        }
        for (int i = 0; i < MaxTier; i++)
        {
            if (path.tiers[i] == null)
            {
                path.tiers[i] = new UpgradeTier { cost = 0 };
            }
        }
        return path;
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

    protected static Vector3 GetFlatDirection(Vector3 direction, Vector3 fallback)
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
            int[] resized = new int[MaxTier];
            if (upgrades != null)
            {
                for (int i = 0; i < MaxTier && i < upgrades.Length; i++)
                {
                    resized[i] = upgrades[i];
                }
            }
            upgrades = resized;
        }
        upgradePaths = ClonePaths(upgradePaths);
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

    public UpgradePath GetUpgradePath(int pathIndex)
    {
        if (upgradePaths == null || pathIndex < 0 || pathIndex >= upgradePaths.Length)
        {
            return null;
        }
        return upgradePaths[pathIndex];
    }

    public UpgradeTier GetUpgradeTierInfo(int pathIndex, int tierIndex)
    {
        UpgradePath path = GetUpgradePath(pathIndex);
        return path != null ? path.GetTier(tierIndex) : null;
    }

    public string GetUpgradePathName(int pathIndex)
    {
        UpgradePath path = GetUpgradePath(pathIndex);
        return path != null && !string.IsNullOrEmpty(path.pathName) ? path.pathName : "Upgrade";
    }

    public string GetUpgradePathDescription(int pathIndex)
    {
        UpgradePath path = GetUpgradePath(pathIndex);
        return path != null ? path.description : "";
    }

    /// <summary>Cost for the next tier of a path, or 0 if maxed/unconfigured.</summary>
    public int GetNextUpgradeCost(int pathIndex)
    {
        int current = GetUpgradeTier(pathIndex);
        int nextTier = current + 1;
        if (nextTier > MaxTier)
        {
            return 0;
        }
        UpgradeTier tier = GetUpgradeTierInfo(pathIndex, nextTier - 1);
        return tier != null ? Mathf.Max(0, tier.cost) : 0;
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

    private bool FindUnlockedAbility(out int pathIndex, out UpgradeTier tier)
    {
        for (int p = 0; p < MaxTier; p++)
        {
            int unlocked = GetUpgradeTier(p);
            for (int t = 0; t < unlocked; t++)
            {
                UpgradeTier candidate = GetUpgradeTierInfo(p, t);
                if (candidate != null && candidate.grantsAbility)
                {
                    pathIndex = p;
                    tier = candidate;
                    return true;
                }
            }
        }
        pathIndex = -1;
        tier = null;
        return false;
    }

    /// <summary>Recalculates effective stats from base stats, upgrades and active ability buffs.</summary>
    public void ApplyUpgrades()
    {
        if (!baseCaptured)
        {
            return;
        }

        int effDamage = baseDamage;
        float effRange = baseRange;
        float effFirePeriod = baseFirePeriod;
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

        for (int p = 0; p < MaxTier; p++)
        {
            int tierCount = GetUpgradeTier(p);
            for (int t = 0; t < tierCount; t++)
            {
                UpgradeTier tier = GetUpgradeTierInfo(p, t);
                if (tier == null)
                {
                    continue;
                }
                effDamage += tier.damageBonus;
                effRange += tier.rangeBonus;
                float fireMult = tier.firePeriodMultiplier <= 0f ? 1f : tier.firePeriodMultiplier;
                effFirePeriod *= fireMult;
                effProjectileCount += tier.projectileCountBonus;
                effSpread += tier.projectileSpreadAngleBonus;
                effPierce += tier.pierceBonus;
                effExplosionRadius += tier.explosionRadiusBonus;
                effSlowFactor += tier.slowFactorBonus;
                effSlowDuration += tier.slowDurationBonus;
                effBurnDps += tier.burnDpsBonus;
                effBurnDuration += tier.burnDurationBonus;
                effChainCount += tier.chainCountBonus;
                effChainRange += tier.chainRangeBonus;
                if (tier.overrideIgnoresLineOfSight)
                {
                    effIgnoresLos = tier.ignoresLineOfSight;
                }
                if (tier.overrideProjectileType)
                {
                    effProjectileType = tier.projectileType;
                }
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
    protected bool IsTargetValid(BTD8_Slime slime)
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

    protected BTD8_Slime SelectTarget()
    {
        List<BTD8_Slime> candidates = GatherCandidates();
        return candidates.Count > 0 ? candidates[0] : null;
    }

    protected List<BTD8_Slime> GatherCandidates()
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
                // Modify to use RBE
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

    protected static IEnumerable<BTD8_Slime> GetAllSlimes()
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

    protected Vector3 GetAimPoint(BTD8_Slime slime)
    {
        return slime.transform.position + Vector3.up * targetAimHeight;
    }

    protected Vector3 GetMuzzlePosition()
    {
        if (muzzle != null)
        {
            return muzzle.position;
        }
        Transform pivot = turretPivot != null ? turretPivot : transform;
        return pivot.position + pivot.up * 2.2f + pivot.forward * 1.8f;
    }

    protected void RotateTowards(Vector3 aimPoint, float dt)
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
    // Firing helpers (projectiles are treated as infinite speed / hitscan)
    // ------------------------------------------------------------------
    protected void GetAimDirection(BTD8_Slime primary, out Vector3 origin, out Vector3 direction)
    {
        origin = GetMuzzlePosition();
        direction = GetAimPoint(primary) - origin;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = transform.forward;
        }
        direction.Normalize();
    }

    /// <summary>Single-target attack. With multiple shots it spreads extra shots over nearby targets.</summary>
    protected void FireSingle(BTD8_Slime primary)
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

    protected void FireSplineRay(Vector3 origin, Vector3 direction, List<Vector3> splineSamples)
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

    protected List<Vector3> GetSplineSamples()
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

    protected List<BTD8_Slime> GetSlimesNearPoint(Vector3 point, float radius)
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

    protected void FireProjectile(Vector3 origin, Vector3 direction, BTD8_Slime primary)
    {
        if (primary == null)
        {
            return;
        }

        int dmg = EffectiveDamage;
        HashSet<BTD8_Slime> hitThisProjectile = new HashSet<BTD8_Slime>();
        Vector3 endPoint = GetAimPoint(primary);

        if (EffectiveExplosionRadius > 0f)
        {
            Vector3 center = primary.transform.position;
            List<BTD8_Slime> splash = GetSlimesInRadius(center, EffectiveExplosionRadius);
            for (int i = 0; i < splash.Count; i++)
            {
                HitSlime(splash[i], dmg, hitThisProjectile);
            }
            if (!hitThisProjectile.Contains(primary))
            {
                HitSlime(primary, dmg, hitThisProjectile);
            }
        }
        else if (EffectivePierce <= 0)
        {
            HitSlime(primary, dmg, hitThisProjectile);
        }

        if (EffectivePierce > 0)
        {
            // Pierce combines with splash so a Shrapnel-upgraded Sniper still
            // hits targets along the shot line (Cannon has no pierce, so its
            // splash-only behaviour is unchanged).
            List<BTD8_Slime> pierceTargets = GetPierceTargets(origin, direction, primary);
            int maxHits = 1 + EffectivePierce;
            int hits = hitThisProjectile.Contains(primary) ? 1 : 0;
            if (hits == 0 && HitSlime(primary, dmg, hitThisProjectile))
            {
                hits = 1;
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
        }

        SpawnTracer(origin, endPoint);
        TryChain(primary, dmg, hitThisProjectile);
    }

    protected bool HitSlime(BTD8_Slime slime, int dmg, HashSet<BTD8_Slime> alreadyHit)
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
        // Status effects (such as Ice's slow) still apply on a 0-damage hit.
        ApplyStatusEffects(slime);
        if (dmg > 0)
        {
            slime.TakeDamage(dmg);
        }
        return true;
    }

    protected void ApplyStatusEffects(BTD8_Slime slime)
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

    protected void TryChain(BTD8_Slime from, int baseDamage, HashSet<BTD8_Slime> alreadyHit)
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

    protected void SpawnTracer(Vector3 from, Vector3 to)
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
