using UnityEngine;

namespace ProjectHell
{
    public interface IEnemySteering
    {
        Vector2 GetDestination(Vector2 enemyPosition, PlayerController target, MapGenerationController map,
            WeaponCombat combat, float radius);
    }
}
