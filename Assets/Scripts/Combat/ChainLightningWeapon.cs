using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class ChainLightningWeapon : MonoBehaviour, IRangedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        [SerializeField] private string displayName = "Chain Lightning";
        [SerializeField] private float cooldown = 0.96f;
        [SerializeField] private int power = 3;
        [SerializeField] private int damage = 20;
        [SerializeField] private CriticalProfile critical = CriticalProfile.Standard;
        [SerializeField] private float range = 7f;
        [SerializeField] private float jumpRadius = 2.8f;
        [SerializeField] private int jumps = 3;
        [SerializeField] private Color color = new Color(0.72f, 0.9f, 1f);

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
            options.Increase(WeaponRollStat.JumpRadius, 1, () => jumpRadius, v => jumpRadius = v, 0.5f, 8f);
            options.Int(WeaponRollStat.Jumps, 3, () => jumps, v => jumps = v, 1, 10);
        }

        public void Fire(WeaponContext context)
        {
            context.Combat.ChainLightning(context.Origin, context.Direction, range, jumpRadius, jumps,
                damage + context.DamageBonus, color, critical);
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Critical chance", $"{critical.Chance:P0}");
            yield return new StatLine("Critical multiplier", $"{critical.Multiplier:0.##}x");
            yield return new StatLine("Damage per hit", $"{damage + playerDamageBonus}");
            yield return new StatLine("Additional jumps", $"{jumps}");
            yield return new StatLine("Jump radius", $"{jumpRadius:0.##} units");
        }
    }
}
