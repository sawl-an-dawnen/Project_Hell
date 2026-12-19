using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal static class TerrainCollision
    {
        private const float Skin = 0.0001f;
        private const float SimultaneousContact = 0.000001f;

        internal static Vector2 Move(IReadOnlyList<Rect> walls, Vector2 position, Vector2 displacement,
            float radius, bool slide, out bool collided)
        {
            collided = false;
            // In 2D the first impact can leave one sliding axis. A second can stop it.
            for (int pass = 0; pass < 2; pass++)
            {
                if (!Sweep(walls, position, displacement, radius, out float time, out bool blockX, out bool blockY))
                    return position + displacement;

                collided = true;
                float safeTime = Mathf.Max(0f, time - Skin / displacement.magnitude);
                position += displacement * safeTime;
                if (!slide)
                    return position;

                displacement *= 1f - safeTime;
                if (blockX)
                    displacement.x = 0f;
                if (blockY)
                    displacement.y = 0f;
            }

            return position;
        }

        internal static bool Sweep(IReadOnlyList<Rect> walls, Vector2 origin, Vector2 displacement,
            float clearance, out float time, out bool blockX, out bool blockY)
        {
            time = 1f;
            blockX = blockY = false;
            if (displacement.x == 0f && displacement.y == 0f)
                return false;

            bool hit = false;
            foreach (Rect wall in walls)
            {
                if (!AxisInterval(origin.x, displacement.x, wall.xMin - clearance, wall.xMax + clearance,
                        out float enterX, out float exitX) ||
                    !AxisInterval(origin.y, displacement.y, wall.yMin - clearance, wall.yMax + clearance,
                        out float enterY, out float exitY))
                    continue;

                float enter = Mathf.Max(enterX, enterY);
                float exit = Mathf.Min(exitX, exitY);
                if (exit <= Mathf.Max(0f, enter) || enter > 1f)
                    continue;

                float contact = Mathf.Max(0f, enter);
                if (contact > time + SimultaneousContact)
                    continue;

                if (!hit || contact < time - SimultaneousContact)
                    blockX = blockY = false;

                time = Mathf.Min(time, contact);
                blockX |= enterX >= enter - SimultaneousContact;
                blockY |= enterY >= enter - SimultaneousContact;
                hit = true;
            }

            return hit;
        }

        private static bool AxisInterval(float position, float displacement, float min, float max,
            out float enter, out float exit)
        {
            if (displacement == 0f)
            {
                enter = float.NegativeInfinity;
                exit = float.PositiveInfinity;
                return position > min && position < max;
            }

            float first = (min - position) / displacement;
            float second = (max - position) / displacement;
            enter = Mathf.Min(first, second);
            exit = Mathf.Max(first, second);
            return true;
        }
    }
}
