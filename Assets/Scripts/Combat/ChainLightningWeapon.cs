using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class ChainLightningWeapon : MonoBehaviour, IUpgradeableWeapon, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Chain Lightning";
        [SerializeField] private float cooldown = 0.96f;
        [SerializeField] private int power = 3;
        [SerializeField] private int damage = 2;
        [SerializeField] private float range = 7f;
        [SerializeField] private float jumpRadius = 2.8f;
        [SerializeField] private int jumps = 3;
        [SerializeField] private Color color = new Color(0.72f, 0.9f, 1f);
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
            new RankedUpgrade($"{DisplayName}: jump distance +0.5", 3, () => jumpRadius += 0.5f),
            new RankedUpgrade($"{DisplayName}: +1 chain jump", 2, () => jumps++),
            new RankedUpgrade($"{DisplayName}: cooldown -10%", 3, () => cooldown *= 0.9f)
        };

        public void Fire(WeaponContext context)
        {
            context.Combat.ChainLightning(context.Origin, context.Direction, range, jumpRadius, jumps,
                damage + context.DamageBonus, color);
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Damage per hit", $"{damage + playerDamageBonus}");
            yield return new StatLine("Additional jumps", $"{jumps}");
            yield return new StatLine("Jump radius", $"{jumpRadius:0.##} units");
        }
    }
}
