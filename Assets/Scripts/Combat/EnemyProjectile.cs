using UnityEngine;

namespace ProjectHell
{
    internal sealed class EnemyProjectile : MonoBehaviour
    {
        private WeaponCombat combat;
        private Vector2 heading;
        private float speed;
        private float remaining;
        private int damage;
        private PlayerController target;
        private float turnSpeed;
        public void Initialize(WeaponCombat combat, Vector2 heading, float speed, float range, int damage,
            PlayerController target, float turnSpeed)
        {
            this.combat = combat;
            combat.RegisterOtherProjectile();
            this.heading = heading;
            this.speed = speed;
            remaining = range;
            this.damage = damage;
            this.target = target;
            this.turnSpeed = turnSpeed;
            FaceHeading();
        }

        private void Update()
        {
            if (combat.Ended)
            {
                Destroy(gameObject);
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            Vector2 origin = transform.position;
            if (target != null && target.CanFight)
            {
                Vector2 desired = (Vector2)target.transform.position - origin;
                if (desired.sqrMagnitude > 0.0001f)
                    heading = ProjectileAim.TurnTowards(heading, desired, turnSpeed * deltaTime);
                FaceHeading();
            }

            float step = Mathf.Min(speed * deltaTime, remaining);
            bool hit = combat.ResolveEnemyShot(origin, heading, step, damage, out float traveled);
            transform.position = origin + heading * traveled;
            remaining -= traveled;
            if (hit || remaining <= 0f)
                Destroy(gameObject);
        }

        private void FaceHeading()
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.RemoveOtherProjectile();
                combat = null;
            }
        }
    }
}
