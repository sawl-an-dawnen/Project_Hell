using System;
using UnityEngine;

namespace ProjectHell
{
    // Shared provisional scale; power rating/threat and currency remain separate from HP/damage.
    internal static class DamageRules
    {
        internal const int BasePlayerHealth = 100;
        internal const int HealthPerRank = 10;
        internal const int DamagePerRank = 5;
        internal const int ShopHeal = 30;
        internal const int ShopHealCost = 4;
        internal const float DefaultHitProtection = 0.7f;

        internal static bool CanTakeDamage(int amount, bool alive, bool dashing, bool testInvulnerable,
            float now, float damageReadyAt) =>
            amount > 0 && alive && !dashing && !testInvulnerable && now >= damageReadyAt;

        internal static int AfterDamage(int health, int amount) =>
            Mathf.Max(0, health - Mathf.Max(0, amount));

        internal static int AfterHealing(int health, int maximum, int amount) =>
            (int)Math.Min(Mathf.Max(0, maximum), (long)Mathf.Max(0, health) + Mathf.Max(0, amount));
    }

    // A copy travels with the shot. A roll is performed separately for every actual enemy hit,
    // including fragments, chain jumps and individual victims of sustained area effects.
    [Serializable]
    public struct CriticalProfile
    {
        [SerializeField, Range(0f, 1f)] private float chance;
        [SerializeField, Min(1f)] private float multiplier;

        public CriticalProfile(float chance, float multiplier)
        {
            this.chance = Mathf.Clamp01(chance);
            this.multiplier = Mathf.Max(1f, multiplier);
        }

        public float Chance => Mathf.Clamp01(chance);
        public float Multiplier => Mathf.Max(1f, multiplier);
        public static CriticalProfile Standard => new CriticalProfile(0.1f, 2f);

        internal int Resolve(int damage, double roll, out bool critical)
        {
            critical = damage > 0 && roll < Chance;
            if (!critical) return Mathf.Max(0, damage);
            double scaled = Math.Round(damage * (double)Multiplier, MidpointRounding.AwayFromZero);
            return (int)Math.Min(int.MaxValue, scaled);
        }
    }
}