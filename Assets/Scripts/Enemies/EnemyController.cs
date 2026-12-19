using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField, Min(1)] private int threat = 2;
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField, Min(1)] private int experience = 2;
        [SerializeField, Min(0f)] private float speed = 1.6f;
        [SerializeField, Range(0.15f, 0.45f)] private float radius = 0.29f;
        [SerializeField] private Color color = new Color(0.94f, 0.29f, 0.35f);
        [SerializeField] private MonoBehaviour steering;
        [SerializeField] private EnemyCharge charge;

        private MapGenerationController map;
        private WeaponCombat combat;
        private IReadOnlyList<PlayerController> players;
        private SpriteRenderer body;
        private int health;
        private float slowMultiplier = 1f;
        private float slowUntil;

        public int Threat => threat;
        public int Experience => experience;
        public Bounds HitBounds => body.bounds;
        internal int Health => health;
        internal int MaxHealth => maxHealth;
        public event Action<EnemyController> Defeated;

        internal void Initialize(MapGenerationController layout, IReadOnlyList<PlayerController> roster, WeaponCombat weapons)
        {
            map = layout;
            combat = weapons;
            players = roster;
            health = maxHealth;
            body = SquareVisual.Create(transform, "Body", Vector2.zero, Vector2.one * (radius * 2f), color, 1);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
                return;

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

            body.color = Color.Lerp(body.color, color, 8f * Time.deltaTime);
            float speedMultiplier = Time.time < slowUntil ? slowMultiplier : 1f;
            if (charge != null && charge.Advance(target, players, map, radius, speedMultiplier))
                return;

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
            if (steering is EnemyProjectileAttack attack)
                attack.TryFire(transform.position, target, map, combat);
            if ((targetPosition - (Vector2)transform.position).sqrMagnitude < Mathf.Pow(radius + PlayerController.CollisionRadius, 2) &&
                map.CanMoveStraight(transform.position, targetPosition, 0f))
                target.TakeDamage(1);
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

        public void TakeDamage(int damage)
        {
            if (health <= 0 || damage <= 0)
                return;

            health -= damage;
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
