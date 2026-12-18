using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// Bucket grid for neighbour queries (separation). Rebuilt every frame with a counting
    /// linked list (head per cell, next per agent): no allocations, O(n) build, and a query
    /// only touches the 3x3 cells around a position instead of every agent (O(n²) avoided).
    /// </summary>
    public sealed class AgentSpatialHash
    {
        private readonly GridDefinition _grid;
        private readonly int[] _head;
        private int[] _next;
        private Vector3[] _positions;
        private int _count;

        public AgentSpatialHash(GridDefinition grid, int capacity)
        {
            _grid = grid;
            _head = new int[grid.CellCount];
            _next = new int[capacity];
            _positions = new Vector3[capacity];
        }

        public void Clear()
        {
            System.Array.Fill(_head, -1);
            _count = 0;
        }

        /// <summary>Adds a position and returns its id (insertion order).</summary>
        public int Insert(Vector3 position)
        {
            if (_count == _next.Length)
            {
                System.Array.Resize(ref _next, _count * 2);
                System.Array.Resize(ref _positions, _count * 2);
            }
            int id = _count++;
            _positions[id] = position;
            int cell = _grid.WorldToIndex(position);
            if (cell >= 0)
            {
                _next[id] = _head[cell];
                _head[cell] = id;
            }
            else _next[id] = -1;
            return id;
        }

        /// <summary>Sum of push-away vectors from neighbours closer than <paramref name="radius"/>.</summary>
        public Vector3 Separation(int selfId, float radius)
        {
            Vector3 self = _positions[selfId];
            Vector2Int c = _grid.WorldToCoord(self);
            float r2 = radius * radius;
            Vector3 push = Vector3.zero;

            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var nc = new Vector2Int(c.x + dx, c.y + dy);
                if (!_grid.InBounds(nc)) continue;
                for (int other = _head[_grid.ToIndex(nc)]; other != -1; other = _next[other])
                {
                    if (other == selfId) continue;
                    Vector3 away = self - _positions[other];
                    away.y = 0f;
                    float d2 = away.sqrMagnitude;
                    if (d2 >= r2) continue;
                    if (d2 < 1e-6f)
                    {
                        // Exactly overlapping: deterministic nudge so they can separate.
                        away = new Vector3((selfId & 1) == 0 ? 1f : -1f, 0f, (selfId & 2) == 0 ? 1f : -1f);
                        d2 = 1f;
                    }
                    float d = Mathf.Sqrt(d2);
                    push += away / d * (1f - d / radius); // stronger when closer
                }
            }
            return push;
        }
    }
}
