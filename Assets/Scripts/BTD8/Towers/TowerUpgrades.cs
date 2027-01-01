using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Helpers for building placeholder upgrade paths. Each tower class calls these
/// from its CreateDefinition() (or builds its own UpgradePath objects directly)
/// so tower-specific upgrade tables stay easy to find and edit.
/// </summary>
public static class TowerUpgradeFactory
{
    public static int RoundCost(float value)
    {
        return Mathf.Max(5, Mathf.RoundToInt(value / 5f) * 5);
    }

    public static int[] Costs(int baseCost, float c1, float c2, float c3, float c4)
    {
        return new int[]
        {
            RoundCost(baseCost * c1),
            RoundCost(baseCost * c2),
            RoundCost(baseCost * c3),
            RoundCost(baseCost * c4)
        };
    }

    /// <summary>
    /// Damage path using the original placeholder totals (2x, 3x, 5x, 8x base
    /// damage). Internally stored as cumulative bonuses so it combines with
    /// bonuses from other paths.
    /// </summary>
    public static UpgradePath DamagePath(string pathName, int baseDamage, int baseCost)
    {
        int d = Mathf.Max(1, baseDamage);
        return DamagePathWithTotals(
            pathName,
            baseDamage,
            baseCost,
            new int[]
            {
                Mathf.Max(d + 1, Mathf.RoundToInt(d * 2f)),
                Mathf.Max(d + 2, Mathf.RoundToInt(d * 3f)),
                Mathf.Max(d + 3, Mathf.RoundToInt(d * 5f)),
                Mathf.Max(d + 5, Mathf.RoundToInt(d * 8f))
            });
    }

    /// <summary>
    /// Damage path with explicit total-damage values at tiers 1-4. Used by
    /// towers whose base damage is zero (Ice).
    /// </summary>
    public static UpgradePath DamagePathWithTotals(string pathName, int baseDamage, int baseCost, int[] totals)
    {
        UpgradePath path = NewPath(pathName, "Increases damage dealt by each hit.");
        int[] costs = Costs(baseCost, 1.0f, 1.5f, 3.0f, 8f);
        int previous = baseDamage;
        for (int i = 0; i < 4; i++)
        {
            int total = totals != null && i < totals.Length ? totals[i] : previous + 1;
            total = Mathf.Max(baseDamage, total);
            UpgradeTier tier = new UpgradeTier
            {
                cost = costs[i],
                damageBonus = Mathf.Max(0, total - previous)
            };
            path.tiers[i] = tier;
            previous = total;
        }
        return path;
    }

    /// <summary>Range path using the original placeholder totals (1.2x, 1.5x, 2x, 3x).</summary>
    public static UpgradePath RangePath(string pathName, float baseRange, int baseCost)
    {
        UpgradePath path = NewPath(pathName, "Increases attack range.");
        int[] costs = Costs(baseCost, 0.6f, 1.2f, 2.5f, 6f);
        float r = Mathf.Max(0.1f, baseRange);
        float[] totals = { r * 1.5f, r * 2f, r * 3f, r * 10f };
        float previous = r;
        for (int i = 0; i < 4; i++)
        {
            UpgradeTier tier = new UpgradeTier
            {
                cost = costs[i],
                rangeBonus = Mathf.Max(0f, totals[i] - previous)
            };
            path.tiers[i] = tier;
            previous = totals[i];
        }
        return path;
    }

    /// <summary>Fire-rate path using the original placeholder periods (0.8x, 0.65x, 0.5x, 0.35x).</summary>
    public static UpgradePath FireRatePath(string pathName, float baseFirePeriod, int baseCost)
    {
        UpgradePath path = NewPath(pathName, "Reduces the delay between attacks.");
        int[] costs = Costs(baseCost, 0.6f, 0.9f, 1.5f, 3f);
        float f = Mathf.Max(0.02f, baseFirePeriod);
        float[] totals =
        {
            Mathf.Max(0.02f, f * 0.8f),
            Mathf.Max(0.02f, f * 0.65f),
            Mathf.Max(0.02f, f * 0.5f),
            Mathf.Max(0.02f, f * 0.35f)
        };
        float previous = f;
        for (int i = 0; i < 4; i++)
        {
            UpgradeTier tier = new UpgradeTier
            {
                cost = costs[i],
                firePeriodMultiplier = totals[i] / previous
            };
            path.tiers[i] = tier;
            previous = totals[i];
        }
        return path;
    }

    /// <summary>Pierce path: each tier adds a flat amount of pierce.</summary>
    public static UpgradePath PiercePath(string pathName, int baseCost, int piercePerTier = 1)
    {
        UpgradePath path = NewPath(pathName, "Projectiles pass through more enemies.");
        int[] costs = Costs(baseCost, 0.6f, 1.2f, 2.5f, 6f);
        for (int i = 0; i < 4; i++)
        {
            path.tiers[i] = new UpgradeTier
            {
                cost = costs[i],
                pierceBonus = Mathf.Max(1, piercePerTier)
            };
        }
        return path;
    }

    /// <summary>
    /// Special path using the original placeholder tier values. Tower-specific
    /// bonuses (chain, splash, slow, burn) are added based on the definition's
    /// base stats, matching the old catalog defaults.
    /// </summary>
    public static UpgradePath SpecialPath(TowerDefinition def, string abilityName, bool includeDamageBonus = true)
    {
        string display = string.IsNullOrEmpty(abilityName) ? "Special" : abilityName;
        UpgradePath path = NewPath(display, "Special upgrades; tier IV unlocks the tower's active ability.");
        int c = Mathf.Max(10, def.cost);

        UpgradeTier t0 = new UpgradeTier
        {
            cost = RoundCost(c * 1.1f),
            damageBonus = includeDamageBonus ? 1 : 0,
            firePeriodMultiplier = 1f,
            pierceBonus = 1
        };
        UpgradeTier t1 = new UpgradeTier
        {
            cost = RoundCost(c * 1.8f),
            projectileCountBonus = 1,
            projectileSpreadAngleBonus = def.projectileSpreadAngle > 0f ? 10f : 0f,
            firePeriodMultiplier = 1f,
            pierceBonus = 1
        };
        UpgradeTier t2 = new UpgradeTier
        {
            cost = RoundCost(c * 3f),
            damageBonus = includeDamageBonus ? 1 : 0,
            rangeBonus = def.range >= 1000f ? 0f : 8f,
            firePeriodMultiplier = 0.85f
        };
        UpgradeTier t3 = new UpgradeTier
        {
            cost = RoundCost(c * 8f),
            damageBonus = includeDamageBonus ? 2 : 0,
            firePeriodMultiplier = 0.8f,
            grantsAbility = true,
            abilityName = abilityName,
            abilityDescription = abilityName + ": temporarily boosts damage, fire rate and range."
        };

        if (def.chainCount > 0)
        {
            t2.chainCountBonus = 5;
            t2.chainRangeBonus = 5f;
        }
        if (def.explosionRadius > 0f)
        {
            t1.explosionRadiusBonus = 2f;
            t2.explosionRadiusBonus = 4f;
        }
        if (def.slowFactor > 0f)
        {
            t0.slowFactorBonus = 0.05f;
            t0.slowDurationBonus = 0.5f;
            t1.slowDurationBonus = 0.5f;
            t2.slowDurationBonus = 1f;
            t3.slowDurationBonus = 60f;
        }
        if (def.burnDps > 0f)
        {
            t0.burnDpsBonus = 0.5f;
            t0.burnDurationBonus = 0.5f;
        }
        if (def.projectileCount > 7)
        {
            t0.pierceBonus = 4;
            t1.pierceBonus = 5;
            t1.projectileCountBonus = 4;
            t2.projectileCountBonus = 4;
            t2.pierceBonus = 5;
            t3.pierceBonus = 1000;
        }

        path.tiers[0] = t0;
        path.tiers[1] = t1;
        path.tiers[2] = t2;
        path.tiers[3] = t3;
        return path;
    }

    public static UpgradePath NewPath(string pathName, string description = "")
    {
        return new UpgradePath
        {
            pathName = string.IsNullOrEmpty(pathName) ? "Upgrade" : pathName,
            description = description ?? "",
            tiers = new UpgradeTier[4]
            {
                new UpgradeTier(),
                new UpgradeTier(),
                new UpgradeTier(),
                new UpgradeTier()
            }
        };
    }
}

/// <summary>Formats an upgrade tier's stat changes for the tower UI.</summary>
public static class UpgradeTierText
{
    public static string Describe(UpgradeTier tier)
    {
        if (tier == null)
        {
            return "-";
        }
        if (!string.IsNullOrEmpty(tier.description))
        {
            return tier.description;
        }

        List<string> parts = new List<string>();
        if (tier.damageBonus != 0) parts.Add("+" + tier.damageBonus + " dmg");
        if (tier.rangeBonus != 0f) parts.Add("+" + tier.rangeBonus.ToString("0.#") + " rng");
        if (tier.projectileCountBonus != 0) parts.Add("+" + tier.projectileCountBonus + " shot");
        if (tier.projectileSpreadAngleBonus != 0f) parts.Add("+" + tier.projectileSpreadAngleBonus.ToString("0.#") + " deg");
        if (tier.pierceBonus != 0) parts.Add("+" + tier.pierceBonus + " pierce");
        if (tier.explosionRadiusBonus != 0f) parts.Add("+" + tier.explosionRadiusBonus.ToString("0.#") + " splash");
        if (tier.slowFactorBonus != 0f) parts.Add("+slow");
        if (tier.slowDurationBonus != 0f) parts.Add("+" + tier.slowDurationBonus.ToString("0.#") + "s slow");
        if (tier.burnDpsBonus != 0f) parts.Add("+" + tier.burnDpsBonus.ToString("0.#") + " burn");
        if (tier.burnDurationBonus != 0f) parts.Add("+" + tier.burnDurationBonus.ToString("0.#") + "s burn");
        if (tier.chainCountBonus != 0) parts.Add("+" + tier.chainCountBonus + " chain");
        if (tier.chainRangeBonus != 0f) parts.Add("+" + tier.chainRangeBonus.ToString("0.#") + " chain rng");
        if (tier.firePeriodMultiplier > 0f && Mathf.Abs(tier.firePeriodMultiplier - 1f) > 0.001f)
        {
            parts.Add("x" + tier.firePeriodMultiplier.ToString("0.##") + " fire");
        }
        if (tier.overrideIgnoresLineOfSight)
        {
            parts.Add(tier.ignoresLineOfSight ? "no LOS block" : "needs LOS");
        }
        if (tier.overrideProjectileType)
        {
            parts.Add("type -> " + tier.projectileType);
        }
        if (tier.grantsAbility)
        {
            parts.Add("Ability: " + (string.IsNullOrEmpty(tier.abilityName) ? "Special" : tier.abilityName));
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "Upgrade";
    }
}
