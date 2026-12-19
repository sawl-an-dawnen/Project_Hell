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
        private float slowMultiplier;
        private float tracerLength;
        private float distanceTraveled;
        private SpriteRenderer tracer;
        private Action<Vector2, Vector2> burst;
        internal Vector2 Direction => direction;
        internal float Speed => speed;
        internal float RemainingRange => remainingRange;

        internal void Initialize(WeaponCombat weaponCombat, Vector2 heading, float travelSpeed, float range, int hitDamage,
            float slow, float trailLength, Action<Vector2, Vector2> onBurst)
        {
            combat = weaponCombat;
            direction = heading;
            speed = travelSpeed;
            remainingRange = range;
            damage = hitDamage;
            slowMultiplier = slow;
            tracerLength = trailLength;
            burst = onBurst;
            if (tracerLength > 0f)
            {
                Color color = GetComponent<SpriteRenderer>().color;
                color.a *= 0.7f;
                tracer = SquareVisual.Create(transform, "Projectile Trail", Vector2.zero, Vector2.one, color, 2);
                tracer.enabled = false;
            }
        }

        private void Update()
        {
            if (combat.Ended)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 origin = transform.position;
            float step = Mathf.Min(speed * Time.deltaTime, remainingRange);
            if (step <= 0f)
                return;
            bool hit = combat.ResolveShot(origin, direction, step, damage, out float traveled, slowMultiplier);
            transform.position = origin + direction * traveled;
            remainingRange -= traveled;
            distanceTraveled += traveled;
            if (tracer != null)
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
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.RemoveProjectile(this);
        }
    }
}
