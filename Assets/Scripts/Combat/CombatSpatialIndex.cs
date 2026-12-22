using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    // Broad phase only. Store centers in one cell, expand queries by the largest hit extent,
    // and keep insertion order for exact-hit tie breaking in the original narrow phase.
    internal sealed class CombatSpatialIndex<T> where T : Component
    {
        private const float CellSize = 2f;
        private readonly Dictionary<Vector2Int, List<T>> cells = new Dictionary<Vector2Int, List<T>>();
        private readonly Dictionary<T, Vector2Int> locations = new Dictionary<T, Vector2Int>();
        private readonly Dictionary<T, long> order = new Dictionary<T, long>();
        private readonly Stack<List<T>> freeBuckets = new Stack<List<T>>();
        private readonly System.Comparison<T> compare;
        private long nextOrder;

        internal CombatSpatialIndex() => compare = (a, b) => order[a].CompareTo(order[b]);

        private static Vector2Int Cell(Vector2 position) => new Vector2Int(
            Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.y / CellSize));

        internal void Add(T item)
        {
            order.Add(item, nextOrder++);
            Insert(item, Cell(item.transform.position));
        }

        internal void Move(T item)
        {
            if (!locations.TryGetValue(item, out Vector2Int oldCell))
                return;
            Vector2Int cell = Cell(item.transform.position);
            if (cell == oldCell)
                return;
            RemoveFromCell(item, oldCell);
            Insert(item, cell);
        }

        internal void Remove(T item)
        {
            if (!locations.TryGetValue(item, out Vector2Int cell))
                return;
            RemoveFromCell(item, cell);
            locations.Remove(item);
            order.Remove(item);
        }

        private void Insert(T item, Vector2Int cell)
        {
            if (!cells.TryGetValue(cell, out List<T> bucket))
            {
                bucket = freeBuckets.Count > 0 ? freeBuckets.Pop() : new List<T>();
                cells.Add(cell, bucket);
            }
            bucket.Add(item);
            locations[item] = cell;
        }

        private void RemoveFromCell(T item, Vector2Int cell)
        {
            List<T> bucket = cells[cell];
            bucket.Remove(item);
            if (bucket.Count == 0)
            {
                cells.Remove(cell);
                freeBuckets.Push(bucket);
            }
        }

        internal IReadOnlyList<T> Query(Vector2 min, Vector2 max, List<T> results, IReadOnlyList<T> all)
        {
            results.Clear();
            Vector2Int first = Cell(min), last = Cell(max);
            // When a ray/radius spans more cells than there are entities, a scan is cheaper.
            long area = ((long)last.x - first.x + 1) * ((long)last.y - first.y + 1);
            if (area >= locations.Count)
                return all;
            for (int x = first.x; x <= last.x; x++)
                for (int y = first.y; y <= last.y; y++)
                    if (cells.TryGetValue(new Vector2Int(x, y), out List<T> bucket))
                        results.AddRange(bucket);
            if (results.Count > 1)
                results.Sort(compare);
            return results;
        }
    }
}
