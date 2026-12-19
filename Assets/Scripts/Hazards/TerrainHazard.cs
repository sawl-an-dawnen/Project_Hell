using UnityEngine;

namespace ProjectHell
{
    public sealed class TerrainHazard : MonoBehaviour, ITerrainHazard
    {
        [SerializeField] private Vector2Int sizeInCells = new Vector2Int(2, 2);
        [SerializeField] private Color floorColor = Color.red;
        [SerializeField, Min(0)] private int damage;
        [SerializeField, Range(0f, 1f)] private float speedMultiplier = 1f;
        [SerializeField] private Vector2 pushVelocity;

        public Vector2Int SizeInCells => sizeInCells;
        public Color FloorColor => floorColor;

        public Vector2 Apply(PlayerController player, Vector2 walkingVelocity)
        {
            if (damage > 0)
                player.TakeDamage(damage);
            return walkingVelocity * speedMultiplier + pushVelocity;
        }
    }
}
