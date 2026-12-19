using UnityEngine;

namespace ProjectHell
{
    public interface ITerrainHazard
    {
        Vector2Int SizeInCells { get; }
        Color FloorColor { get; }
        Vector2 Apply(PlayerController player, Vector2 walkingVelocity);
    }
}
