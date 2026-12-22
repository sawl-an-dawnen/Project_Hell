using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace ProjectHell
{
    public sealed class WeaponCombat : MonoBehaviour
    {
        private MapGenerationController map;
        private LevelConductor conductor;
        private System.Random criticalRandom;
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<SlowField> slowFields = new List<SlowField>();
        private readonly CombatSpatialIndex<EnemyController> enemyIndex = new CombatSpatialIndex<EnemyController>();
        private readonly CombatSpatialIndex<Projectile> projectileIndex = new CombatSpatialIndex<Projectile>();
        private readonly List<EnemyController> shotCandidates = new List<EnemyController>();
        private readonly List<EnemyController> areaCandidates = new List<EnemyController>();
        private readonly List<Projectile> dodgeCandidates = new List<Projectile>();
        private float maxEnemyRadius;
        private float maxProjectileSpeed;
        private const int RetainedProjectiles = 256;
        private readonly Stack<Projectile> projectilePool = new Stack<Projectile>();
        private const int RetainedTraces = 128;
        private readonly Stack<SpriteRenderer> tracePool = new Stack<SpriteRenderer>();
        private readonly List<(SpriteRenderer Visual, float Expires)> activeTraces = new List<(SpriteRenderer, float)>();
        private Transform projectilePoolRoot;
        private static readonly ProfilerMarker ShotMarker = new ProfilerMarker("ProjectHell.Combat.FindShotTarget");
        private static readonly ProfilerMarker DodgeMarker = new ProfilerMarker("ProjectHell.Combat.DodgeSearch");
        private int otherProjectiles;
        internal int ProjectileCount => projectiles.Count + otherProjectiles;
        internal int SlowFieldCount => slowFields.Count;
        internal void RegisterOtherProjectile() => otherProjectiles++;
        internal void RemoveOtherProjectile() => otherProjectiles--;
        internal void RegisterEnemy(EnemyController enemy)
        {
            maxEnemyRadius = Mathf.Max(maxEnemyRadius, enemy.HitRadius);
            enemyIndex.Add(enemy);
        }
        internal void UnregisterEnemy(EnemyController enemy) => enemyIndex.Remove(enemy);
        internal void UpdateEnemyPosition(EnemyController enemy) => enemyIndex.Move(enemy);
        internal void UpdateProjectilePosition(Projectile projectile) => projectileIndex.Move(projectile);
        internal bool Ended => conductor.Ended;
        internal Transform EffectsRoot { get; private set; }

        internal void Initialize(MapGenerationController layout, LevelConductor encounters)
        {
            map = layout;
            conductor = encounters;
            criticalRandom = new System.Random(unchecked(map.Seed + 7919));
            EffectsRoot = new GameObject("Arena Combat Effects").transform;
            EffectsRoot.SetParent(transform, false);
            projectilePoolRoot = new GameObject("Inactive Combat Pool").transform;
            projectilePoolRoot.SetParent(transform, false);
        }

        internal void ClearArenaEffects()
        {
            for (int i = activeTraces.Count - 1; i >= 0; i--)
                ReleaseTrace(activeTraces[i].Visual);
            activeTraces.Clear();
            // Releasing a projectile reparents it, so iterate backwards.
            for (int i = EffectsRoot.childCount - 1; i >= 0; i--)
            {
                Transform effect = EffectsRoot.GetChild(i);
                if (effect.TryGetComponent(out Projectile projectile))
                {
                    ReleaseProjectile(projectile);
                    continue;
                }
                effect.gameObject.SetActive(false);
                Destroy(effect.gameObject);
            }
            projectiles.Clear();
            slowFields.Clear();
        }

        public void Trace(Vector2 origin, Vector2 direction, float range, int damage, Color color, CriticalProfile critical = default)
        {
            direction.Normalize();
            ResolveShot(origin, direction, range, damage, out float distance, critical: critical);
            DrawTrace(origin, origin + direction * distance, color);
        }

        public void LaunchProjectile(Vector2 origin, Vector2 direction, float speed, float range, int damage, Color color,
            float slowMultiplier = 1f, float tracerLength = 0f, Action<Vector2, Vector2> onBurst = null, CriticalProfile critical = default)
        {
            if (Ended || speed <= 0f || range <= 0f || direction.sqrMagnitude <= 0f)
                return;

            Projectile projectile;
            SpriteRenderer visual;
            if (projectilePool.Count > 0)
            {
                projectile = projectilePool.Pop();
                visual = projectile.GetComponent<SpriteRenderer>();
                visual.transform.SetParent(EffectsRoot, false);
                visual.transform.localPosition = origin;
                visual.color = color;
            }
            else
            {
                visual = SquareVisual.Create(EffectsRoot, "Projectile", origin, new Vector2(0.23f, 0.12f), color, 3);
                projectile = visual.gameObject.AddComponent<Projectile>();
            }
            visual.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            projectile.Initialize(this, direction.normalized, speed, range, damage, slowMultiplier, tracerLength, onBurst, critical);
            projectiles.Add(projectile);
            maxProjectileSpeed = Mathf.Max(maxProjectileSpeed, speed);
            projectileIndex.Add(projectile);
            projectile.gameObject.SetActive(true);
        }

        internal void ReleaseProjectile(Projectile projectile)
        {
            if (!projectile.gameObject.activeSelf)
                return;
            RemoveProjectile(projectile);
            projectile.ResetForPool();
            projectile.gameObject.SetActive(false);
            if (projectilePool.Count < RetainedProjectiles)
            {
                projectile.transform.SetParent(projectilePoolRoot, false);
                projectilePool.Push(projectile);
            }
            else
                Destroy(projectile.gameObject);
        }

        internal void RemoveProjectile(Projectile projectile)
        {
            projectiles.Remove(projectile);
            projectileIndex.Remove(projectile);
            if (projectiles.Count == 0)
                maxProjectileSpeed = 0f;
        }

        internal EnemyController NearestEnemy(Vector2 position)
        {
            EnemyController closest = null;
            float distance = float.PositiveInfinity;
            foreach (EnemyController enemy in conductor.Enemies)
            {
                float squared = ((Vector2)enemy.transform.position - position).sqrMagnitude;
                if (!enemy.isActiveAndEnabled || squared >= distance)
                    continue;
                closest = enemy;
                distance = squared;
            }
            return closest;
        }

        // Each hand selects independently from its own pivot and intended shot direction.
        internal Vector2 AutoAim(Vector2 origin, Vector2 heading, float maxAngle, float maxDistance)
        {
            if (maxAngle <= 0f || maxDistance <= 0f || heading.sqrMagnitude < 0.00000001f)
                return heading;
            heading.Normalize();
            float minimumAlignment = Mathf.Cos(maxAngle * Mathf.Deg2Rad);
            float bestDistanceSquared = maxDistance * maxDistance;
            Vector2 bestHeading = heading;
            bool found = false;
            Vector2 pad = Vector2.one * (Mathf.Abs(maxDistance) + 0.0001f);
            var candidates = enemyIndex.Query(origin - pad, origin + pad, areaCandidates, conductor.Enemies);
            for (int i = 0; i < candidates.Count; i++)
            {
                EnemyController enemy = candidates[i];
                if (!enemy.isActiveAndEnabled)
                    continue;

                Vector2 center = enemy.HitBounds.center;
                Vector2 offset = center - origin;
                float distanceSquared = offset.sqrMagnitude;
                if (distanceSquared <= 0.00000001f || distanceSquared > bestDistanceSquared ||
                    (found && distanceSquared == bestDistanceSquared))
                    continue;

                Vector2 direction = offset.normalized;
                float alignment = Vector2.Dot(heading, direction);
                if (alignment < minimumAlignment || !map.CanMoveStraight(origin, center, 0f))
                    continue;

                bestDistanceSquared = distanceSquared;
                bestHeading = direction;
                found = true;
            }

            // Point the arm directly at the nearest visible enemy. The cone bounds the
            // correction; the player-facing direction is never changed by this query.
            return bestHeading;
        }

        internal void LaunchSeekingShot(Vector2 origin, float speed, int damage, Color color, float trailLength, CriticalProfile critical = default)
        {
            EnemyController target = NearestEnemy(origin);
            if (Ended || target == null)
                return;

            var shot = new GameObject("Tracer Round");
            shot.transform.SetParent(EffectsRoot, false);
            shot.transform.position = origin;
            SquareVisual.Create(shot.transform, "Head", Vector2.zero, Vector2.one * 0.17f, color, 3);
            shot.AddComponent<SeekingProjectile>().Initialize(this, map, target, speed, damage, trailLength, color, critical);
        }

        internal void LaunchEnemyProjectile(Vector2 origin, Vector2 direction, float speed, float range, int damage,
            Color color, PlayerController target, float turnSpeed)
        {
            SpriteRenderer shot = SquareVisual.Create(EffectsRoot, "Enemy Projectile", origin, new Vector2(0.33f, 0.17f), color, 3);
            shot.gameObject.AddComponent<EnemyProjectile>().Initialize(this, direction, speed, range, damage,
                target, turnSpeed);
        }

        internal bool ResolveEnemyShot(Vector2 origin, Vector2 heading, float step, int damage, out float traveled)
        {
            const float shotClearance = 0.08f;
            bool wallHit = map.TraceTerrain(origin, heading, step, shotClearance, out traveled);
            PlayerController closest = null;
            var ray = new Ray(origin, heading);
            foreach (PlayerController player in conductor.Players)
            {
                if (!player.CanFight || player.Invulnerable)
                    continue;

                float size = 2f * (PlayerController.CollisionRadius + shotClearance);
                var bounds = new Bounds(player.transform.position, new Vector3(size, size, 1f));
                float hit = 0f;
                if ((!bounds.Contains(origin) && !bounds.IntersectRay(ray, out hit)) ||
                    hit < 0f || hit > traveled || (wallHit && closest == null && hit >= traveled))
                    continue;

                closest = player;
                traveled = hit;
            }

            if (closest != null)
                closest.TakeDamage(damage);
            return wallHit || closest != null;
        }

        internal void LaunchSlowField(Vector2 position, Vector2 heading, float speed, SlowFieldSettings settings, Color color)
        {
            color.a = 0.62f;
            SpriteRenderer marker = SquareVisual.Create(EffectsRoot, "Enemy Slow Field", position,
                Vector2.one * (settings.Radius * 2f), color, -1);
            marker.transform.position = position;
            marker.sprite = CircleSprite.Get();
            SlowField field = marker.gameObject.AddComponent<SlowField>();
            field.Initialize(this, map, heading, speed, settings);
            slowFields.Add(field);
        }

        internal void RemoveSlowField(SlowField field) => slowFields.Remove(field);

        internal float SlowFieldMultiplier(Vector2 position)
        {
            float multiplier = 1f;
            foreach (SlowField field in slowFields)
            {
                Vector2 center = field.transform.position;
                float radius = field.Settings.Radius;
                if (!field.Expired && (center - position).sqrMagnitude <= radius * radius &&
                    map.CanMoveStraight(center, position, 0f))
                    multiplier = Mathf.Min(multiplier, field.Settings.Multiplier);
            }
            return multiplier;
        }

        internal bool TryGetIncomingProjectile(Vector2 position, float radius, float reactionWindow, out Vector2 away)
        {
            using var sample = DodgeMarker.Auto();
            away = Vector2.zero;
            float earliest = reactionWindow;
            float reach = maxProjectileSpeed * reactionWindow + radius + 0.18f;
            var candidates = projectileIndex.Query(position - Vector2.one * reach, position + Vector2.one * reach,
                dodgeCandidates, projectiles);
            for (int i = 0; i < candidates.Count; i++)
            {
                Projectile projectile = candidates[i];
                if (projectile.Speed <= 0f)
                    continue;
                Vector2 origin = projectile.transform.position;
                Vector2 offset = position - origin;
                float along = Vector2.Dot(offset, projectile.Direction);
                float impactTime = along / projectile.Speed;
                if (along < 0f || along > projectile.RemainingRange || impactTime > earliest)
                    continue;
                Vector2 lateral = Vector2.Perpendicular(projectile.Direction);
                float side = Vector2.Dot(offset, lateral);
                if (Mathf.Abs(side) > radius + 0.18f ||
                    map.TraceTerrain(origin, projectile.Direction, along, 0f, out _))
                    continue;

                earliest = impactTime;
                away = side < 0f ? -lateral : lateral;
            }
            return away != Vector2.zero;
        }

        internal bool ResolveShot(Vector2 origin, Vector2 direction, float range, int damage, out float distance,
            float slowMultiplier = 1f, CriticalProfile critical = default)
        {
            EnemyController closest = FindShotTarget(origin, direction, range, out distance, out bool hitWall);
            if (closest != null)
            {
                if (slowMultiplier < 1f)
                    closest.ApplySlow(slowMultiplier, 0.9f);
                DealEnemyDamage(closest, damage, critical);
            }
            return hitWall || closest != null;
        }

        internal Vector2 AimRayEnd(Vector2 origin, Vector2 heading)
        {
            // The arena diagonal reaches past any target from anywhere inside the arena.
            float distanceAcrossArena = 2f * new Vector2(map.HalfWidth, map.HalfHeight).magnitude;
            FindShotTarget(origin, heading, distanceAcrossArena, out float distance, out _);
            return origin + heading * distance;
        }

        internal EnemyController FindShotTarget(Vector2 origin, Vector2 direction, float range, out float distance,
            out bool hitWall)
        {
            using var sample = ShotMarker.Auto();
            hitWall = map.TraceTerrain(origin, direction, range, 0f, out distance);
            var ray = new Ray(origin, direction);
            EnemyController closest = null;
            Vector2 end = origin + (Vector2)ray.direction * distance;
            Vector2 pad = Vector2.one * (maxEnemyRadius + 0.0001f);
            var candidates = enemyIndex.Query(Vector2.Min(origin, end) - pad, Vector2.Max(origin, end) + pad,
                shotCandidates, conductor.Enemies);
            for (int i = 0; i < candidates.Count; i++)
            {
                EnemyController enemy = candidates[i];
                Bounds bounds = enemy.HitBounds;
                float hit = 0f;
                if (!bounds.Contains(origin) && !bounds.IntersectRay(ray, out hit))
                    continue;
                if (hit < 0f || hit > distance || (hitWall && closest == null && hit >= distance))
                    continue;
                distance = hit;
                closest = enemy;
            }

            return closest;
        }

        internal void ChainLightning(Vector2 origin, Vector2 direction, float range, float jumpRadius, int jumps, int damage, Color color, CriticalProfile critical = default)
        {
            EnemyController target = FindShotTarget(origin, direction, range, out float distance, out _);
            DrawTrace(origin, origin + direction * distance, color);
            var hit = new HashSet<EnemyController>();
            for (int jump = 0; target != null; jump++)
            {
                Vector2 position = target.transform.position;
                hit.Add(target);
                DealEnemyDamage(target, damage, critical);
                if (jump >= jumps)
                    break;

                target = null;
                float closest = jumpRadius * jumpRadius;
                Vector2 pad = Vector2.one * (Mathf.Abs(jumpRadius) + 0.0001f);
                var candidates = enemyIndex.Query(position - pad, position + pad, areaCandidates, conductor.Enemies);
                for (int i = 0; i < candidates.Count; i++)
                {
                    EnemyController enemy = candidates[i];
                    Vector2 candidate = enemy.transform.position;
                    float squared = (candidate - position).sqrMagnitude;
                    if (hit.Contains(enemy) || squared > closest || !map.CanMoveStraight(position, candidate, 0f))
                        continue;
                    target = enemy;
                    closest = squared;
                }
                if (target != null)
                    DrawTrace(position, target.transform.position, color);
            }
        }

        internal void DamageArea(Vector2 center, float radius, int damage, CriticalProfile critical = default)
        {
            Vector2 pad = Vector2.one * (Mathf.Abs(radius) + maxEnemyRadius + 0.0001f);
            var candidates = enemyIndex.Query(center - pad, center + pad, areaCandidates, conductor.Enemies);
            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = candidates[i];
                Vector2 position = enemy.transform.position;
                if ((center - (Vector2)enemy.HitBounds.ClosestPoint(center)).sqrMagnitude <= radius * radius &&
                    map.CanMoveStraight(center, position, 0f))
                    DealEnemyDamage(enemy, damage, critical);
            }
        }

        internal void DealEnemyDamage(EnemyController enemy, int damage, CriticalProfile critical)
        {
            if (enemy == null || enemy.Health <= 0 || damage <= 0) return;
            double roll = critical.Chance > 0f ? criticalRandom.NextDouble() : 1d;
            int resolved = critical.Resolve(damage, roll, out bool wasCritical);
            enemy.TakeDamage(resolved, wasCritical);
        }

        internal Vector2 ClearOrbitPosition(Vector2 center, Vector2 direction, float radius)
        {
            map.TraceTerrain(center, direction, radius, 0.08f, out float distance);
            return center + direction * distance;
        }

        private void DrawTrace(Vector2 start, Vector2 end, Color color)
        {
            SpriteRenderer tracer;
            if (tracePool.Count > 0)
            {
                tracer = tracePool.Pop();
                tracer.transform.SetParent(EffectsRoot, false);
                tracer.color = color;
                tracer.gameObject.SetActive(true);
            }
            else
                tracer = SquareVisual.Create(EffectsRoot, "Shot", Vector2.zero, Vector2.one, color, 3);
            SetLine(tracer, start, end, 0.055f);
            activeTraces.Add((tracer, Time.time + 0.075f));
        }

        private void LateUpdate()
        {
            for (int i = activeTraces.Count - 1; i >= 0; i--)
            {
                if (Time.time < activeTraces[i].Expires)
                    continue;
                ReleaseTrace(activeTraces[i].Visual);
                activeTraces.RemoveAt(i);
            }
        }

        private void ReleaseTrace(SpriteRenderer tracer)
        {
            tracer.gameObject.SetActive(false);
            if (tracePool.Count < RetainedTraces)
            {
                tracer.transform.SetParent(projectilePoolRoot, false);
                tracePool.Push(tracer);
            }
            else
                Destroy(tracer.gameObject);
        }

        internal static void SetLine(SpriteRenderer line, Vector2 start, Vector2 end, float width)
        {
            Vector2 direction = end - start;
            line.transform.position = start + direction * 0.5f;
            line.transform.localScale = new Vector2(direction.magnitude, width);
            line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }
}
