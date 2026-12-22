using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class ProjectileWeapon : MonoBehaviour, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Ember Bolt";
        [SerializeField, Min(0f)] private float cooldown = 0.42f;
        [SerializeField, Min(1)] private int power = 1;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField] private CriticalProfile critical = CriticalProfile.Standard;
        [SerializeField, Min(0.1f)] private float speed = 12f;
        [SerializeField, Min(0.1f)] private float range = 12f;
        [SerializeField] private Color color = new Color(1f, 0.62f, 0.24f);
        [SerializeField, Min(0)] private int splitProjectiles;
        [SerializeField, Min(0f)] private float tracerLength;
        [SerializeField, Min(1)] private int projectileCount = 1;
        [SerializeField, Min(0f)] private float spread = 10f;
        [SerializeField, Range(0f, 1f)] private float slowMultiplier = 1f;

        [SerializeField] private Sprite heldSprite;
        [SerializeField] private WeaponFireProfile fireProfile = new WeaponFireProfile();
        public Sprite HeldSprite => heldSprite;
        public WeaponFireProfile FireProfile => fireProfile;
        public string DisplayName => displayName;
        public float Cooldown => cooldown;
        public int Power => power;
        public float Range => range;
        internal void AddRollStats(WeaponRollOptions options)
        {
            options.Core(() => damage, v => damage = v, () => cooldown, v => cooldown = v, () => critical, v => critical = v);
            options.Increase(WeaponRollStat.Range, 1, () => range, v => range = v, 2f, 36f);
            options.Increase(WeaponRollStat.Speed, 1, () => speed, v => speed = v, 2f, 45f);
            options.Int(WeaponRollStat.Count, 3, () => projectileCount, v => projectileCount = v, 1, 5);
            options.Reduce(WeaponRollStat.Spread, 1, () => spread, v => spread = v, 0.85f, 2f, () => projectileCount > 1);
            options.Int(WeaponRollStat.Fragments, 3, () => splitProjectiles, v => splitProjectiles = v, 1, 8, () => splitProjectiles > 0);
            options.Reduce(WeaponRollStat.Slow, 2, () => slowMultiplier, v => slowMultiplier = v, 0.9f, 0.5f);
        }

        public void Fire(WeaponContext context)
        {
            int hitDamage = damage + context.DamageBonus;
            CriticalProfile criticalProfile = critical;
            Action<Vector2, Vector2> burst = null;
            if (splitProjectiles > 0)
            {
                int fragments = splitProjectiles;
                float fragmentSpeed = speed * 0.8f;
                float fragmentRange = range * 0.35f;
                int fragmentDamage = Mathf.Max(1, hitDamage / 2);
                burst = (position, heading) =>
                {
                    for (int index = 0; index < fragments; index++)
                    {
                        Vector2 fragment = Quaternion.Euler(0f, 0f, 360f * index / fragments) * heading;
                        context.Combat.LaunchProjectile(position, fragment, fragmentSpeed, fragmentRange, fragmentDamage, color, critical: criticalProfile);
                    }
                };
            }
            for (int index = 0; index < projectileCount; index++)
            {
                float angle = (index - (projectileCount - 1) * 0.5f) * spread;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * context.Direction;
                context.Combat.LaunchProjectile(context.Origin, direction, speed, range,
                    hitDamage, color, slowMultiplier, tracerLength, burst, criticalProfile);
            }
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Critical chance", $"{critical.Chance:P0}");
            yield return new StatLine("Critical multiplier", $"{critical.Multiplier:0.##}x");
            int hitDamage = damage + playerDamageBonus;
            yield return new StatLine("Damage per projectile", $"{hitDamage}");
            yield return new StatLine("Projectile speed", $"{speed:0.##} units/s");
            yield return new StatLine("Projectiles per shot", $"{projectileCount}");
            if (projectileCount > 1)
                yield return new StatLine("Angle between projectiles", $"{spread:0.#} degrees");
            if (splitProjectiles > 0)
                yield return new StatLine("Fragments per impact", $"{splitProjectiles} × {Mathf.Max(1, hitDamage / 2)} damage");
            if (slowMultiplier < 1f)
                yield return new StatLine("Enemy speed on hit", $"{slowMultiplier:P0} for 0.9 s");
        }
    }
}
