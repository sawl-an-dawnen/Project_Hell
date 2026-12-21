using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ProjectHell
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayerCamera : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float closeZoom = 5f;
        [SerializeField, Min(0.5f)] private float playerPadding = 1.5f;
        [SerializeField, Min(0.1f)] private float followSpeed = 4.5f;
        [FormerlySerializedAs("zoomInSpeed")]
        [SerializeField, Min(0.1f)] private float zoomSpeed = 5f;
        [SerializeField, Min(0f)] private float weaponRangeZoomScale = 0.67f;
        [SerializeField, Min(1f)] private float maxWeaponZoom = 10f;

        private Camera view;
        private MapGenerationController map;
        private IReadOnlyList<PlayerController> players;

        internal void Initialize(MapGenerationController arena, IReadOnlyList<PlayerController> roster)
        {
            view = GetComponent<Camera>();
            map = arena;
            players = roster;
            FramePlayers(true);
        }

        private void LateUpdate()
        {
            FramePlayers(false);
        }

        private void FramePlayers(bool immediate)
        {
            if (players == null)
                return;

            Vector2 min = Vector2.one * float.PositiveInfinity;
            Vector2 max = Vector2.one * float.NegativeInfinity;
            float longestRange = 0f;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                Vector2 position = player.transform.position;
                min = Vector2.Min(min, position);
                max = Vector2.Max(max, position);
                for (int hand = 0; hand < 2; hand++)
                    if (player.EquippedWeapon(hand) is IRangedWeapon weapon)
                        longestRange = Mathf.Max(longestRange, weapon.Range);
            }

            if (float.IsPositiveInfinity(min.x))
                return;

            Vector2 center = (min + max) * 0.5f;
            Vector2 halfSpread = (max - min) * 0.5f;
            float aspect = Mathf.Max(0.01f, view.aspect);
            float framingZoom = Mathf.Max(halfSpread.y + playerPadding, (halfSpread.x + playerPadding) / aspect);
            float weaponZoom = Mathf.Min(maxWeaponZoom, longestRange * weaponRangeZoomScale / Mathf.Min(aspect, 1f));
            float targetZoom = Mathf.Max(closeZoom, Mathf.Max(framingZoom, weaponZoom));
            float zoom = immediate
                ? targetZoom
                : Mathf.Max(framingZoom, Mathf.Lerp(view.orthographicSize, targetZoom,
                    1f - Mathf.Exp(-zoomSpeed * Time.deltaTime)));
            view.orthographicSize = zoom;

            Vector2 panLimit = new Vector2(Mathf.Max(0f, map.HalfWidth - zoom * aspect),
                Mathf.Max(0f, map.HalfHeight - zoom));
            Vector2 target = new Vector2(Mathf.Clamp(center.x, -panLimit.x, panLimit.x),
                Mathf.Clamp(center.y, -panLimit.y, panLimit.y));
            Vector2 follow = immediate ? target :
                Vector2.Lerp(transform.position, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
            float x = ClampAxis(follow.x, min.x, max.x, zoom * aspect, map.HalfWidth);
            float y = ClampAxis(follow.y, min.y, max.y, zoom, map.HalfHeight);
            transform.position = new Vector3(x, y, transform.position.z);
        }

        private float ClampAxis(float position, float firstPlayer, float lastPlayer, float viewHalfSize, float arenaHalfSize)
        {
            float margin = viewHalfSize - playerPadding * 0.5f;
            position = Mathf.Clamp(position, lastPlayer - margin, firstPlayer + margin);
            float panLimit = Mathf.Max(0f, arenaHalfSize - viewHalfSize);
            return Mathf.Clamp(position, -panLimit, panLimit);
        }
    }
}
