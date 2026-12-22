using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class SeekingWeapon : MonoBehaviour, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Tracer Round";
        [SerializeField] private float cooldown = 0.48f;
        [SerializeField] private int power = 2;
        [SerializeField] private int damage = 10;
        [SerializeField] private CriticalProfile critical = CriticalProfile.Standard;
        [SerializeField] private float speed = 22f;
        [SerializeField] private float range = 15f;
        [SerializeField] private float tracerLength = 0.95f;
        [SerializeField] private Color color = new Color(0.45f, 0.97f, 0.75f);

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
            // Seeking travel has no distance limit; its Range is only a camera rating.
            options.Increase(WeaponRollStat.Speed, 1, () => speed, v => speed = v, 2f, 45f);
        }

        public void Fire(WeaponContext context) =>
            context.Combat.LaunchSeekingShot(context.Origin, speed, damage + context.DamageBonus, color, tracerLength, critical);

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Critical chance", $"{critical.Chance:P0}");
            yield return new StatLine("Critical multiplier", $"{critical.Multiplier:0.##}x");
            yield return new StatLine("Damage per hit", $"{damage + playerDamageBonus}");
            yield return new StatLine("Projectile speed", $"{speed:0.##} units/s");
            yield return new StatLine("Targeting", "Nearest enemy. Retargets on defeat.");
            yield return new StatLine("Travel range", "No distance limit");
        }
    }
}
