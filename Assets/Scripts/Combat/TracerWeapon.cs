using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class TracerWeapon : MonoBehaviour, IUpgradeableWeapon, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Ember";
        [SerializeField, Min(0f)] private float cooldown = 0.42f;
        [SerializeField, Min(1)] private int power = 1;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.1f)] private float range = 6f;
        [SerializeField, Min(1)] private int rays = 1;
        [SerializeField, Min(0f)] private float spread = 12f;
        [SerializeField] private Color color = Color.yellow;
        private IUpgrade[] upgrades;

        [SerializeField] private Sprite heldSprite;
        [SerializeField] private WeaponFireProfile fireProfile = new WeaponFireProfile();
        public Sprite HeldSprite => heldSprite;
        public WeaponFireProfile FireProfile => fireProfile;
        public string DisplayName => displayName;
        public float Cooldown => cooldown;
        public int Power => power;
        public float Range => range;
        public IReadOnlyList<IUpgrade> Upgrades => upgrades ??= BuildUpgrades();

        private IUpgrade[] BuildUpgrades()
        {
            var options = new List<IUpgrade>
            {
                new RankedUpgrade($"{DisplayName}: damage +1", 3, () => damage++),
                new RankedUpgrade($"{DisplayName}: range +2", 3, () => range += 2f),
                new RankedUpgrade($"{DisplayName}: cooldown -10%", 3, () => cooldown *= 0.9f),
                new RankedUpgrade($"{DisplayName}: +1 ray", 2, () => rays++)
            };
            if (rays > 1)
                options.Add(new RankedUpgrade($"{DisplayName}: tighter spread", 3, () => spread *= 0.8f));
            return options.ToArray();
        }

        public void Fire(WeaponContext context)
        {
            for (int i = 0; i < rays; i++)
            {
                float angle = (i - (rays - 1) * 0.5f) * spread;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * context.Direction;
                context.Combat.Trace(context.Origin, direction, range, damage + context.DamageBonus, color);
            }
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Damage per ray", $"{damage + playerDamageBonus}");
            yield return new StatLine("Rays per shot", $"{rays}");
            if (rays > 1)
                yield return new StatLine("Angle between rays", $"{spread:0.#}°");
        }
    }
}
