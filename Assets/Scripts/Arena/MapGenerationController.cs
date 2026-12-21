using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class MapGenerationController : MonoBehaviour
    {
        private int Width => grid.Width;
        private int Height => grid.Height;
        private Vector2 HalfSize => new Vector2(Width / 2f, Height / 2f);
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
        };

        [SerializeField] private int seed = 42;
        [SerializeField, Range(13, 27)] private int roomWidth = 13;
        [SerializeField, Range(9, 21)] private int roomHeight = 9;
        [SerializeField, Range(0, 12)] private int islandCount = 7;
        [SerializeField] private MonoBehaviour[] hazardPrefabs;

        private readonly List<Rect> walls = new List<Rect>();
        private readonly List<Vector2> spawnPoints = new List<Vector2>();
        private readonly List<(Rect area, ITerrainHazard hazard)> hazards = new List<(Rect, ITerrainHazard)>();
        private readonly Dictionary<Vector2Int, Vector2Int[,]> routes = new Dictionary<Vector2Int, Vector2Int[,]>();
        private Transform layout;
        private ArenaLayout grid;

        public int Seed { get; private set; }
        public float HalfWidth => HalfSize.x;
        public float HalfHeight => HalfSize.y;
        public IReadOnlyList<Vector2> SpawnPoints => spawnPoints;

        public void Generate(int? seedOverride = null)
        {
            Seed = seedOverride ?? seed;
            BuildLayout(ArenaLayout.Generate(Seed, islandCount, roomWidth, roomHeight), "Generated Arena");
            PlaceHazards(new System.Random(unchecked(Seed + 997)));
        }

        internal void GenerateHeavenShop() => BuildLayout(ArenaLayout.HeavenShop(), "Heaven Shop");

        private void BuildLayout(ArenaLayout nextGrid, string label)
        {
            if (layout != null)
            {
                layout.gameObject.SetActive(false);
                Destroy(layout.gameObject);
            }
            layout = new GameObject(label).transform;
            layout.SetParent(transform, false);
            walls.Clear();
            spawnPoints.Clear();
            hazards.Clear();
            routes.Clear();
            grid = nextGrid;
            BuildTerrain();
        }

        public Vector2 PlayerStart(int slot) => new Vector2((slot - 1.5f) * 1.5f, -1f);

        private void BuildTerrain()
        {
            for (int y = 0; y < Height; y++)
            {
                int x = 0;
                while (x < Width)
                {
                    int first = x;
                    bool walkable = grid.IsFloor(x, y);
                    do { x++; } while (x < Width && grid.IsFloor(x, y) == walkable);

                    Vector2 size = new Vector2(x - first, 1f);
                    Vector2 origin = new Vector2(first, y) - HalfSize;
                    if (walkable)
                    {
                        Color color = (y % 2 == 0) ? new Color(0.14f, 0.18f, 0.24f) : new Color(0.13f, 0.17f, 0.23f);
                        SquareVisual.Create(layout, "Floor", origin + size * 0.5f, size, color, -3);
                    }
                    else
                    {
                        walls.Add(new Rect(origin, size));
                    }
                }

                for (x = 1; x < Width - 1; x++)
                    if (grid.IsIsland(x, y))
                        SquareVisual.Create(layout, "Island", CellCenter(new Vector2Int(x, y)), Vector2.one,
                            new Color(0.31f, 0.38f, 0.46f), -2);
            }

            foreach (ArenaLayout.Room room in grid.Rooms)
            {
                if (room.Column == 1 && room.Row == 1)
                    continue;

                for (int x = room.X + 1; x < room.X + room.Width - 1; x += 2)
                    for (int y = room.Y + 1; y < room.Y + room.Height - 1; y += 2)
                        if (grid.IsFloor(x, y))
                            spawnPoints.Add(CellCenter(new Vector2Int(x, y)));
            }
        }

        private void PlaceHazards(System.Random random)
        {
            if (hazardPrefabs == null)
                return;

            foreach (MonoBehaviour prefab in hazardPrefabs)
            {
                if (!(prefab is ITerrainHazard definition))
                    continue;

                Vector2Int size = definition.SizeInCells;
                if (size.x <= 0 || size.y <= 0)
                    continue;

                var candidates = new List<Rect>();
                foreach (ArenaLayout.Room room in grid.Rooms)
                {
                    if (room.Column == 1 && room.Row == 1)
                        continue;

                    for (int x = room.X + 1; x <= room.X + room.Width - size.x - 1; x++)
                        for (int y = room.Y + 1; y <= room.Y + room.Height - size.y - 1; y++)
                            if (CanPlaceHazard(x, y, size))
                                candidates.Add(new Rect(new Vector2(x, y) - HalfSize, size));
                }

                if (candidates.Count == 0)
                    continue;

                Rect area = candidates[random.Next(candidates.Count)];
                MonoBehaviour instance = Instantiate(prefab, area.center, Quaternion.identity, layout);
                var hazard = (ITerrainHazard)instance;
                hazards.Add((area, hazard));
                SquareVisual.Create(layout, prefab.name + " floor", area.center, area.size, hazard.FloorColor, -2);
                spawnPoints.RemoveAll(point => area.Contains(point));
            }
        }

        private bool CanPlaceHazard(int x, int y, Vector2Int size)
        {
            for (int ix = x; ix < x + size.x; ix++)
                for (int iy = y; iy < y + size.y; iy++)
                    if (!grid.IsFloor(ix, iy) || grid.IsCorridor(ix, iy))
                        return false;

            var area = new Rect(new Vector2(x, y) - HalfSize, size);
            foreach (var region in hazards)
                if (region.area.Overlaps(area))
                    return false;

            return true;
        }

        internal Vector2 ApplyHazards(PlayerController player, Vector2 walkingVelocity)
        {
            Vector2 position = player.transform.position;
            foreach (var region in hazards)
                if (region.area.Contains(position))
                    walkingVelocity = region.hazard.Apply(player, walkingVelocity);
            return walkingVelocity;
        }


        public Vector2 Move(Vector2 start, Vector2 displacement, float radius)
        {
            return TerrainCollision.Move(walls, start, displacement, radius, true, out _);
        }

        internal Vector2 MoveDash(Vector2 start, Vector2 displacement, float radius, out bool hitWall)
        {
            return TerrainCollision.Move(walls, start, displacement, radius, false, out hitWall);
        }

        internal bool TraceTerrain(Vector2 origin, Vector2 direction, float distance, float clearance, out float hitDistance)
        {
            // Cover the seams where adjacent wall rows meet, including for point-sized shots.
            bool blocked = TerrainCollision.Sweep(walls, origin, direction * distance,
                Mathf.Max(clearance, 0.00001f), out float time, out _, out _);
            hitDistance = time * distance;
            return blocked;
        }

        internal bool CanMoveStraight(Vector2 origin, Vector2 destination, float radius)
        {
            Vector2 delta = destination - origin;
            float distance = delta.magnitude;
            return distance <= 0.0001f ||
                !TraceTerrain(origin, delta / distance, distance, radius, out _);
        }

        internal Vector2 ReachableDestination(Vector2 requested, Vector2 fallback)
        {
            Vector2Int cell = WorldCell(requested);
            return grid.IsFloor(cell.x, cell.y) ? requested : fallback;
        }

        internal bool TryFindObjectiveCenter(Vector2 player, float halfSize, out Vector2 center)
        {
            for (int distance = 6; distance >= 2; distance--)
                for (int direction = 0; direction < 8; direction++)
                {
                    Vector2 offset = Quaternion.Euler(0f, 0f, direction * 45f) * Vector2.right * distance;
                    Vector2 candidate = CellCenter(WorldCell(player + offset));
                    var area = new Rect(candidate - Vector2.one * halfSize, Vector2.one * (halfSize * 2f));
                    if (!CanMoveStraight(player, candidate, 0.3f) ||
                        walls.Exists(wall => wall.Overlaps(area)) ||
                        hazards.Exists(hazard => hazard.area.Overlaps(area)))
                        continue;

                    center = candidate;
                    return true;
                }

            center = default;
            return false;
        }

        internal List<Vector2> ObjectivePoints(Vector2 origin)
        {
            var points = new List<Vector2>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1 + y % 2; x < Width - 1; x += 2)
                {
                    if (!grid.IsFloor(x, y))
                        continue;
                    Vector2 point = CellCenter(new Vector2Int(x, y));
                    if ((point - origin).sqrMagnitude < 4f || hazards.Exists(hazard => hazard.area.Contains(point)))
                        continue;
                    points.Add(point);
                }
            points.Sort((a, b) => (a - origin).sqrMagnitude.CompareTo((b - origin).sqrMagnitude));
            return points;
        }

        internal Vector2 NextWaypoint(Vector2 origin, Vector2 destination, float radius)
        {
            Vector2Int start = WorldCell(origin);
            Vector2Int goal = WorldCell(destination);
            if (start == goal)
                return CellCenter(start);

            if (!routes.TryGetValue(goal, out Vector2Int[,] route))
            {
                if (routes.Count >= 12)
                    routes.Clear();
                route = BuildRoute(goal);
                routes.Add(goal, route);
            }
            Vector2 center = CellCenter(start);
            Vector2 waypoint = center;
            Vector2Int cell = start;
            for (int lookAhead = 0; lookAhead < 6 && cell != goal; lookAhead++)
            {
                Vector2Int step = route[cell.x, cell.y];
                if (step == Vector2Int.zero)
                    break;
                cell += step;
                Vector2 candidate = CellCenter(cell);
                if (!CanMoveStraight(origin, candidate, radius))
                    break;
                waypoint = candidate;
            }
            return waypoint;
        }

        private Vector2Int[,] BuildRoute(Vector2Int goal)
        {
            var route = new Vector2Int[Width, Height];
            var visited = new bool[Width, Height];
            var queue = new Queue<Vector2Int>();
            visited[goal.x, goal.y] = true;
            queue.Enqueue(goal);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = cell + direction;
                    if (!grid.IsFloor(next.x, next.y) || visited[next.x, next.y])
                        continue;
                    visited[next.x, next.y] = true;
                    route[next.x, next.y] = -direction;
                    queue.Enqueue(next);
                }
            }
            return route;
        }


        private Vector2 CellCenter(Vector2Int cell) => (Vector2)cell - HalfSize + Vector2.one * 0.5f;

        private Vector2Int WorldCell(Vector2 point)
        {
            Vector2 local = point + HalfSize;
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(local.x), 0, Width - 1),
                Mathf.Clamp(Mathf.FloorToInt(local.y), 0, Height - 1));
        }
    }
}
