using UnityEngine;

namespace ProjectHell
{
    public sealed class EnemyProjectileAttack : MonoBehaviour, IEnemySteering
    {
        private enum ShotType { Direct, Predictive, Homing, SlowField }

        [SerializeField] private ShotType shotType;
        [SerializeField, Min(0.1f)] private float preferredDistance = 5f;
        [SerializeField, Min(0f)] private float retreatDistance = 2.3f;
        [SerializeField, Min(0.1f)] private float firingRange = 8f;
        [SerializeField, Min(0.1f)] private float shotCooldown = 2.4f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 4.3f;
        [SerializeField, Min(0.1f)] private float projectileRange = 10f;
        [SerializeField, Min(0)] private int damage = 10;
        [SerializeField, Min(0f)] private float maxLeadTime = 1.25f;
        [SerializeField, Min(0f)] private float homingTurnSpeed = 55f;
        [SerializeField, Min(0.1f)] private float slowRadius = 1.6f;
        [SerializeField, Min(0.1f)] private float slowDuration = 4.5f;
        [SerializeField, Min(0.1f)] private float slowFieldSpeed = 2.2f;
        [SerializeField, Range(0.1f, 1f)] private float slowMultiplier = 0.5f;
        [SerializeField] private Color shotColor = new Color(1f, 0.69f, 0.22f);

        private float nextShot;

        public Vector2 GetDestination(Vector2 enemyPosition, PlayerController target, MapGenerationController map,
            WeaponCombat combat, float radius)
        {
            Vector2 targetPosition = target.transform.position;
            Vector2 offset = targetPosition - enemyPosition;
            float distance = offset.magnitude;
            if (!map.CanMoveStraight(enemyPosition, targetPosition, 0f))
                return targetPosition;

            Vector2 direction = distance > 0.001f ? offset / distance : Vector2.right;
            float firingDistance = Mathf.Min(firingRange, projectileRange);
            float standOff = Mathf.Min(preferredDistance, firingDistance);
            if (distance > standOff)
                return enemyPosition + direction * (distance - standOff);

            float retreat = Mathf.Min(retreatDistance, standOff) - distance;
            if (retreat <= 0f)
                return enemyPosition;

            Vector2 retreatPoint = map.Move(enemyPosition, -direction * retreat, radius);
            return retreatPoint;
        }

        internal void TryFire(Vector2 origin, PlayerController target, MapGenerationController map, WeaponCombat combat)
        {
            if (Time.time < nextShot)
                return;

            Vector2 offset = (Vector2)target.transform.position - origin;
            float distance = offset.magnitude;
            if (distance > Mathf.Min(firingRange, projectileRange) || distance <= 0.001f ||
                !map.CanMoveStraight(origin, target.transform.position, 0f))
                return;

            Vector2 aim = offset;
            if (shotType == ShotType.Predictive)
            {
                float travelTime = ProjectileAim.InterceptTime(offset, target.Velocity, projectileSpeed);
                Vector2 lead = offset + target.Velocity * Mathf.Min(travelTime, maxLeadTime);
                if (lead.sqrMagnitude > 0.0001f && map.CanMoveStraight(origin, origin + lead, 0f))
                    aim = lead;
            }

            if (shotType == ShotType.SlowField)
            {
                var field = new SlowFieldSettings(slowRadius, slowDuration, slowMultiplier);
                combat.LaunchSlowField(origin, aim.normalized, slowFieldSpeed, field, shotColor);
            }
            else
            {
                combat.LaunchEnemyProjectile(origin, aim.normalized, projectileSpeed, projectileRange, damage, shotColor,
                    shotType == ShotType.Homing ? target : null, homingTurnSpeed);
            }
            nextShot = Time.time + shotCooldown;
        }
    }
}
