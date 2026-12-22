using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class BonusObjectives
    {
        private enum Kind { None, Crystals, Runner, Hunt }
        private const int CrystalCount = 30;
        private const float RunnerRadius = 0.29f;
        private static readonly Color CrystalColor = new Color(0.31f, 0.86f, 1f);
        private static readonly Color RunnerColor = new Color(1f, 0.46f, 0.78f);
        private static readonly Color HuntColor = new Color(1f, 0.55f, 0.34f);

        private readonly Transform parent;
        private readonly MapGenerationController map;
        private readonly IReadOnlyList<PlayerController> players;
        private readonly IReadOnlyList<EnemyController> enemies;
        private readonly TeamProgression progression;
        private readonly System.Func<bool> rewardWeapon;
        private readonly List<SpriteRenderer> crystals = new List<SpriteRenderer>();
        private SpriteRenderer runner;
        private List<Vector2> runnerPoints;
        private Vector2 routeTarget;
        private float nextRoute;
        private float startedAt;
        private float deadline;
        private float now;
        private float nextObjective = 14f;
        private int rotation;
        private int collected;
        private int required;
        private Kind kind;

        public BonusObjectives(Transform parent, MapGenerationController map, IReadOnlyList<PlayerController> players,
            IReadOnlyList<EnemyController> enemies, TeamProgression progression, System.Func<bool> rewardWeapon = null)
        {
            this.parent = parent;
            this.map = map;
            this.players = players;
            this.enemies = enemies;
            this.progression = progression;
            this.rewardWeapon = rewardWeapon;
        }

        public string Status { get; private set; } = "";
        public ObjectiveMarker? Target { get; private set; }

        internal void ResetForArena(float elapsed)
        {
            now = elapsed;
            Finish(false);
            Status = "";
            nextObjective = elapsed + 14f;
        }

        public void Update(float elapsed, int living, float deltaTime)
        {
            now = elapsed;
            if (kind == Kind.None && now >= nextObjective)
                Begin(living);
            if (kind == Kind.None)
                return;
            if (now >= deadline)
            {
                Finish(false);
                return;
            }

            switch (kind)
            {
                case Kind.Crystals:
                    UpdateCrystals();
                    break;
                case Kind.Runner:
                    UpdateRunner(deltaTime);
                    break;
                case Kind.Hunt:
                    UpdateHunt();
                    break;
            }
        }

        public void EnemyDefeated(EnemyController enemy)
        {
            if (kind != Kind.Hunt)
                return;
            if (Target.HasValue && Target.Value.Position == (Vector2)enemy.transform.position)
                Target = null;
            if (--required == 0)
                Finish(true);
        }

        private void Begin(int living)
        {
            PlayerController anchor = null;
            foreach (PlayerController player in players)
                if (player.CanFight)
                {
                    anchor = player;
                    break;
                }
            if (anchor == null)
                return;

            Vector2 origin = anchor.transform.position;
            startedAt = now;
            switch (rotation++ % 3)
            {
                case 0:
                    kind = Kind.Crystals;
                    deadline = now + 34f;
                    List<Vector2> points = map.ObjectivePoints(origin);
                    required = Mathf.Min(CrystalCount, points.Count);
                    collected = 0;
                    if (required == 0)
                    {
                        Finish(false);
                        return;
                    }
                    for (int i = 0; i < required; i++)
                    {
                        SpriteRenderer crystal = SquareVisual.Create(parent, "Objective Crystal", Vector2.zero,
                            Vector2.one * 0.31f, CrystalColor, 2);
                        crystal.transform.position = points[i];
                        crystal.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                        crystals.Add(crystal);
                    }
                    break;
                case 1:
                    kind = Kind.Runner;
                    deadline = now + 27f;
                    runnerPoints = map.ObjectivePoints(origin);
                    if (runnerPoints.Count == 0)
                    {
                        Finish(false);
                        return;
                    }
                    int start = runnerPoints.FindIndex(point => (point - origin).sqrMagnitude >= 25f);
                    Vector2 initial = runnerPoints[start >= 0 ? start : runnerPoints.Count - 1];
                    runner = SquareVisual.Create(parent, "Runner", Vector2.zero, new Vector2(0.7f, 0.54f), RunnerColor, 2);
                    runner.transform.position = initial;
                    routeTarget = initial;
                    nextRoute = now;
                    break;
                default:
                    kind = Kind.Hunt;
                    required = 3 + living;
                    deadline = now + 15f;
                    break;
            }
        }

        private void UpdateCrystals()
        {
            Vector2? nearest = null;
            float closest = float.PositiveInfinity;
            for (int i = crystals.Count - 1; i >= 0; i--)
            {
                Vector2 position = crystals[i].transform.position;
                PlayerController player = ClosestPlayer(position, out float distance);
                if (player != null && distance <= 1.21f && map.CanMoveStraight(position, player.transform.position, 0f))
                {
                    Hide(crystals[i]);
                    crystals.RemoveAt(i);
                    collected++;
                }
                else if (distance < closest)
                {
                    closest = distance;
                    nearest = position;
                }
            }

            if (collected >= required)
            {
                Finish(true);
                return;
            }

            Target = nearest.HasValue ? new ObjectiveMarker(nearest.Value, "Crystal", CrystalColor) : (ObjectiveMarker?)null;
            Status = $"Collect crystals {collected}/{required}  |  {SecondsLeft}s  |  +12 XP";
        }

        private void UpdateRunner(float deltaTime)
        {
            Vector2 position = runner.transform.position;
            PlayerController pursuer = ClosestPlayer(position, out float distance);
            if (pursuer == null)
                return;
            Vector2 playerPosition = pursuer.transform.position;
            if (distance <= 0.85f * 0.85f && map.CanMoveStraight(position, playerPosition, 0f))
            {
                Finish(true);
                return;
            }

            if (now >= nextRoute || (position - routeTarget).sqrMagnitude < 0.16f)
            {
                ChooseRunnerRoute(position, playerPosition);
                nextRoute = now + 0.45f;
            }

            Vector2 waypoint = map.CanMoveStraight(position, routeTarget, RunnerRadius) ? routeTarget :
                map.NextWaypoint(position, routeTarget, RunnerRadius);
            bool sprinting = (now - startedAt) % 2.2f < 1.25f;
            float speed = sprinting ? 8.2f : 2.4f;
            runner.transform.position = map.Move(position, Vector2.ClampMagnitude(waypoint - position, speed * deltaTime), RunnerRadius);
            runner.color = sprinting ? RunnerColor : new Color(1f, 0.68f, 0.85f);
            Target = new ObjectiveMarker(runner.transform.position, "Runner", RunnerColor);
            Status = $"Catch the runner  |  {SecondsLeft}s  |  +12 XP";
        }

        private void ChooseRunnerRoute(Vector2 position, Vector2 pursuer)
        {
            routeTarget = position;
            float bestScore = (position - pursuer).magnitude;
            foreach (Vector2 point in runnerPoints)
            {
                float travel = (point - position).sqrMagnitude;
                if (travel < 1f || travel > 64f)
                    continue;

                float score = (point - pursuer).magnitude - Mathf.Sqrt(travel) * 0.24f;
                if (score <= bestScore)
                    continue;
                bestScore = score;
                routeTarget = point;
            }
        }

        private void UpdateHunt()
        {
            float closest = float.PositiveInfinity;
            Target = null;
            foreach (EnemyController enemy in enemies)
            {
                Vector2 position = enemy.transform.position;
                ClosestPlayer(position, out float distance);
                if (distance >= closest)
                    continue;
                closest = distance;
                Target = new ObjectiveMarker(position, "Enemy", HuntColor);
            }
            Status = $"Defeat {required} enemies  |  {SecondsLeft}s  |  +8 XP";
        }

        private int SecondsLeft => Mathf.CeilToInt(Mathf.Max(0f, deadline - now));

        private PlayerController ClosestPlayer(Vector2 position, out float distance)
        {
            distance = float.PositiveInfinity;
            PlayerController closest = null;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                float squared = ((Vector2)player.transform.position - position).sqrMagnitude;
                if (squared >= distance)
                    continue;
                distance = squared;
                closest = player;
            }
            return closest;
        }

        private void Finish(bool success)
        {
            int reward = kind == Kind.Hunt ? 8 : 12;
            foreach (SpriteRenderer crystal in crystals)
                Hide(crystal);
            crystals.Clear();
            if (runner != null)
                Hide(runner);
            runner = null;
            runnerPoints = null;
            kind = Kind.None;
            Target = null;
            nextObjective = now + 8f;
            bool weaponGranted = false;
            if (success)
            {
                progression.AwardExperience(reward);
                weaponGranted = rewardWeapon?.Invoke() == true;
            }
            Status = success ? $"Objective complete  |  +{reward} XP" + (weaponGranted ? " + weapon" : "") : "Bonus objective expired";
        }

        private static void Hide(SpriteRenderer visual)
        {
            visual.enabled = false;
            Object.Destroy(visual.gameObject);
        }
    }
}
