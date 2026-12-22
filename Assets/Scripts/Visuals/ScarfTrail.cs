using UnityEngine;

namespace ProjectHell
{
    internal sealed class ScarfTrail
    {
        private const int SegmentCount = 7;
        private readonly SpriteRenderer[] segments = new SpriteRenderer[SegmentCount];
        private readonly Vector2[] points = new Vector2[SegmentCount + 1];
        private readonly float segmentLength;
        private readonly float attachedWidth;
        private readonly float tipWidth;
        private bool initialized;

        internal ScarfTrail(Transform parent, float length, float attachedWidth, float tipWidth, Color color, int sortingOrder)
        {
            segmentLength = length / SegmentCount;
            this.attachedWidth = attachedWidth;
            this.tipWidth = tipWidth;
            var ribbon = new GameObject("Scarf Trail").transform;
            ribbon.SetParent(parent, false);

            for (int index = 0; index < segments.Length; index++)
                segments[index] = SquareVisual.Create(ribbon, $"Scarf Segment {index + 1}", Vector2.zero,
                    Vector2.one, color, sortingOrder);
        }

        internal void Update(Vector2 anchor, Vector2 facing, Vector2 velocity)
        {
            Vector2 rest = -facing;
            Vector2 trailing = Vector2.Lerp(rest, -velocity.normalized, Mathf.Clamp01(velocity.magnitude / 3f));
            trailing = trailing.sqrMagnitude > 0.001f ? trailing.normalized : rest;
            if (!initialized)
            {
                for (int index = 0; index < points.Length; index++)
                    points[index] = anchor + trailing * (segmentLength * index);
                initialized = true;
            }

            points[0] = anchor;
            float blend = 1f - Mathf.Exp(-13f * Time.deltaTime);
            Vector2 sideways = Vector2.Perpendicular(trailing);
            for (int index = 0; index < segments.Length; index++)
            {
                float fraction = (index + 1f) / segments.Length;
                float flutter = Mathf.Sin(Time.time * 11f - index * 0.62f) * fraction * 0.38f;
                Vector2 preferred = (trailing + sideways * flutter).normalized;
                Vector2 start = points[index];
                Vector2 next = Vector2.Lerp(points[index + 1], start + preferred * segmentLength, blend);
                Vector2 direction = next - start;
                direction = direction.sqrMagnitude > 0.000001f ? direction.normalized : preferred;
                points[index + 1] = start + direction * segmentLength;

                Transform segment = segments[index].transform;
                segment.SetPositionAndRotation(start + direction * (segmentLength * 0.5f),
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
                float width = Mathf.Lerp(attachedWidth, tipWidth, index / (segments.Length - 1f));
                segment.localScale = new Vector3(segmentLength * 1.19f, width, 1f);
            }
        }

        internal void Hide()
        {
            foreach (SpriteRenderer segment in segments)
                segment.enabled = false;
        }

        internal void Reset() => initialized = false;

        internal void Show()
        {
            foreach (SpriteRenderer segment in segments) segment.enabled = true;
            Reset();
        }
    }
}
