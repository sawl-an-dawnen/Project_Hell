using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class SustainedWeapon : MonoBehaviour, IUpgradeableWeapon, IRangedWeapon, ISustainedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        private enum Effect { Beam, Aura, Orbit }

        [SerializeField] private Effect effect;
        [SerializeField] private string displayName;
        [SerializeField, Min(0.05f)] private float cooldown = 0.5f;
        [SerializeField, Min(1)] private int power = 2;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.1f)] private float range = 5f;
        [SerializeField, Min(0.1f)] private float orbitHitRadius = 0.48f;
        [SerializeField, Min(0f)] private float orbitSpeed = 230f;
        [SerializeField] private Color color = Color.white;

        private SpriteRenderer visual;
        private IUpgrade[] upgrades;

        [SerializeField] private Sprite heldSprite;
        [SerializeField] private WeaponFireProfile fireProfile = new WeaponFireProfile();
        public Sprite HeldSprite => heldSprite;
        public WeaponFireProfile FireProfile => fireProfile;
        public string DisplayName => displayName;
        public float Cooldown => cooldown;
        public int Power => power;
        public float Range => effect == Effect.Orbit ? range + orbitHitRadius : range;
        public bool Passive => effect != Effect.Beam;
        public IReadOnlyList<IUpgrade> Upgrades => upgrades ??= BuildUpgrades();

        private IUpgrade[] BuildUpgrades()
        {
            string reach = effect == Effect.Beam ? "range" : effect == Effect.Aura ? "radius" : "orbit distance";
            var options = new List<IUpgrade>
            {
                new RankedUpgrade($"{DisplayName}: damage +1", 3, () => damage++),
                new RankedUpgrade($"{DisplayName}: {reach} +0.4", 3, () => range += 0.4f),
                new RankedUpgrade($"{DisplayName}: tick interval -10%", 3, () => cooldown *= 0.9f)
            };
            if (effect == Effect.Orbit)
                options.Add(new RankedUpgrade($"{DisplayName}: orbit speed +30", 3, () => orbitSpeed += 30f));
            return options.ToArray();
        }

        public void Fire(WeaponContext context)
        {
            int hitDamage = damage + context.DamageBonus;
            switch (effect)
            {
                case Effect.Beam:
                    context.Combat.ResolveShot(context.Origin, context.Direction, range, hitDamage, out _);
                    break;
                case Effect.Aura:
                    context.Combat.DamageArea(context.PlayerOrigin, range, hitDamage);
                    break;
                case Effect.Orbit:
                    context.Combat.DamageArea(OrbitPosition(context), orbitHitRadius, hitDamage);
                    break;
            }
        }

        public void UpdateVisual(WeaponContext context)
        {
            if (visual == null)
            {
                visual = SquareVisual.Create(context.Combat.EffectsRoot, displayName, Vector2.zero, Vector2.one, color,
                    effect == Effect.Aura ? 0 : 3);
                if (effect != Effect.Beam)
                    visual.sprite = CircleSprite.Get();
            }

            visual.enabled = true;
            switch (effect)
            {
                case Effect.Beam:
                    context.Combat.FindShotTarget(context.Origin, context.Direction, range, out float distance, out _);
                    WeaponCombat.SetLine(visual, context.Origin, context.Origin + context.Direction * distance, 0.12f);
                    break;
                case Effect.Aura:
                    visual.transform.position = context.PlayerOrigin;
                    visual.transform.localScale = Vector2.one * (range * 2f);
                    break;
                case Effect.Orbit:
                    visual.transform.position = OrbitPosition(context);
                    visual.transform.localScale = Vector2.one * (orbitHitRadius * 2f);
                    break;
            }
        }

        public void StopVisual()
        {
            if (visual != null)
                visual.enabled = false;
        }

        public IEnumerable<StatLine> ReadStats(int playerDamageBonus)
        {
            yield return new StatLine("Damage per tick", $"{damage + playerDamageBonus}");
            yield return new StatLine("Activation", Passive ? "Passive while equipped" : "Hold fire");
            if (effect == Effect.Orbit)
            {
                yield return new StatLine("Orbit distance", $"{range:0.##} units");
                yield return new StatLine("Orb hit radius", $"{orbitHitRadius:0.##} units");
                yield return new StatLine("Orbit speed", $"{orbitSpeed:0.#}°/s");
            }
        }

        private Vector2 OrbitPosition(WeaponContext context)
        {
            float angle = Time.time * orbitSpeed * Mathf.Deg2Rad;
            return context.Combat.ClearOrbitPosition(context.PlayerOrigin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), range);
        }

        private void OnDestroy()
        {
            if (visual != null)
                Destroy(visual.gameObject);
        }
    }
}
