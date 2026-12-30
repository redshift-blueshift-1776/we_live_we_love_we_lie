using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds tower definitions from the per-tower classes (one file/class per
/// tower: BasicTower, PewTower, ShotgunTower, ...). Each tower class owns its
/// base stats and its own four upgrade paths; this catalog only maps card names
/// to those classes and their runtime components.
/// </summary>
public static class BTD8_TowerCatalog
{
    private static Dictionary<string, TowerDefinition> definitions;

    private static readonly Dictionary<string, Func<TowerDefinition>> factories =
        new Dictionary<string, Func<TowerDefinition>>
        {
            { "basic", BasicTower.CreateDefinition },
            { "pew", PewTower.CreateDefinition },
            { "shotgun", ShotgunTower.CreateDefinition },
            { "ice", IceTower.CreateDefinition },
            { "fire", FireTower.CreateDefinition },
            { "sniper", SniperTower.CreateDefinition },
            { "cannon", CannonTower.CreateDefinition },
            { "magician", MagicianTower.CreateDefinition },
            { "machinegun", MachineGunTower.CreateDefinition },
            { "ring", RingTower.CreateDefinition }
        };

    private static readonly Dictionary<string, Type> towerComponentTypes =
        new Dictionary<string, Type>
        {
            { "basic", typeof(BasicTower) },
            { "pew", typeof(PewTower) },
            { "shotgun", typeof(ShotgunTower) },
            { "ice", typeof(IceTower) },
            { "fire", typeof(FireTower) },
            { "sniper", typeof(SniperTower) },
            { "cannon", typeof(CannonTower) },
            { "magician", typeof(MagicianTower) },
            { "wizard", typeof(MagicianTower) },
            { "machinegun", typeof(MachineGunTower) },
            { "ring", typeof(RingTower) }
        };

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

    /// <summary>Returns the runtime component type that implements a tower card.</summary>
    public static Type GetComponentType(string towerName)
    {
        if (string.IsNullOrEmpty(towerName))
        {
            return typeof(BasicTower);
        }
        string key = NormalizeKey(towerName);
        return towerComponentTypes.TryGetValue(key, out Type type) ? type : null;
    }

    /// <summary>Finds the catalog definition matching a placed tower component/class.</summary>
    public static TowerDefinition GetForComponent(Type componentType)
    {
        if (componentType == null)
        {
            return null;
        }
        if (componentType == typeof(TowerBase))
        {
            return Get("Basic");
        }
        foreach (KeyValuePair<string, Type> entry in towerComponentTypes)
        {
            if (entry.Value == componentType)
            {
                return Get(entry.Key);
            }
        }
        return null;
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
        foreach (KeyValuePair<string, Func<TowerDefinition>> entry in factories)
        {
            TowerDefinition def = entry.Value != null ? entry.Value() : null;
            if (def != null)
            {
                EnsureFourPaths(def);
                definitions[entry.Key] = def;
            }
        }
        // "wizard" is an alias for Magician; point it at the same definition.
        if (definitions.TryGetValue("magician", out TowerDefinition magician))
        {
            definitions["wizard"] = magician;
        }
    }

    private static void EnsureFourPaths(TowerDefinition def)
    {
        if (def.upgradePaths == null)
        {
            def.upgradePaths = new UpgradePath[4];
        }
        else if (def.upgradePaths.Length != 4)
        {
            UpgradePath[] resized = new UpgradePath[4];
            for (int i = 0; i < 4; i++)
            {
                if (i < def.upgradePaths.Length && def.upgradePaths[i] != null)
                {
                    resized[i] = def.upgradePaths[i];
                }
            }
            def.upgradePaths = resized;
        }
        for (int i = 0; i < 4; i++)
        {
            if (def.upgradePaths[i] == null)
            {
                def.upgradePaths[i] = TowerUpgradeFactory.NewPath("Path " + (i + 1));
            }
            UpgradePath path = def.upgradePaths[i];
            if (path.tiers == null || path.tiers.Length != 4)
            {
                UpgradeTier[] tiers = new UpgradeTier[4];
                for (int t = 0; t < 4; t++)
                {
                    tiers[t] = path.tiers != null && t < path.tiers.Length && path.tiers[t] != null
                        ? path.tiers[t]
                        : new UpgradeTier { cost = 0 };
                }
                path.tiers = tiers;
            }
            for (int t = 0; t < 4; t++)
            {
                if (path.tiers[t] == null)
                {
                    path.tiers[t] = new UpgradeTier { cost = 0 };
                }
            }
        }
    }
}
