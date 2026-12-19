using UnityEngine;

namespace ProjectHell
{
    public sealed class InterceptSteering : MonoBehaviour, IEnemySteering
    {
        [SerializeField, Min(0f)] private float leadTime = 0.35f;
        [SerializeField, Min(0f)] private float maxLeadDistance = 1.8f;

        public Vector2 GetDestination(Vector2 enemyPosition, PlayerController target, MapGenerationController map,
            WeaponCombat combat, float radius)
        {
            Vector2 position = target.transform.position;
            Vector2 lead = position + Vector2.ClampMagnitude(target.Velocity * leadTime, maxLeadDistance);
            return map.CanMoveStraight(position, lead, 0f) ? lead : position;
        }
    }
}
