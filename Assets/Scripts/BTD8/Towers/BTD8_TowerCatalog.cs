using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Placeholder tower definitions for all BTD8 towers. Replace the values here (or
/// move them into ScriptableObjects later) when real balance values are ready.
/// </summary>
public static class BTD8_TowerCatalog
{
    private static Dictionary<string, TowerDefinition> definitions;

    public static IEnumerable<TowerDefinition> All
    {
        get
        {
            EnsureBuilt();
            return definitions.Values;
        }
    }

    public static TowerDefinition Get(string towerName)
    {
        if (string.IsNullOrEmpty(towerName))
        {
            return null;
        }
        EnsureBuilt();
        string key = NormalizeKey(towerName);
        definitions.TryGetValue(key, out TowerDefinition def);
        return def;
    }

    public static string NormalizeKey(string towerName)
    {
        return towerName.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
    }

    private static void EnsureBuilt()
    {
        if (definitions != null)
        {
            return;
        }

        definitions = new Dictionary<string, TowerDefinition>();

        Add(Make(
            "Basic", "Basic", "Reliable all-rounder.",
            50, 1, 0.8f, 50f, TowerBase.ProjectileType.Bullet,
            abilityName: "Overclock"));

        Add(Make(
            "Pew", "Pew", "Fires a sequential burst of aimed shots.",
            75, 2, 1.0f, 60f, TowerBase.ProjectileType.Bullet,
            projectileCount: 3,
            firingPattern: TowerBase.FiringPattern.Pew, burstInterval: 0.12f,
            abilityName: "Rapid Volley"));

        Add(Make(
            "Shotgun", "Shotgun", "Fires an aimed center pellet plus left/right pellets.",
            150, 1, 1.2f, 35f, TowerBase.ProjectileType.Bullet,
            projectileCount: 3, spread: 30f,
            firingPattern: TowerBase.FiringPattern.Shotgun,
            abilityName: "Buckshot Storm"));

        Add(Make(
            "Ice", "Ice", "Slows slimes. Cannot damage White or Zebra.",
            50, 1, 1.5f, 45f, TowerBase.ProjectileType.Ice,
            slowFactor: 0.4f, slowDuration: 2f,
            abilityName: "Deep Freeze"));

        Add(Make(
            "Fire", "Fire", "Sets slimes on fire for damage over time.",
            100, 1, 1.2f, 45f, TowerBase.ProjectileType.Fire,
            burnDps: 1f, burnDuration: 3f,
            abilityName: "Inferno"));

        Add(Make(
            "Sniper", "Sniper", "Unlimited straight-line range, pierces targets.",
            125, 4, 2.0f, 5000f, TowerBase.ProjectileType.Bullet,
            pierce: 2, pierceRadius: 1f,
            abilityName: "Focus Fire"));

        Add(Make(
            "Cannon", "Cannon", "Large explosive splash. Cannot damage Black or Zebra.",
            200, 3, 2.0f, 60f, TowerBase.ProjectileType.Bomb,
            explosionRadius: 25f,
            abilityName: "Cluster Barrage"));

        Add(Make(
            "Magician", "Magician", "Chains magic between slimes and ignores towers blocking shots.",
            250, 2, 1.0f, 55f, TowerBase.ProjectileType.Magic,
            chainCount: 2, chainRange: 20f, ignoresLineOfSight: true,
            abilityName: "Grand Finale"));

        Add(Make(
            "Machine Gun", "Machine Gun", "Very fast fire rate.",
            600, 1, 0.08f, 55f, TowerBase.ProjectileType.Bullet,
            projectileCount: 1, spread: 5f,
            abilityName: "Suppressing Fire"));

        Add(Make(
            "Ring", "Ring", "Fires an aimed ring of rays that sweep the track.",
            900, 2, 1.2f, 50f, TowerBase.ProjectileType.Fire,
            projectileCount: 8, pierce: 1,
            firingPattern: TowerBase.FiringPattern.Ring,
            abilityName: "Ring of Fire"));

        // Example of a Path 4 tier 4 upgrade overriding the projectile type:
        // Magician becomes Omni (can now damage Purple slimes).
        TowerDefinition magician = Get("Magician");
        if (magician != null && magician.path4Upgrades != null && magician.path4Upgrades.Length >= 4 && magician.path4Upgrades[3] != null)
        {
            magician.path4Upgrades[3].overrideProjectileType = true;
            magician.path4Upgrades[3].projectileType = TowerBase.ProjectileType.Omni;
        }

        // Pew's sequential shot count grows with its special path upgrades.
        TowerDefinition pew = Get("Pew");
        if (pew != null && pew.path4Upgrades != null)
        {
            if (pew.path4Upgrades.Length > 0 && pew.path4Upgrades[0] != null)
            {
                pew.path4Upgrades[0].projectileCountBonus = Mathf.Max(pew.path4Upgrades[0].projectileCountBonus, 1);
            }
            if (pew.path4Upgrades.Length > 2 && pew.path4Upgrades[2] != null)
            {
                pew.path4Upgrades[2].projectileCountBonus += 1;
            }
        }
    }

    private static void Add(TowerDefinition def)
    {
        definitions[NormalizeKey(def.towerName)] = def;
    }

    private static TowerDefinition Make(
        string towerName,
        string displayName,
        string description,
        int cost,
        int damage,
        float firePeriod,
        float range,
        TowerBase.ProjectileType projectileType,
        int pierce = 0,
        int projectileCount = 1,
        float spread = 0f,
        bool radialSpread = false,
        TowerBase.FiringPattern firingPattern = TowerBase.FiringPattern.Single,
        float burstInterval = 0.12f,
        float directionalAimConeAngle = 35f,
        float explosionRadius = 0f,
        float pierceRadius = 1.5f,
        float slowFactor = 0f,
        float slowDuration = 0f,
        float burnDps = 0f,
        float burnDuration = 0f,
        int chainCount = 0,
        float chainRange = 0f,
        float chainDamageMultiplier = 0.5f,
        bool ignoresLineOfSight = false,
        string abilityName = "Overclock")
    {
        TowerDefinition def = new TowerDefinition
        {
            towerName = towerName,
            displayName = displayName,
            description = description,
            cost = cost,
            damage = damage,
            firePeriod = firePeriod,
            range = range,
            physicalRadius = 5f,
            projectileType = projectileType,
            defaultTargeting = TowerBase.Targeting.First,
            firingPattern = firingPattern,
            burstInterval = Mathf.Max(0f, burstInterval),
            directionalAimConeAngle = Mathf.Clamp(directionalAimConeAngle, 1f, 180f),
            pierce = pierce,
            pierceRadius = pierceRadius,
            projectileCount = Mathf.Max(1, projectileCount),
            projectileSpreadAngle = Mathf.Max(0f, spread),
            radialSpread = radialSpread,
            explosionRadius = Mathf.Max(0f, explosionRadius),
            slowFactor = Mathf.Clamp01(slowFactor),
            slowDuration = Mathf.Max(0f, slowDuration),
            burnDps = Mathf.Max(0f, burnDps),
            burnDuration = Mathf.Max(0f, burnDuration),
            chainCount = Mathf.Max(0, chainCount),
            chainRange = Mathf.Max(0f, chainRange),
            chainDamageMultiplier = Mathf.Max(0f, chainDamageMultiplier),
            ignoresLineOfSight = ignoresLineOfSight
        };

        FillPlaceholderUpgrades(def, abilityName);
        return def;
    }

    // ------------------------------------------------------------------
    // Placeholder upgrade values (tiers 1-4)
    // ------------------------------------------------------------------
    private static void FillPlaceholderUpgrades(TowerDefinition def, string abilityName)
    {
        int c = Mathf.Max(10, def.cost);
        int d = Mathf.Max(1, def.damage);

        def.path1Damages = new int[4]
        {
            Mathf.Max(d + 1, Mathf.RoundToInt(d * 2f)),
            Mathf.Max(d + 2, Mathf.RoundToInt(d * 3f)),
            Mathf.Max(d + 3, Mathf.RoundToInt(d * 5f)),
            Mathf.Max(d + 5, Mathf.RoundToInt(d * 8f))
        };
        def.path1Costs = Costs(c, 1.0f, 2.0f, 4.5f, 12f);

        float r = def.range;
        if (r >= 1000f)
        {
            // Unlimited-range towers (Sniper) don't benefit from range upgrades yet.
            def.path2Ranges = new float[4] { r, r, r, r };
        }
        else
        {
            def.path2Ranges = new float[4] { r * 1.2f, r * 1.5f, r * 2f, r * 3f };
        }
        def.path2Costs = Costs(c, 0.6f, 1.2f, 2.5f, 6f);

        float f = Mathf.Max(0.02f, def.firePeriod);
        def.path3FirePeriods = new float[4]
        {
            Mathf.Max(0.02f, f * 0.8f),
            Mathf.Max(0.02f, f * 0.65f),
            Mathf.Max(0.02f, f * 0.5f),
            Mathf.Max(0.02f, f * 0.35f)
        };
        def.path3Costs = Costs(c, 0.6f, 0.9f, 1.5f, 3f);

        def.path4Upgrades = new SpecialUpgradeTier[4]
        {
            new SpecialUpgradeTier
            {
                cost = RoundCost(c * 1.5f),
                damageBonus = 1,
                firePeriodMultiplier = 1f
            },
            new SpecialUpgradeTier
            {
                cost = RoundCost(c * 3f),
                projectileCountBonus = 1,
                projectileSpreadAngleBonus = def.projectileSpreadAngle > 0f ? 10f : 0f,
                firePeriodMultiplier = 1f
            },
            new SpecialUpgradeTier
            {
                cost = RoundCost(c * 6f),
                damageBonus = 1,
                rangeBonus = def.range >= 1000f ? 0f : 8f,
                firePeriodMultiplier = 0.85f
            },
            new SpecialUpgradeTier
            {
                cost = RoundCost(c * 15f),
                damageBonus = 2,
                firePeriodMultiplier = 0.8f,
                grantsAbility = true,
                abilityName = abilityName,
                abilityDescription = abilityName + ": temporarily boosts damage, fire rate and range."
            }
        };

        if (def.chainCount > 0)
        {
            def.path4Upgrades[2].chainCountBonus = 1;
            def.path4Upgrades[2].chainRangeBonus = 5f;
        }
        if (def.explosionRadius > 0f)
        {
            def.path4Upgrades[1].explosionRadiusBonus = 2f;
            def.path4Upgrades[2].explosionRadiusBonus = 4f;
        }
        if (def.slowFactor > 0f)
        {
            def.path4Upgrades[0].slowFactorBonus = 0.05f;
            def.path4Upgrades[0].slowDurationBonus = 0.5f;
        }
        if (def.burnDps > 0f)
        {
            def.path4Upgrades[0].burnDpsBonus = 0.5f;
            def.path4Upgrades[0].burnDurationBonus = 0.5f;
        }
    }

    private static int[] Costs(int baseCost, float c1, float c2, float c3, float c4)
    {
        return new int[4]
        {
            RoundCost(baseCost * c1),
            RoundCost(baseCost * c2),
            RoundCost(baseCost * c3),
            RoundCost(baseCost * c4)
        };
    }

    private static int RoundCost(float value)
    {
        return Mathf.Max(5, Mathf.RoundToInt(value / 5f) * 5);
    }
}
