using UnityEngine;

namespace ProjectHell
{
    internal enum FirePattern { Forward, Split30, Split60, FrontBack, Split15 }

    [System.Flags]
    internal enum CardinalAim { None = 0, North = 1, West = 2, South = 4, East = 8 }

    internal static class ProjectileAim
    {
        internal static bool ShouldAutoAim(bool enabled, bool activelyAiming) =>
            enabled && activelyAiming;

        // Mouse displacement and right-stick input both produce a direction, not a distance.
        internal static Vector2 ResolveFacing(Vector2 input, Vector2 previous) =>
            input.sqrMagnitude > 0.0001f ? input.normalized : previous;

        internal static Vector2 ForwardAimPoint(Vector2 position, Vector2 facing,
            float convergenceDistance) => position + facing * convergenceDistance;

        internal static float EffectiveAutoAimAngle(float baseAngle, int permanentRank) =>
            Mathf.Clamp(baseAngle + Mathf.Clamp(permanentRank, 0, 5), 0f, 15f);

        internal static float EffectiveCardinalAutoAimAngle(float baseAngle, int permanentRank) =>
            Mathf.Clamp(baseAngle + Mathf.Clamp(permanentRank, 0, 5), 15f, 60f);

        internal static CardinalAim NearestCardinal(Vector2 heading) =>
            Mathf.Abs(heading.x) >= Mathf.Abs(heading.y)
                ? (heading.x >= 0f ? CardinalAim.East : CardinalAim.West)
                : (heading.y >= 0f ? CardinalAim.North : CardinalAim.South);

        internal static Vector2 CardinalHeading(CardinalAim direction) => direction switch
        {
            CardinalAim.North => Vector2.up,
            CardinalAim.West => Vector2.left,
            CardinalAim.South => Vector2.down,
            _ => Vector2.right
        };

        // Fresh presses win over a held direction; simultaneous presses use W/A/S/D priority.
        // No held keys means the last selected direction stays active.
        internal static CardinalAim SelectCardinal(CardinalAim previous, CardinalAim pressed, CardinalAim held)
        {
            if (pressed == CardinalAim.None && (held == CardinalAim.None || (held & previous) != 0))
                return previous;
            CardinalAim candidates = pressed != CardinalAim.None ? pressed : held;
            if ((candidates & CardinalAim.North) != 0) return CardinalAim.North;
            if ((candidates & CardinalAim.West) != 0) return CardinalAim.West;
            if ((candidates & CardinalAim.South) != 0) return CardinalAim.South;
            return CardinalAim.East;
        }

        internal static bool IsCardinalTurretHand(bool mouseAimsLeft, bool leftHand) => mouseAimsLeft != leftHand;

        // Pattern headings are always relative to user facing, never relative to a previous target.
        internal static FirePattern NextPattern(FirePattern pattern) => pattern switch
        {
            FirePattern.Forward => FirePattern.Split15,
            FirePattern.Split15 => FirePattern.Split30,
            FirePattern.Split30 => FirePattern.Split60,
            FirePattern.Split60 => FirePattern.FrontBack,
            _ => FirePattern.Forward
        };

        internal static bool IsSplit(FirePattern pattern) =>
            pattern == FirePattern.Split15 || pattern == FirePattern.Split30 || pattern == FirePattern.Split60;

        internal static string PatternLabel(FirePattern pattern) => pattern switch
        {
            FirePattern.Split15 => "15\u00B0 Split",
            FirePattern.Split30 => "30° Split",
            FirePattern.Split60 => "60° Split",
            FirePattern.FrontBack => "180° (Front / Back)",
            _ => "Forward"
        };

        internal static Vector2 PatternHeading(Vector2 facing, bool leftHand, FirePattern pattern)
        {
            if (pattern == FirePattern.FrontBack) return leftHand ? -facing : facing;
            float angle = pattern == FirePattern.Split15 ? 15f : pattern == FirePattern.Split30 ? 30f : pattern == FirePattern.Split60 ? 60f : 0f;
            return Quaternion.Euler(0f, 0f, leftHand ? angle : -angle) * facing;
        }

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
