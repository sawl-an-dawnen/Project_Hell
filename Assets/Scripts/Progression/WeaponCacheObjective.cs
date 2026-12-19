using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class WeaponCacheObjective
    {
        private const float CaptureSeconds = 6f;
        private const float HalfSize = 1.35f;
        private readonly Transform parent;
        private readonly MapGenerationController map;
        private SpriteRenderer marker;
        private Vector2 center;
        private float progress;

        public WeaponCacheObjective(Transform parent, MapGenerationController map)
        {
            this.parent = parent;
            this.map = map;
        }

        public bool Completed { get; private set; }
        public string Status { get; private set; } = "";
        public ObjectiveMarker? Target => marker != null && !Completed
            ? new ObjectiveMarker(center, "Cache", new Color(1f, 0.76f, 0.32f)) : (ObjectiveMarker?)null;

        public bool Update(IReadOnlyList<PlayerController> players, float deltaTime)
        {
            if (Completed)
                return false;

            if (marker == null)
            {
                foreach (PlayerController player in players)
                {
                    if (!player.CanFight || !map.TryFindObjectiveCenter(player.transform.position, HalfSize, out center))
                        continue;
                    marker = SquareVisual.Create(parent, "Weapon Cache", Vector2.zero, Vector2.one * (HalfSize * 2f),
                        new Color(0.98f, 0.63f, 0.12f, 0.57f), -1);
                    marker.transform.position = center;
                    marker.sprite = CircleSprite.Get();
                    break;
                }
                if (marker == null)
                {
                    Status = "Weapon cache: move into an open room";
                    return false;
                }
            }

            Vector2 nearestOffset = Vector2.one * float.PositiveInfinity;
            bool occupied = false;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                Vector2 offset = center - (Vector2)player.transform.position;
                if (offset.sqrMagnitude < nearestOffset.sqrMagnitude)
                    nearestOffset = offset;
                if (offset.sqrMagnitude <= HalfSize * HalfSize &&
                    map.CanMoveStraight(player.transform.position, center, 0f))
                    occupied = true;
            }

            if (occupied)
                progress += deltaTime;
            if (progress >= CaptureSeconds)
            {
                Completed = true;
                marker.enabled = false;
                Object.Destroy(marker.gameObject);
                Status = "Weapon cache secured";
                return true;
            }

            string direction = Mathf.Abs(nearestOffset.x) >= Mathf.Abs(nearestOffset.y)
                ? (nearestOffset.x >= 0f ? "east" : "west")
                : (nearestOffset.y >= 0f ? "north" : "south");
            string remaining = $"{Mathf.CeilToInt(CaptureSeconds - progress)}s";
            Status = occupied ? $"Weapon cache: hold the zone for {remaining}" :
                $"Weapon cache: {nearestOffset.magnitude:0} units {direction} | Hold for {remaining}";
            return false;
        }
    }
}
