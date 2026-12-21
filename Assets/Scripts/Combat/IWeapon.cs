using UnityEngine;

namespace ProjectHell
{
    public interface IWeapon
    {
        string DisplayName { get; }
        float Cooldown { get; }
        int Power { get; }
        void Fire(WeaponContext context);
    }

    public interface IUpgradeableWeapon : IWeapon
    {
        System.Collections.Generic.IReadOnlyList<IUpgrade> Upgrades { get; }
    }

    public interface IWeaponVisual
    {
        Sprite HeldSprite { get; }
    }

    public interface IRangedWeapon : IWeapon
    {
        float Range { get; }
    }

    public interface IWeaponStats
    {
        System.Collections.Generic.IEnumerable<StatLine> ReadStats(int playerDamageBonus);
    }

    public readonly struct StatLine
    {
        public string Label { get; }
        public string Value { get; }

        public StatLine(string label, string value)
        {
            Label = label;
            Value = value;
        }
    }

    internal interface ISustainedWeapon : IWeapon
    {
        bool Passive { get; }
        void UpdateVisual(WeaponContext context);
        void StopVisual();
    }

    public readonly struct WeaponContext
    {
        public Vector2 Origin { get; }
        public Vector2 PlayerOrigin { get; }
        public Vector2 Direction { get; }
        public WeaponCombat Combat { get; }
        public int DamageBonus { get; }

        public WeaponContext(Vector2 origin, Vector2 direction, WeaponCombat combat, int damageBonus = 0,
            Vector2? playerOrigin = null)
        {
            Origin = origin;
            PlayerOrigin = playerOrigin ?? origin;
            Direction = direction;
            Combat = combat;
            DamageBonus = damageBonus;
        }
    }
}
