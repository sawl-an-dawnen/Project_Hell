using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal enum WeaponRollStat
    {
        Damage, Interval, Range, Speed, Count, Spread, Fragments, JumpRadius, Jumps,
        OrbitSpeed, OrbitHitRadius, CriticalChance, CriticalMultiplier, Magazine, Reload,
        HeatCapacity, HeatRecovery, Cooling, Slow
    }

    [Serializable]
    internal sealed class WeaponGenerationSettings
    {
        private static readonly float[] DefaultMultipliers = { 1f, 1.3f, 1.7f, 2.2f, 2.9f, 3.6f, 4.5f };
        [SerializeField, Min(1)] private int baseAllowance = 3;
        [SerializeField, Min(0f)] private float allowancePerLevel = 0.5f;
        [SerializeField, Min(1)] private int maximumAllowance = 120;
        [SerializeField, Min(1)] private int upgradeAllowance = 3;
        [SerializeField] private float[] rarityMultipliers = { 1f, 1.3f, 1.7f, 2.2f, 2.9f, 3.6f, 4.5f };
        [SerializeField] private StatWeight[] weights = Array.Empty<StatWeight>();

        [Serializable]
        private struct StatWeight
        {
            public WeaponRollStat stat;
            [Min(0f)] public float weight;
        }

        internal int Allowance(int teamLevel, WeaponRarity rarity, int weaponAllowanceBonus = 0)
        {
            int index = Mathf.Clamp((int)rarity, 0, 6);
            float multiplier = 1f;
            for (int i = 0; i <= index; i++)
                multiplier = Mathf.Max(multiplier, rarityMultipliers != null && i < rarityMultipliers.Length
                    ? rarityMultipliers[i] : DefaultMultipliers[i]);
            double raw = (Mathf.Max(1, baseAllowance) + (double)Mathf.Max(0, weaponAllowanceBonus) +
                Math.Max(0d, (double)teamLevel - 1) *
                Mathf.Max(0f, allowancePerLevel)) * multiplier;
            return (int)Math.Min(Mathf.Clamp(maximumAllowance, 1, 500), Math.Max(1d, Math.Ceiling(raw)));
        }

        internal int UpgradeAllowance => Mathf.Clamp(upgradeAllowance, 1, 500);

        internal float Weight(WeaponRollStat stat)
        {
            if (weights != null)
                foreach (var entry in weights)
                    if (entry.stat == stat) return Mathf.Max(0f, entry.weight);
            return stat switch
            {
                WeaponRollStat.Damage => 4f,
                WeaponRollStat.Interval => 3f,
                WeaponRollStat.Range => 2f,
                WeaponRollStat.CriticalChance => 2f,
                WeaponRollStat.CriticalMultiplier => 2f,
                _ => 1f
            };
        }
    }

    // One candidate spends an integer cost only if it actually changes a compatible stat.
    internal sealed class WeaponRollOptions
    {
        private sealed class Option
        {
            internal WeaponRollStat Stat;
            internal int Cost;
            internal Func<bool> Available;
            internal Action Apply;
        }
        private readonly List<Option> options = new List<Option>();

        internal void Int(WeaponRollStat stat, int cost, Func<int> get, Action<int> set, int step, int cap,
            Func<bool> compatible = null) =>
            Add(stat, cost, () => (compatible == null || compatible()) && get() < cap,
                () => set(Mathf.Min(cap, get() + step)));

        internal void Increase(WeaponRollStat stat, int cost, Func<float> get, Action<float> set, float step, float cap,
            Func<bool> compatible = null) =>
            Add(stat, cost, () => (compatible == null || compatible()) && get() < cap - 0.00001f,
                () => set(Mathf.Min(cap, get() + step)));

        internal void Reduce(WeaponRollStat stat, int cost, Func<float> get, Action<float> set, float factor, float floor,
            Func<bool> compatible = null) =>
            Add(stat, cost, () => (compatible == null || compatible()) && get() > floor + 0.00001f,
                () => set(Mathf.Max(floor, get() * factor)));

        private void Add(WeaponRollStat stat, int cost, Func<bool> available, Action apply) =>
            options.Add(new Option { Stat = stat, Cost = cost, Available = available, Apply = apply });

        internal void Core(Func<int> damage, Action<int> setDamage, Func<float> interval,
            Action<float> setInterval, Func<CriticalProfile> critical, Action<CriticalProfile> setCritical)
        {
            Int(WeaponRollStat.Damage, 1, damage, setDamage, 5, 500);
            Reduce(WeaponRollStat.Interval, 2, interval, setInterval, 0.9f, 0.08f);
            Increase(WeaponRollStat.CriticalChance, 2, () => critical().Chance,
                v => setCritical(new CriticalProfile(v, critical().Multiplier)), 0.05f, 0.75f);
            Increase(WeaponRollStat.CriticalMultiplier, 2, () => critical().Multiplier,
                v => setCritical(new CriticalProfile(critical().Chance, v)), 0.25f, 5f);
        }

        internal int Spend(System.Random random, WeaponGenerationSettings settings, int budget)
        {
            int remaining = Mathf.Max(0, budget);
            while (remaining > 0)
            {
                double weight = 0;
                foreach (var option in options)
                    if (option.Cost <= remaining && option.Available())
                        weight += settings.Weight(option.Stat);
                if (weight <= 0) break;
                double draw = random.NextDouble() * weight;
                Option chosen = null;
                foreach (var option in options)
                {
                    if (option.Cost > remaining || !option.Available()) continue;
                    float chance = settings.Weight(option.Stat);
                    if (chance <= 0) continue;
                    chosen = option;
                    if ((draw -= chance) < 0) break;
                }
                if (chosen == null) break;
                chosen.Apply();
                remaining -= chosen.Cost;
            }
            return budget - remaining;
        }
    }

    internal static class WeaponGeneration
    {
        internal static int Spend(IWeapon weapon, System.Random random, WeaponGenerationSettings settings, int budget)
        {
            var options = new WeaponRollOptions();
            switch (weapon)
            {
                case ProjectileWeapon projectile: projectile.AddRollStats(options); break;
                case TracerWeapon tracer: tracer.AddRollStats(options); break;
                case SeekingWeapon seeker: seeker.AddRollStats(options); break;
                case ChainLightningWeapon lightning: lightning.AddRollStats(options); break;
                case SustainedWeapon sustained: sustained.AddRollStats(options); break;
            }
            if (weapon is IWeaponFireProfile profiled)
                profiled.FireProfile?.AddRollStats(options);
            return options.Spend(random, settings, budget);
        }
    }
}
