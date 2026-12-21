using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class WeaponCombat : MonoBehaviour
    {
        private MapGenerationController map;
        private LevelConductor conductor;
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<SlowField> slowFields = new List<SlowField>();
        internal bool Ended => conductor.Ended;
        internal Transform EffectsRoot { get; private set; }

        internal void Initialize(MapGenerationController layout, LevelConductor encounters)
        {
            map = layout;
            conductor = encounters;
            EffectsRoot = new GameObject("Arena Combat Effects").transform;
            EffectsRoot.SetParent(transform, false);
        }

        internal void ClearArenaEffects()
        {
            foreach (Transform effect in EffectsRoot)
            {
                effect.gameObject.SetActive(false);
                Destroy(effect.gameObject);
            }
            projectiles.Clear();
            slowFields.Clear();
        }

        public void Trace(Vector2 origin, Vector2 direction, float range, int damage, Color color)
        {
            direction.Normalize();
            ResolveShot(origin, direction, range, damage, out float distance);
            DrawTrace(origin, origin + direction * distance, color);
        }

        public void LaunchProjectile(Vector2 origin, Vector2 direction, float speed, float range, int damage, Color color,
            float slowMultiplier = 1f, float tracerLength = 0f, Action<Vector2, Vector2> onBurst = null)
        {
            if (Ended || speed <= 0f || range <= 0f || direction.sqrMagnitude <= 0f)
                return;

            SpriteRenderer visual = SquareVisual.Create(EffectsRoot, "Projectile", origin, new Vector2(0.23f, 0.12f), color, 3);
            visual.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            Projectile projectile = visual.gameObject.AddComponent<Projectile>();
            projectile.Initialize(this, direction.normalized, speed, range, damage, slowMultiplier, tracerLength, onBurst);
            projectiles.Add(projectile);
        }

        internal void RemoveProjectile(Projectile projectile) => projectiles.Remove(projectile);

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

        internal Vector2 FindAimAssistPoint(Vector2 origin, Vector2 heading, Vector2 leftOrigin, Vector2 rightOrigin,
            float halfWidth, float maxDistance)
        {
            Vector2 aimPoint = origin + heading * maxDistance;
            Vector2 lateral = Vector2.Perpendicular(heading);
            float closestDepth = maxDistance;
            foreach (EnemyController enemy in conductor.Enemies)
            {
                if (!enemy.isActiveAndEnabled)
                    continue;

                Vector2 target = enemy.HitBounds.center;
                Vector2 offset = target - origin;
                float depth = Vector2.Dot(offset, heading);
                if (depth <= 0f || depth >= closestDepth || Mathf.Abs(Vector2.Dot(offset, lateral)) > halfWidth)
                    continue;
                if (!map.CanMoveStraight(leftOrigin, target, 0f) || !map.CanMoveStraight(rightOrigin, target, 0f))
                    continue;

                closestDepth = depth;
                aimPoint = target;
            }
            return aimPoint;
        }

        internal Vector2 AssistTurretAim(Vector2 origin, Vector2 heading, float maxAngle, float maxDistance)
        {
            float bestAlignment = Mathf.Cos(maxAngle * Mathf.Deg2Rad);
            float maxDistanceSquared = maxDistance * maxDistance;
            Vector2 bestHeading = heading;
            foreach (EnemyController enemy in conductor.Enemies)
            {
                if (!enemy.isActiveAndEnabled)
                    continue;

                Vector2 center = enemy.HitBounds.center;
                Vector2 offset = center - origin;
                if (offset.sqrMagnitude <= 0.00000001f || offset.sqrMagnitude > maxDistanceSquared)
                    continue;

                Vector2 direction = offset.normalized;
                float alignment = Vector2.Dot(heading, direction);
                if (alignment <= bestAlignment || !map.CanMoveStraight(origin, center, 0f))
                    continue;

                bestAlignment = alignment;
                bestHeading = direction;
            }

            return Vector2.Lerp(heading, bestHeading, 0.5f).normalized;
        }

        internal void LaunchSeekingShot(Vector2 origin, float speed, int damage, Color color, float trailLength)
        {
            EnemyController target = NearestEnemy(origin);
            if (Ended || target == null)
                return;

            var shot = new GameObject("Tracer Round");
            shot.transform.SetParent(EffectsRoot, false);
            shot.transform.position = origin;
            SquareVisual.Create(shot.transform, "Head", Vector2.zero, Vector2.one * 0.17f, color, 3);
            shot.AddComponent<SeekingProjectile>().Initialize(this, map, target, speed, damage, trailLength, color);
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
            away = Vector2.zero;
            float earliest = reactionWindow;
            foreach (Projectile projectile in projectiles)
            {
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
            float slowMultiplier = 1f)
        {
            EnemyController closest = FindShotTarget(origin, direction, range, out distance, out bool hitWall);
            if (closest != null)
            {
                if (slowMultiplier < 1f)
                    closest.ApplySlow(slowMultiplier, 0.9f);
                closest.TakeDamage(damage);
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
            hitWall = map.TraceTerrain(origin, direction, range, 0f, out distance);
            var ray = new Ray(origin, direction);
            EnemyController closest = null;
            foreach (EnemyController enemy in conductor.Enemies)
            {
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

        internal void ChainLightning(Vector2 origin, Vector2 direction, float range, float jumpRadius, int jumps, int damage, Color color)
        {
            EnemyController target = FindShotTarget(origin, direction, range, out float distance, out _);
            DrawTrace(origin, origin + direction * distance, color);
            var hit = new HashSet<EnemyController>();
            for (int jump = 0; target != null; jump++)
            {
                Vector2 position = target.transform.position;
                hit.Add(target);
                target.TakeDamage(damage);
                if (jump >= jumps)
                    break;

                target = null;
                float closest = jumpRadius * jumpRadius;
                foreach (EnemyController enemy in conductor.Enemies)
                {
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

        internal void DamageArea(Vector2 center, float radius, int damage)
        {
            for (int i = conductor.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = conductor.Enemies[i];
                Vector2 position = enemy.transform.position;
                if ((center - (Vector2)enemy.HitBounds.ClosestPoint(center)).sqrMagnitude <= radius * radius &&
                    map.CanMoveStraight(center, position, 0f))
                    enemy.TakeDamage(damage);
            }
        }

        internal Vector2 ClearOrbitPosition(Vector2 center, Vector2 direction, float radius)
        {
            map.TraceTerrain(center, direction, radius, 0.08f, out float distance);
            return center + direction * distance;
        }

        private void DrawTrace(Vector2 start, Vector2 end, Color color)
        {
            SpriteRenderer tracer = SquareVisual.Create(EffectsRoot, "Shot", Vector2.zero, Vector2.one, color, 3);
            SetLine(tracer, start, end, 0.055f);
            Destroy(tracer.gameObject, 0.075f);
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
