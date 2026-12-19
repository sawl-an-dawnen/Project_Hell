using UnityEngine;

namespace ProjectHell
{
    internal readonly struct SlowFieldSettings
    {
        public float Radius { get; }
        public float Duration { get; }
        public float Multiplier { get; }

        public SlowFieldSettings(float radius, float duration, float multiplier)
        {
            Radius = radius;
            Duration = duration;
            Multiplier = multiplier;
        }
    }

    internal sealed class SlowField : MonoBehaviour
    {
        private WeaponCombat combat;
        private MapGenerationController map;
        private Vector2 heading;
        private float speed;
        private float expiresAt;

        internal SlowFieldSettings Settings { get; private set; }
        internal bool Expired => Time.time >= expiresAt;

        internal void Initialize(WeaponCombat owner, MapGenerationController arena, Vector2 direction,
            float movementSpeed, SlowFieldSettings settings)
        {
            combat = owner;
            map = arena;
            heading = direction;
            speed = movementSpeed;
            Settings = settings;
            expiresAt = Time.time + settings.Duration;
        }

        private void Update()
        {
            if (Expired || combat.Ended)
            {
                Destroy(gameObject);
                return;
            }

            float step = speed * Time.deltaTime;
            if (step <= 0f)
                return;

            Vector2 origin = transform.position;
            if (map.TraceTerrain(origin, heading, step, 0.08f, out float distance))
            {
                // Remove it immediately from the active slow zones when its center reaches a wall.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            transform.position = origin + heading * distance;
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.RemoveSlowField(this);
        }
    }
}
