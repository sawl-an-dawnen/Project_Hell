using UnityEngine;

namespace ProjectHell
{
    internal static class ProjectileAim
    {
        internal static float InterceptTime(Vector2 offset, Vector2 velocity, float speed)
        {
            // Solve |offset + velocity * t| = speed * t, taking the first forward intercept.
            float a = velocity.sqrMagnitude - speed * speed;
            float b = 2f * Vector2.Dot(offset, velocity);
            float c = offset.sqrMagnitude;
            if (Mathf.Abs(a) < 0.0001f)
                return b < -0.0001f ? -c / b : 0f;

            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
                return 0f;

            float root = Mathf.Sqrt(discriminant);
            float first = (-b - root) / (2f * a);
            float second = (-b + root) / (2f * a);
            if (first > 0f && second > 0f)
                return Mathf.Min(first, second);
            return Mathf.Max(0f, Mathf.Max(first, second));
        }

        internal static Vector2 TurnTowards(Vector2 heading, Vector2 desired, float maxDegrees)
        {
            float angle = Mathf.Clamp(Vector2.SignedAngle(heading, desired), -maxDegrees, maxDegrees) * Mathf.Deg2Rad;
            return heading * Mathf.Cos(angle) + Vector2.Perpendicular(heading) * Mathf.Sin(angle);
        }
    }
}
