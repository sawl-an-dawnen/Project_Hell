using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class ProjectileWeapon : MonoBehaviour, IUpgradeableWeapon, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Ember Bolt";
        [SerializeField, Min(0f)] private float cooldown = 0.42f;
        [SerializeField, Min(1)] private int power = 1;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.1f)] private float speed = 12f;
        [SerializeField, Min(0.1f)] private float range = 12f;
        [SerializeField] private Color color = new Color(1f, 0.62f, 0.24f);
        [SerializeField, Min(0)] private int splitProjectiles;
        [SerializeField, Min(0f)] private float tracerLength;
        private int projectileCount = 1;
        private float slowMultiplier = 1f;
        private IUpgrade[] upgrades;

        [SerializeField] private Sprite heldSprite;
        [SerializeField] private WeaponFireProfile fireProfile = new WeaponFireProfile();
        public Sprite HeldSprite => heldSprite;
        public WeaponFireProfile FireProfile => fireProfile;
        public string DisplayName => displayName;
        public float Cooldown => cooldown;
        public int Power => power;
        public float Range => range;
        public IReadOnlyList<IUpgrade> Upgrades => upgrades ??= new IUpgrade[]
        {
            new RankedUpgrade($"{DisplayName}: damage +1", 3, () => damage++),
            new RankedUpgrade($"{DisplayName}: range +2", 3, () => range += 2f),
            new RankedUpgrade($"{DisplayName}: projectile speed +2", 3, () => speed += 2f),
            new RankedUpgrade($"{DisplayName}: cooldown -10%", 3, () => cooldown *= 0.9f),
            new RankedUpgrade($"{DisplayName}: +1 projectile", 2, () => projectileCount++),
            new RankedUpgrade($"{DisplayName}: slow enemies on hit", 2, () => slowMultiplier *= 0.75f)
        };

        public void Fire(WeaponContext context)
        {
            int hitDamage = damage + context.DamageBonus;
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
                        context.Combat.LaunchProjectile(position, fragment, fragmentSpeed, fragmentRange, fragmentDamage, color);
                    }
                };
            }
            for (int index = 0; index < projectileCount; index++)
            {
                float angle = (index - (projectileCount - 1) * 0.5f) * 10f;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * context.Direction;
                context.Combat.LaunchProjectile(context.Origin, direction, speed, range,
                    hitDamage, color, slowMultiplier, tracerLength, burst);
            }
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            int hitDamage = damage + playerDamageBonus;
            yield return new StatLine("Damage per projectile", $"{hitDamage}");
            yield return new StatLine("Projectile speed", $"{speed:0.##} units/s");
            yield return new StatLine("Projectiles per shot", $"{projectileCount}");
            if (splitProjectiles > 0)
                yield return new StatLine("Fragments per impact", $"{splitProjectiles} × {Mathf.Max(1, hitDamage / 2)} damage");
            if (slowMultiplier < 1f)
                yield return new StatLine("Enemy speed on hit", $"{slowMultiplier:P0} for 0.9 s");
        }
    }
}
