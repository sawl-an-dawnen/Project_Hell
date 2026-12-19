using UnityEngine;

namespace ProjectHell
{
    public sealed class ProjectileDodgeSteering : MonoBehaviour, IEnemySteering
    {
        [SerializeField, Min(0.05f)] private float reactionWindow = 0.46f;
        [SerializeField, Min(0.1f)] private float sidestepDistance = 1.15f;
        [SerializeField, Min(0.05f)] private float sidestepTime = 0.22f;
        [SerializeField, Min(0f)] private float dodgeCooldown = 0.14f;
        [SerializeField, Min(1f)] private float dodgeSpeedMultiplier = 2.4f;

        private Vector2 sidestep;
        private float dodgeUntil;
        private float nextDodge;
        internal float SpeedMultiplier => Time.time < dodgeUntil ? dodgeSpeedMultiplier : 1f;

        public Vector2 GetDestination(Vector2 enemyPosition, PlayerController target, MapGenerationController map,
            WeaponCombat combat, float radius)
        {
            if (Time.time < dodgeUntil && (sidestep - enemyPosition).sqrMagnitude > 0.01f)
                return sidestep;

            if (Time.time < dodgeUntil)
            {
                dodgeUntil = Time.time;
                nextDodge = Time.time + dodgeCooldown;
            }
            if (Time.time >= nextDodge &&
                combat.TryGetIncomingProjectile(enemyPosition, radius, reactionWindow, out Vector2 away))
            {
                Vector2 destination = enemyPosition + away * sidestepDistance;
                if (!map.CanMoveStraight(enemyPosition, destination, radius))
                    destination = enemyPosition + away * (sidestepDistance * 0.6f);
                if (!map.CanMoveStraight(enemyPosition, destination, radius))
                    destination = enemyPosition - away * sidestepDistance;
                if (map.CanMoveStraight(enemyPosition, destination, radius))
                {
                    sidestep = destination;
                    dodgeUntil = Time.time + sidestepTime;
                    nextDodge = dodgeUntil + dodgeCooldown;
                    return sidestep;
                }
            }

            return target.transform.position;
        }
    }
}
