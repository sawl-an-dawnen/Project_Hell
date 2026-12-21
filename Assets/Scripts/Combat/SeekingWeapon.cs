using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class SeekingWeapon : MonoBehaviour, IUpgradeableWeapon, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Tracer Round";
        [SerializeField] private float cooldown = 0.48f;
        [SerializeField] private int power = 2;
        [SerializeField] private int damage = 1;
        [SerializeField] private float speed = 22f;
        [SerializeField] private float range = 15f;
        [SerializeField] private float tracerLength = 0.95f;
        [SerializeField] private Color color = new Color(0.45f, 0.97f, 0.75f);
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
            new RankedUpgrade($"{DisplayName}: projectile speed +2", 3, () => speed += 2f),
            new RankedUpgrade($"{DisplayName}: cooldown -10%", 3, () => cooldown *= 0.9f)
        };

        public void Fire(WeaponContext context) =>
            context.Combat.LaunchSeekingShot(context.Origin, speed, damage + context.DamageBonus, color, tracerLength);

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Damage per hit", $"{damage + playerDamageBonus}");
            yield return new StatLine("Projectile speed", $"{speed:0.##} units/s");
            yield return new StatLine("Targeting", "Nearest enemy. Retargets on defeat.");
            yield return new StatLine("Travel range", "No distance limit");
        }
    }
}
