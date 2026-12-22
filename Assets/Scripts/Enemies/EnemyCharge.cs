using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class EnemyCharge : MonoBehaviour
    {
        private enum Phase { Approach, Warning, Charging, Recovery }

        [SerializeField, Min(0.1f)] private float triggerDistance = 4.1f;
        [SerializeField, Min(0.1f)] private float warningDuration = 0.6f;
        [SerializeField, Min(0.1f)] private float chargeDistance = 5.6f;
        [SerializeField, Min(0.1f)] private float chargeSpeed = 12f;
        [SerializeField, Min(0.1f)] private float recoveryDuration = 0.55f;
        [SerializeField, Min(1)] private int damage = 10;

        private readonly HashSet<PlayerController> chargedPlayers = new HashSet<PlayerController>();
        private Phase phase;
        private Vector2 heading;
        private float phaseEnds;
        private float remaining;
        private SpriteRenderer warning;

        internal bool Advance(PlayerController target, IReadOnlyList<PlayerController> players,
            MapGenerationController map, float radius, float speedMultiplier)
        {
            Vector2 origin = transform.position;
            switch (phase)
            {
                case Phase.Approach:
                    Vector2 offset = (Vector2)target.transform.position - origin;
                    if (offset.sqrMagnitude < 0.0001f || offset.sqrMagnitude > triggerDistance * triggerDistance ||
                        !map.CanMoveStraight(origin, target.transform.position, 0f))
                        return false;

                    heading = offset.normalized;
                    map.TraceTerrain(origin, heading, chargeDistance, radius, out float warningLength);
                    if (warningLength < 0.5f)
                        return false;

                    if (warning == null)
                        warning = SquareVisual.Create(transform, "Charge Warning", Vector2.zero, Vector2.one, Color.white, 0);
                    warning.transform.localPosition = heading * (warningLength * 0.5f);
                    warning.transform.localScale = new Vector3(warningLength, radius * 2f, 1f);
                    warning.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
                    warning.color = new Color(1f, 0.32f, 0.12f, 0.38f);
                    warning.enabled = true;
                    phase = Phase.Warning;
                    phaseEnds = Time.time + warningDuration;
                    return true;
                case Phase.Warning:
                    Color tint = warning.color;
                    tint.a = Mathf.Lerp(0.65f, 0.32f, Mathf.Clamp01((phaseEnds - Time.time) / warningDuration));
                    warning.color = tint;
                    if (Time.time < phaseEnds)
                        return true;
                    warning.enabled = false;
                    chargedPlayers.Clear();
                    remaining = chargeDistance;
                    phase = Phase.Charging;
                    break;
                case Phase.Recovery:
                    if (Time.time < phaseEnds)
                        return true;
                    phase = Phase.Approach;
                    return false;
            }

            float step = Mathf.Min(remaining, chargeSpeed * speedMultiplier * Time.deltaTime);
            Vector2 end = map.MoveDash(origin, heading * step, radius, out bool hitWall);
            transform.position = end;
            Vector2 path = end - origin;
            float reach = radius + PlayerController.CollisionRadius;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight || player.Invulnerable || chargedPlayers.Contains(player))
                    continue;
                Vector2 playerPosition = player.transform.position;
                float t = path.sqrMagnitude > 0.000001f ? Mathf.Clamp01(Vector2.Dot(playerPosition - origin, path) / path.sqrMagnitude) : 0f;
                Vector2 closest = origin + path * t;
                if ((playerPosition - closest).sqrMagnitude <= reach * reach &&
                    map.CanMoveStraight(closest, playerPosition, 0f))
                {
                    chargedPlayers.Add(player);
                    player.TakeDamage(damage);
                }
            }

            remaining -= step;
            if (hitWall || remaining <= 0f)
            {
                phase = Phase.Recovery;
                phaseEnds = Time.time + recoveryDuration;
            }
            return true;
        }

        internal void HideWarning()
        {
            if (warning != null)
                warning.enabled = false;
        }
    }
}
