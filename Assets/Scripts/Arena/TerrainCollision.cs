using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace ProjectHell
{
    internal static class TerrainCollision
    {
        private const float Skin = 0.0001f;
        private const float SimultaneousContact = 0.000001f;
        private static readonly ProfilerMarker SweepMarker = new ProfilerMarker("ProjectHell.Terrain.Sweep");

        internal static Vector2 Move(IReadOnlyList<Rect> walls, Vector2 position, Vector2 displacement,
            float radius, bool slide, out bool collided, int[] rowStarts = null, float bottom = 0f)
        {
            collided = false;
            // In 2D the first impact can leave one sliding axis. A second can stop it.
            for (int pass = 0; pass < 2; pass++)
            {
                if (!Sweep(walls, position, displacement, radius, out float time, out bool blockX, out bool blockY,
                    rowStarts, bottom))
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
            float clearance, out float time, out bool blockX, out bool blockY,
            int[] rowStarts = null, float bottom = 0f)
        {
            using var sample = SweepMarker.Auto();
            time = 1f;
            blockX = blockY = false;
            if (displacement.x == 0f && displacement.y == 0f)
                return false;

            // Walls are horizontal runs of one-cell height, stored in row order.
            // Include boundary rows conservatively; the original narrow phase decides contacts.
            int first = 0, end = walls.Count;
            if (rowStarts != null)
            {
                float y = origin.y + displacement.y;
                int low = Mathf.FloorToInt(Mathf.Min(origin.y, y) - clearance - bottom) - 1;
                int high = Mathf.FloorToInt(Mathf.Max(origin.y, y) + clearance - bottom) + 1;
                int rows = rowStarts.Length - 1;
                first = rowStarts[Mathf.Clamp(low, 0, rows)];
                end = rowStarts[Mathf.Clamp(high + 1, 0, rows)];
            }
            bool hit = false;
            for (int i = first; i < end; i++)
            {
                Rect wall = walls[i];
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
