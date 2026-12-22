using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace ProjectHell
{
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField, Min(1)] private int threat = 2;
        [SerializeField, Min(1)] private int maxHealth = 30;
        [SerializeField, Min(0)] private int contactDamage = 10;
        [SerializeField, Min(1)] private int experience = 2;
        [SerializeField, Range(0f, 1f)] private float experienceDropRate = 1f;
        [SerializeField, Range(0f, 1f)] private float moneyDropRate = 0.65f;
        [SerializeField, Range(0f, 1f)] private float goldDropRate = 0.08f;
        [SerializeField, Range(0f, 1f)] private float weaponDropRate = 0.04f;
        [SerializeField, Min(0f)] private float speed = 1.6f;
        [SerializeField, Range(0.15f, 0.45f)] private float radius = 0.29f;
        [SerializeField] private Color color = new Color(0.94f, 0.29f, 0.35f);
        [SerializeField] private MonoBehaviour steering;
        [SerializeField] private EnemyCharge charge;
        [SerializeField] private SpriteRenderer bodyVisual;

        private MapGenerationController map;
        private WeaponCombat combat;
        private IReadOnlyList<PlayerController> players;
        private SpriteRenderer body;
        private Color bodyTint;
        private Quaternion bodyPose;
        private Vector3 bodyOffset;
        private int health;
        private bool stationaryTestTarget;
        internal event Action<int, bool> TestDamageApplied;
        internal void SetStationaryTestTarget(bool stationary) => stationaryTestTarget = stationary;
        private float slowMultiplier = 1f;
        private float slowUntil;
        private static readonly ProfilerMarker EnemyMarker = new ProfilerMarker("ProjectHell.Enemy.Update");

        public int Threat => threat;
        public int Experience => experience;
        internal float ExperienceDropRate => experienceDropRate;
        internal float MoneyDropRate => moneyDropRate;
        internal float GoldDropRate => goldDropRate;
        internal float WeaponDropRate => weaponDropRate;
        public Bounds HitBounds => new Bounds(transform.position, new Vector3(radius * 2f, radius * 2f, 0f));
        internal float HitRadius => radius;
        internal int Health => health;
        internal int MaxHealth => maxHealth;
        public event Action<EnemyController> Defeated;

        internal void Initialize(MapGenerationController layout, IReadOnlyList<PlayerController> roster, WeaponCombat weapons)
        {
            map = layout;
            combat = weapons;
            players = roster;
            health = maxHealth;
            body = bodyVisual != null && bodyVisual.sprite != null ? bodyVisual :
                SquareVisual.Create(transform, "Body", Vector2.zero, Vector2.one * (radius * 2f), color, 1);
            bodyTint = body.color;
            bodyPose = Quaternion.Inverse(transform.rotation) * body.transform.rotation;
            bodyOffset = transform.InverseTransformPoint(body.transform.position);
        }

        private void Update()
        {
            using var sample = EnemyMarker.Auto();
            if (Time.deltaTime <= 0f)
                return;

            if (stationaryTestTarget)
            {
                body.color = Color.Lerp(body.color, bodyTint, 8f * Time.deltaTime);
                return;
            }

            PlayerController target = null;
            float closest = float.PositiveInfinity;
            Vector2 position = transform.position;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                float distance = ((Vector2)player.transform.position - position).sqrMagnitude;
                if (distance < closest)
                {
                    closest = distance;
                    target = player;
                }
            }

            if (target == null)
                return;

            body.color = Color.Lerp(body.color, bodyTint, 8f * Time.deltaTime);
            float speedMultiplier = Time.time < slowUntil ? slowMultiplier : 1f;
            if (charge != null && charge.Advance(target, players, map, radius, speedMultiplier))
            {
                combat.UpdateEnemyPosition(this);
                FaceMovement(position);
                return;
            }

            Vector2 targetPosition = target.transform.position;
            Vector2 destination = steering is IEnemySteering behavior
                ? map.ReachableDestination(behavior.GetDestination(position, target, map, combat, radius), targetPosition)
                : targetPosition;
            Vector2 waypoint = map.CanMoveStraight(position, destination, radius)
                ? destination
                : map.NextWaypoint(position, destination, radius);
            if (steering is ProjectileDodgeSteering dodger)
                speedMultiplier *= dodger.SpeedMultiplier;
            Vector2 step = Vector2.ClampMagnitude(waypoint - position, speed * speedMultiplier * Time.deltaTime);
            transform.position = map.Move(position, step, radius);
            combat.UpdateEnemyPosition(this);
            FaceMovement(position);
            if (steering is EnemyProjectileAttack attack)
                attack.TryFire(transform.position, target, map, combat);
            if ((targetPosition - (Vector2)transform.position).sqrMagnitude < Mathf.Pow(radius + PlayerController.CollisionRadius, 2) &&
                map.CanMoveStraight(transform.position, targetPosition, 0f))
                target.TakeDamage(contactDamage);
        }

        private void FaceMovement(Vector2 previousPosition)
        {
            Vector2 movement = (Vector2)transform.position - previousPosition;
            if (movement.sqrMagnitude < 0.00000001f)
                return;

            Vector3 local = transform.InverseTransformDirection(movement);
            Quaternion heading = Quaternion.Euler(0f, 0f, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
            body.transform.SetPositionAndRotation(transform.TransformPoint(heading * bodyOffset),
                transform.rotation * heading * bodyPose);
        }

        private void OnDisable()
        {
            if (charge != null)
                charge.HideWarning();
        }

        internal void ApplySlow(float multiplier, float duration)
        {
            if (Time.time >= slowUntil || multiplier <= slowMultiplier)
            {
                slowMultiplier = multiplier;
                slowUntil = Time.time + duration;
            }
        }

        public void TakeDamage(int damage, bool critical = false)
        {
            if (health <= 0 || damage <= 0)
                return;

            int applied = Mathf.Min(health, damage);
            health -= applied;
            TestDamageApplied?.Invoke(applied, critical);
            body.color = Color.white;
            if (health <= 0)
            {
                Defeated?.Invoke(this);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
