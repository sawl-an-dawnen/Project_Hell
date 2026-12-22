using System;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class Projectile : MonoBehaviour
    {
        private WeaponCombat combat;
        private Vector2 direction;
        private float speed;
        private float remainingRange;
        private int damage;
        private CriticalProfile critical;
        private float slowMultiplier;
        private float tracerLength;
        private float distanceTraveled;
        private SpriteRenderer tracer;
        private Action<Vector2, Vector2> burst;
        internal Vector2 Direction => direction;
        internal float Speed => speed;
        internal float RemainingRange => remainingRange;

        internal void Initialize(WeaponCombat weaponCombat, Vector2 heading, float travelSpeed, float range, int hitDamage,
            float slow, float trailLength, Action<Vector2, Vector2> onBurst, CriticalProfile criticalProfile = default)
        {
            combat = weaponCombat;
            direction = heading;
            speed = travelSpeed;
            remainingRange = range;
            damage = hitDamage;
            critical = criticalProfile;
            slowMultiplier = slow;
            tracerLength = trailLength;
            distanceTraveled = 0f;
            burst = onBurst;
            if (tracerLength > 0f)
            {
                Color color = GetComponent<SpriteRenderer>().color;
                color.a *= 0.7f;
                if (tracer == null)
                    tracer = SquareVisual.Create(transform, "Projectile Trail", Vector2.zero, Vector2.one, color, 2);
                tracer.color = color;
            }
            if (tracer != null)
                tracer.enabled = false;
        }

        internal void ResetForPool()
        {
            burst = null;
            critical = default;
            combat = null;
            if (tracer != null)
                tracer.enabled = false;
        }

        private void Update()
        {
            if (combat.Ended)
            {
                combat.ReleaseProjectile(this);
                return;
            }

            Vector2 origin = transform.position;
            float step = Mathf.Min(speed * Time.deltaTime, remainingRange);
            if (step <= 0f)
                return;
            bool hit = combat.ResolveShot(origin, direction, step, damage, out float traveled, slowMultiplier, critical);
            transform.position = origin + direction * traveled;
            combat.UpdateProjectilePosition(this);
            remainingRange -= traveled;
            distanceTraveled += traveled;
            if (tracerLength > 0f && tracer != null)
            {
                float length = Mathf.Min(tracerLength, distanceTraveled);
                float scale = transform.localScale.x;
                tracer.transform.localPosition = Vector3.left * (length * 0.5f / scale);
                tracer.transform.localScale = new Vector3(length / scale, 0.27f, 1f);
                tracer.enabled = true;
            }
            if (hit || remainingRange <= 0f)
            {
                Vector2 burstPosition = origin + direction * Mathf.Max(0f, traveled - 0.025f);
                burst?.Invoke(burstPosition, direction);
                combat.ReleaseProjectile(this);
            }
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.RemoveProjectile(this);
        }
    }
}
