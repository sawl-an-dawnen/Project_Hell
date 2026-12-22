using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class SustainedWeapon : MonoBehaviour, IRangedWeapon, ISustainedWeapon, IWeaponStats, IWeaponVisual, IWeaponFireProfile
    {
        private enum Effect { Beam, Aura, Orbit }

        [SerializeField] private Effect effect;
        [SerializeField] private string displayName;
        [SerializeField, Min(0.05f)] private float cooldown = 0.5f;
        [SerializeField, Min(1)] private int power = 2;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField] private CriticalProfile critical = CriticalProfile.Standard;
        [SerializeField, Min(0.1f)] private float range = 5f;
        [SerializeField, Min(0.1f)] private float orbitHitRadius = 0.48f;
        [SerializeField, Min(0f)] private float orbitSpeed = 230f;
        [SerializeField] private Color color = Color.white;

        private SpriteRenderer visual;

        [SerializeField] private Sprite heldSprite;
        [SerializeField] private WeaponFireProfile fireProfile = new WeaponFireProfile();
        public Sprite HeldSprite => heldSprite;
        public WeaponFireProfile FireProfile => fireProfile;
        public string DisplayName => displayName;
        public float Cooldown => cooldown;
        public int Power => power;
        public float Range => effect == Effect.Orbit ? range + orbitHitRadius : range;
        public bool Passive => effect != Effect.Beam;
        internal void AddRollStats(WeaponRollOptions options)
        {
            options.Core(() => damage, v => damage = v, () => cooldown, v => cooldown = v, () => critical, v => critical = v);
            options.Increase(WeaponRollStat.Range, 1, () => range, v => range = v,
                effect == Effect.Beam ? 1f : 0.4f, effect == Effect.Beam ? 24f : 8f);
            if (effect == Effect.Orbit)
            {
                options.Increase(WeaponRollStat.OrbitSpeed, 1, () => orbitSpeed, v => orbitSpeed = v, 30f, 600f);
                options.Increase(WeaponRollStat.OrbitHitRadius, 2, () => orbitHitRadius, v => orbitHitRadius = v, 0.15f, 2f);
            }
        }

        public void Fire(WeaponContext context)
        {
            int hitDamage = damage + context.DamageBonus;
            switch (effect)
            {
                case Effect.Beam:
                    context.Combat.ResolveShot(context.Origin, context.Direction, range, hitDamage, out _, critical: critical);
                    break;
                case Effect.Aura:
                    context.Combat.DamageArea(context.PlayerOrigin, range, hitDamage, critical);
                    break;
                case Effect.Orbit:
                    context.Combat.DamageArea(OrbitPosition(context), orbitHitRadius, hitDamage, critical);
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
            yield return new StatLine("Critical chance", $"{critical.Chance:P0}");
            yield return new StatLine("Critical multiplier", $"{critical.Multiplier:0.##}x");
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
