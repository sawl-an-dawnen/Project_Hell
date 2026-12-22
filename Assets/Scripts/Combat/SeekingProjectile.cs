using UnityEngine;

namespace ProjectHell
{
    internal sealed class SeekingProjectile : MonoBehaviour
    {
        private const float Clearance = 0.04f;
        private WeaponCombat combat;
        private MapGenerationController map;
        private EnemyController target;
        private SpriteRenderer trail;
        private float speed;
        private float trailLength;
        private float distanceTraveled;
        private int damage;
        private CriticalProfile critical;

        internal void Initialize(WeaponCombat owner, MapGenerationController arena, EnemyController enemy,
            float travelSpeed, int hitDamage, float length, Color color, CriticalProfile criticalProfile = default)
        {
            combat = owner;
            combat.RegisterOtherProjectile();
            map = arena;
            target = enemy;
            speed = travelSpeed;
            damage = hitDamage;
            critical = criticalProfile;
            trailLength = length;
            color.a *= 0.65f;
            trail = SquareVisual.Create(transform, "Seeking Trail", Vector2.zero, Vector2.one, color, 2);
            trail.enabled = false;
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.RemoveOtherProjectile();
                combat = null;
            }
        }

        private void Update()
        {
            if (combat.Ended)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.deltaTime <= 0f)
                return;

            Vector2 origin = transform.position;
            if (target == null || !target.isActiveAndEnabled)
                target = combat.NearestEnemy(origin);
            if (target == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 destination = target.transform.position;
            Vector2 waypoint = map.CanMoveStraight(origin, destination, Clearance)
                ? destination
                : map.NextWaypoint(origin, destination, Clearance);
            Vector2 travel = Vector2.ClampMagnitude(waypoint - origin, speed * Time.deltaTime);
            Vector2 end = map.Move(origin, travel, Clearance);
            Vector2 moved = end - origin;
            float length = moved.magnitude;
            Vector2 direction = length > 0.0001f ? moved / length : Vector2.zero;

            Bounds hitbox = target.HitBounds;
            if (hitbox.Contains(origin) ||
                (length > 0f && hitbox.IntersectRay(new Ray(origin, direction), out float hit) && hit <= length))
            {
                combat.DealEnemyDamage(target, damage, critical);
                Destroy(gameObject);
                return;
            }

            transform.position = end;
            if (length <= 0.0001f)
                return;

            distanceTraveled += length;
            float shownLength = Mathf.Min(trailLength, distanceTraveled);
            map.TraceTerrain(end, -direction, shownLength, Clearance, out shownLength);
            trail.enabled = shownLength > 0f;
            WeaponCombat.SetLine(trail, end - direction * shownLength, end, 0.045f);
        }
    }
}
