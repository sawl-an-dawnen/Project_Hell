using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class TracerWeapon : MonoBehaviour, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Ember";
        [SerializeField, Min(0f)] private float cooldown = 0.42f;
        [SerializeField, Min(1)] private int power = 1;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField] private CriticalProfile critical = CriticalProfile.Standard;
        [SerializeField, Min(0.1f)] private float range = 6f;
        [SerializeField, Min(1)] private int rays = 1;
        [SerializeField, Min(0f)] private float spread = 12f;
        [SerializeField] private Color color = Color.yellow;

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
            options.Int(WeaponRollStat.Count, 3, () => rays, v => rays = v, 1, 7);
            options.Reduce(WeaponRollStat.Spread, 1, () => spread, v => spread = v, 0.85f, 2f, () => rays > 1);
        }

        public void Fire(WeaponContext context)
        {
            for (int i = 0; i < rays; i++)
            {
                float angle = (i - (rays - 1) * 0.5f) * spread;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * context.Direction;
                context.Combat.Trace(context.Origin, direction, range, damage + context.DamageBonus, color, critical);
            }
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Critical chance", $"{critical.Chance:P0}");
            yield return new StatLine("Critical multiplier", $"{critical.Multiplier:0.##}x");
            yield return new StatLine("Damage per ray", $"{damage + playerDamageBonus}");
            yield return new StatLine("Rays per shot", $"{rays}");
            if (rays > 1)
                yield return new StatLine("Angle between rays", $"{spread:0.#}°");
        }
    }
}
