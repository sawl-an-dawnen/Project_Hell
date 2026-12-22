using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace ProjectHell
{
    internal sealed class ExperiencePickups
    {
        private const float CollectRadius = 0.7f;
        private const float EdgeSpeed = 7f;
        private const float CloseSpeed = 16f;

        internal enum Kind { Experience, Money, Gold }
        private readonly List<(SpriteRenderer Visual, int Amount, Kind Type)> drops = new List<(SpriteRenderer, int, Kind)>();
        private const int RetainedPickups = 256;
        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private static readonly ProfilerMarker PickupMarker = new ProfilerMarker("ProjectHell.Pickups.Update");
        internal int Count => drops.Count;
        private readonly Transform parent;
        private readonly MapGenerationController map;

        public ExperiencePickups(Transform parent, MapGenerationController map)
        {
            this.parent = parent;
            this.map = map;
        }

        public void Drop(Vector2 position, int amount, Kind type = Kind.Experience)
        {
            Color color = type == Kind.Gold ? new Color(1f, 0.75f, 0.2f) :
                type == Kind.Money ? new Color(0.35f, 0.8f, 1f) : new Color(0.46f, 1f, 0.49f);
            string label = type == Kind.Gold ? "Gold Pickup" : type == Kind.Money ? "Money Pickup" : "Experience Pickup";
            SpriteRenderer visual;
            if (pool.Count > 0)
            {
                visual = pool.Pop();
                visual.color = color;
                if (visual.name != label)
                    visual.name = label;
                visual.gameObject.SetActive(true);
            }
            else
                visual = SquareVisual.Create(parent, label, Vector2.zero, Vector2.one * 0.23f, color, 1);
            visual.transform.position = position;
            visual.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            drops.Add((visual, amount, type));
        }

        private void Release(SpriteRenderer visual)
        {
            visual.gameObject.SetActive(false);
            if (pool.Count < RetainedPickups)
                pool.Push(visual);
            else
                Object.Destroy(visual.gameObject);
        }

        internal void Clear()
        {
            foreach (var drop in drops)
            {
                Release(drop.Visual);
            }
            drops.Clear();
        }

        public void Update(IReadOnlyList<PlayerController> players, TeamProgression progression, float deltaTime)
        {
            using var sample = PickupMarker.Auto();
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
                Release(drop.Visual);
                switch (drop.Type)
                {
                    case Kind.Experience: progression.AwardExperience(drop.Amount); break;
                    case Kind.Money: target.AddMoney(drop.Amount); break;
                    case Kind.Gold: GlobalProgression.Award(drop.Amount); break;
                }
            }
        }
    }
}
