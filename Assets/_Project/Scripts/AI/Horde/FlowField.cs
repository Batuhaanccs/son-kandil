using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// A grid flow field. Built in two steps, both written by hand rather than using NavMesh:
    /// 1) integration field: Dijkstra from the goal cells over the walkable grid (8-neighbour,
    ///    diagonal cost √2, no corner cutting), giving every cell its path cost to the goal;
    /// 2) direction field: every cell points to its cheapest neighbour.
    /// Hundreds of agents then just look up the direction of the cell they stand in, so the
    /// per-agent cost of pathfinding is O(1) no matter how many agents share the goal.
    /// </summary>
    public sealed class FlowField
    {
        public const float Unreachable = float.MaxValue;

        private static readonly Vector2Int[] Neighbours =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)
        };
        private static readonly float Diagonal = Mathf.Sqrt(2f);

        private readonly GridDefinition _grid;
        private readonly float[] _integration;
        private readonly Vector2[] _directions;
        private readonly MinHeap _open;

        public GridDefinition Grid => _grid;
        public int Version { get; private set; }

        public FlowField(GridDefinition grid)
        {
            _grid = grid;
            _integration = new float[grid.CellCount];
            _directions = new Vector2[grid.CellCount];
            _open = new MinHeap(grid.CellCount);
        }

        /// <summary>
        /// Recompute towards the given goal cells. Unwalkable goals are allowed (e.g. the gate itself).
        /// <paramref name="maxCost"/> stops the search early: cells farther than that stay unreachable,
        /// which keeps frequently rebuilt fields (chasing the player) cheap.
        /// </summary>
        public void Build(IReadOnlyList<int> goalCells, float maxCost = float.MaxValue)
        {
            for (int i = 0; i < _integration.Length; i++) _integration[i] = Unreachable;
            _open.Clear();

            foreach (int goal in goalCells)
            {
                if (goal < 0 || goal >= _integration.Length) continue;
                _integration[goal] = 0f;
                _open.Push(goal, 0f);
            }

            // Dijkstra
            while (_open.Count > 0)
            {
                _open.Pop(out int cell, out float cost);
                if (cost > _integration[cell]) continue; // stale heap entry
                if (cost > maxCost) break;               // heap is ordered: everything left is farther

                Vector2Int c = _grid.ToCoord(cell);
                for (int n = 0; n < Neighbours.Length; n++)
                {
                    Vector2Int d = Neighbours[n];
                    Vector2Int nc = c + d;
                    if (!_grid.InBounds(nc)) continue;
                    int ni = _grid.ToIndex(nc);
                    if (!_grid.IsWalkable(ni)) continue;

                    bool diagonal = d.x != 0 && d.y != 0;
                    // No corner cutting: a diagonal step needs both orthogonal cells free.
                    if (diagonal && (!_grid.IsWalkable(_grid.ToIndex(new Vector2Int(c.x + d.x, c.y))) ||
                                     !_grid.IsWalkable(_grid.ToIndex(new Vector2Int(c.x, c.y + d.y)))))
                        continue;

                    float next = cost + (diagonal ? Diagonal : 1f) * _grid.CostMultiplier(ni);
                    if (next < _integration[ni])
                    {
                        _integration[ni] = next;
                        _open.Push(ni, next);
                    }
                }
            }

            BuildDirections(maxCost);
            Version++;
        }

        private void BuildDirections(float maxCost)
        {
            for (int i = 0; i < _directions.Length; i++)
            {
                if (_integration[i] > maxCost) _integration[i] = Unreachable; // tentative frontier values

                _directions[i] = Vector2.zero;
                if (_integration[i] == Unreachable) continue;

                Vector2Int c = _grid.ToCoord(i);
                float best = _integration[i];
                Vector2 bestDir = Vector2.zero;
                for (int n = 0; n < Neighbours.Length; n++)
                {
                    Vector2Int nc = c + Neighbours[n];
                    if (!_grid.InBounds(nc)) continue;
                    int ni = _grid.ToIndex(nc);
                    if (_integration[ni] < best)
                    {
                        best = _integration[ni];
                        bestDir = Neighbours[n];
                    }
                }
                _directions[i] = bestDir.normalized;
            }
        }

        /// <summary>World-space (XZ) direction to follow from this position; zero at the goal or if unreachable.</summary>
        public Vector3 DirectionAt(Vector3 worldPosition)
        {
            int cell = _grid.WorldToIndex(worldPosition);
            if (cell < 0) return Vector3.zero;
            Vector2 d = _directions[cell];
            return new Vector3(d.x, 0f, d.y);
        }

        public float CostAt(Vector3 worldPosition)
        {
            int cell = _grid.WorldToIndex(worldPosition);
            return cell < 0 ? Unreachable : _integration[cell];
        }

        public Vector2 DirectionOfCell(int cell) => _directions[cell];
        public float CostOfCell(int cell) => _integration[cell];

        /// <summary>Binary min-heap of (cell, cost), preallocated; duplicates allowed (lazy deletion).</summary>
        private sealed class MinHeap
        {
            private int[] _cells;
            private float[] _costs;
            public int Count { get; private set; }

            public MinHeap(int capacity)
            {
                _cells = new int[Mathf.Max(16, capacity)];
                _costs = new float[_cells.Length];
            }

            public void Clear() => Count = 0;

            public void Push(int cell, float cost)
            {
                if (Count == _cells.Length)
                {
                    System.Array.Resize(ref _cells, Count * 2);
                    System.Array.Resize(ref _costs, Count * 2);
                }
                int i = Count++;
                _cells[i] = cell;
                _costs[i] = cost;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (_costs[parent] <= _costs[i]) break;
                    Swap(i, parent);
                    i = parent;
                }
            }

            public void Pop(out int cell, out float cost)
            {
                cell = _cells[0];
                cost = _costs[0];
                Count--;
                _cells[0] = _cells[Count];
                _costs[0] = _costs[Count];
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, smallest = i;
                    if (l < Count && _costs[l] < _costs[smallest]) smallest = l;
                    if (r < Count && _costs[r] < _costs[smallest]) smallest = r;
                    if (smallest == i) break;
                    Swap(i, smallest);
                    i = smallest;
                }
            }

            private void Swap(int a, int b)
            {
                (_cells[a], _cells[b]) = (_cells[b], _cells[a]);
                (_costs[a], _costs[b]) = (_costs[b], _costs[a]);
            }
        }
    }
}
