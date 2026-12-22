#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectHell
{
    // Run from the Editor menu or -executeMethod ProjectHell.PerformanceRegressionChecks.Run.
    // These checks compare candidate filtering with the unfiltered collision implementation.
    public static class PerformanceRegressionChecks
    {
        [MenuItem("Project Hell/Performance/Run regression checks")]
        public static void Run()
        {
            int sweeps = CheckTerrain();
            CheckSpatialIndex();
            CheckPools();
            Debug.Log($"Performance regression checks passed: {sweeps:N0} terrain sweeps and moves, spatial-index lifecycle and ordering, and projectile/pickup reuse.");
        }

        private static int CheckTerrain()
        {
            var random = new System.Random(43812);
            int count = 0;
            for (int seed = 0; seed < 10; seed++)
            {
                ArenaLayout grid = ArenaLayout.Generate(seed, 7, 13 + seed % 3 * 7, 9 + seed % 3 * 6);
                var walls = new List<Rect>();
                var rows = new int[grid.Height + 1];
                var half = new Vector2(grid.Width / 2f, grid.Height / 2f);
                for (int y = 0; y < grid.Height; y++)
                {
                    rows[y] = walls.Count;
                    for (int x = 0; x < grid.Width;)
                    {
                        int first = x;
                        bool floor = grid.IsFloor(x, y);
                        do { x++; } while (x < grid.Width && grid.IsFloor(x, y) == floor);
                        if (!floor)
                            walls.Add(new Rect(new Vector2(first, y) - half, new Vector2(x - first, 1f)));
                    }
                }
                rows[grid.Height] = walls.Count;
                for (int i = 0; i < 2000; i++)
                {
                    Vector2 origin = new Vector2(RandomRange(random, -half.x - 2, half.x + 2),
                        RandomRange(random, -half.y - 2, half.y + 2));
                    if (i % 7 == 0) origin.y = Mathf.Floor(origin.y + half.y) - half.y;
                    float reach = i % 3 == 0 ? 50f : 0.4f;
                    Vector2 step = new Vector2(i % 4 == 0 ? 0f : RandomRange(random, -reach, reach),
                        i % 5 == 0 ? 0f : RandomRange(random, -reach, reach));
                    float radius = i % 3 == 0 ? 0.00001f : RandomRange(random, 0.04f, 0.45f);
                    bool reference = TerrainCollision.Sweep(walls, origin, step, radius, out float t, out bool x, out bool y);
                    bool indexed = TerrainCollision.Sweep(walls, origin, step, radius, out float it, out bool ix, out bool iy,
                        rows, -half.y);
                    if (reference != indexed || t != it || x != ix || y != iy)
                        throw new InvalidOperationException($"Terrain sweep mismatch: seed {seed}, case {i}");
                    bool slide = i % 2 == 0;
                    Vector2 expected = TerrainCollision.Move(walls, origin, step, radius, slide, out bool hit);
                    Vector2 actual = TerrainCollision.Move(walls, origin, step, radius, slide, out bool indexedHit, rows, -half.y);
                    if (!expected.Equals(actual) || hit != indexedHit)
                        throw new InvalidOperationException($"Terrain movement mismatch: seed {seed}, case {i}");
                    count++;
                }
            }
            return count;
        }

        private static float RandomRange(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);

        private static void CheckSpatialIndex()
        {
            var index = new CombatSpatialIndex<SpriteRenderer>();
            var all = new List<SpriteRenderer>();
            var scratch = new List<SpriteRenderer>();
            try
            {
                for (int i = 0; i < 30; i++)
                {
                    var go = new GameObject("Spatial index check");
                    go.transform.position = i < 2 ? new Vector2(-0.1f, -0.1f) : new Vector2(i * 3, 0);
                    SpriteRenderer item = go.AddComponent<SpriteRenderer>();
                    all.Add(item);
                    index.Add(item);
                }
                Vector2 min = new Vector2(-1, -1), max = Vector2.zero;
                var result = index.Query(min, max, scratch, all);
                if (result.Count != 2 || result[0] != all[0] || result[1] != all[1])
                    throw new InvalidOperationException("Initial spatial candidates or order mismatch.");
                all[0].transform.position = new Vector2(100f, 100f);
                index.Move(all[0]);
                result = index.Query(min, max, scratch, all);
                if (result.Count != 1 || result[0] != all[1])
                    throw new InvalidOperationException("Spatial cell movement mismatch.");
                index.Remove(all[1]);
                index.Remove(all[1]);
                result = index.Query(min, max, scratch, all);
                if (result.Count != 0)
                    throw new InvalidOperationException("Spatial removal mismatch.");
                index.Add(all[1]);
                all[0].transform.position = new Vector2(-0.1f, -0.1f);
                index.Move(all[0]);
                result = index.Query(min, max, scratch, all);
                if (result.Count != 2 || result[0] != all[0] || result[1] != all[1])
                    throw new InvalidOperationException("Spatial re-registration mismatch.");
            }
            finally
            {
                foreach (SpriteRenderer item in all)
                    if (item != null)
                        UnityEngine.Object.DestroyImmediate(item.gameObject);
            }
        }

        private static void CheckPools()
        {
            var root = new GameObject("Pool regression checks");
            try
            {
                var combat = root.AddComponent<WeaponCombat>();
                var conductor = root.AddComponent<LevelConductor>();
                var map = root.AddComponent<MapGenerationController>();
                combat.Initialize(map, conductor);
                combat.LaunchProjectile(Vector2.zero, Vector2.right, 10, 6, 2, Color.red, tracerLength: 2f);
                var first = combat.EffectsRoot.GetChild(0).GetComponent<Projectile>();
                if (combat.ProjectileCount != 1 || first.transform.childCount != 1)
                    throw new InvalidOperationException("Projectile initial registration mismatch.");
                combat.ClearArenaEffects();
                if (combat.ProjectileCount != 0 || first.gameObject.activeSelf || combat.EffectsRoot.childCount != 0)
                    throw new InvalidOperationException("Projectile clear mismatch.");
                combat.LaunchProjectile(Vector2.one, Vector2.up, 4, 3, 1, Color.blue);
                var reused = combat.EffectsRoot.GetChild(0).GetComponent<Projectile>();
                if (reused != first || combat.ProjectileCount != 1 || reused.Speed != 4 || reused.RemainingRange != 3 ||
                    reused.Direction != Vector2.up || (Vector2)reused.transform.position != Vector2.one ||
                    reused.GetComponent<SpriteRenderer>().color != Color.blue ||
                    reused.transform.GetChild(0).GetComponent<SpriteRenderer>().enabled)
                    throw new InvalidOperationException("Projectile reuse state mismatch.");
                combat.ClearArenaEffects();

                var pickupsRoot = new GameObject("Pickup regression checks").transform;
                pickupsRoot.SetParent(root.transform, false);
                var pickups = new ExperiencePickups(pickupsRoot, map);
                pickups.Drop(Vector2.zero, 2);
                Transform pickup = pickupsRoot.GetChild(0);
                pickups.Clear();
                if (pickups.Count != 0 || pickup.gameObject.activeSelf)
                    throw new InvalidOperationException("Pickup clear mismatch.");
                pickups.Drop(Vector2.one, 1, ExperiencePickups.Kind.Gold);
                if (pickups.Count != 1 || pickupsRoot.childCount != 1 || !pickup.gameObject.activeSelf ||
                    (Vector2)pickup.position != Vector2.one || pickup.name != "Gold Pickup")
                    throw new InvalidOperationException("Pickup reuse mismatch.");
                pickups.Clear();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
