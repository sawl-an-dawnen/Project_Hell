using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class ExperiencePickups
    {
        private const float CollectRadius = 0.7f;
        private const float EdgeSpeed = 7f;
        private const float CloseSpeed = 16f;

        private readonly List<(SpriteRenderer Visual, int Amount)> drops = new List<(SpriteRenderer, int)>();
        private readonly Transform parent;
        private readonly MapGenerationController map;

        public ExperiencePickups(Transform parent, MapGenerationController map)
        {
            this.parent = parent;
            this.map = map;
        }

        public void Drop(Vector2 position, int amount)
        {
            SpriteRenderer visual = SquareVisual.Create(parent, "XP Pickup", Vector2.zero, Vector2.one * 0.23f,
                new Color(0.46f, 1f, 0.49f), 1);
            visual.transform.position = position;
            visual.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            drops.Add((visual, amount));
        }

        public void Update(IReadOnlyList<PlayerController> players, TeamProgression progression, float deltaTime)
        {
            for (int index = drops.Count - 1; index >= 0; index--)
            {
                var drop = drops[index];
                Vector2 position = drop.Visual.transform.position;
                PlayerController target = null;
                float nearestSquared = float.PositiveInfinity;
                foreach (PlayerController player in players)
                {
                    if (!player.CanFight)
                        continue;

                    Vector2 playerPosition = player.transform.position;
                    float squaredDistance = (playerPosition - position).sqrMagnitude;
                    float range = Mathf.Max(CollectRadius, player.PickupRange);
                    if (squaredDistance > range * range || squaredDistance >= nearestSquared ||
                        !map.CanMoveStraight(position, playerPosition, 0f))
                        continue;

                    target = player;
                    nearestSquared = squaredDistance;
                }

                if (target == null)
                    continue;

                Vector2 destination = target.transform.position;
                float distance = Mathf.Sqrt(nearestSquared);
                if (distance > CollectRadius)
                {
                    float closeness = Mathf.InverseLerp(Mathf.Max(CollectRadius, target.PickupRange), CollectRadius, distance);
                    float speed = Mathf.Lerp(EdgeSpeed, CloseSpeed, closeness * closeness);
                    position = Vector2.MoveTowards(position, destination, speed * deltaTime);
                    drop.Visual.transform.position = position;
                    if ((destination - position).sqrMagnitude > CollectRadius * CollectRadius)
                        continue;
                }

                drops.RemoveAt(index);
                drop.Visual.enabled = false;
                Object.Destroy(drop.Visual.gameObject);
                progression.AwardExperience(drop.Amount);
            }
        }
    }
}
