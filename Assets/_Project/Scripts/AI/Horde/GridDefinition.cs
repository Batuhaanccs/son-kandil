using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// The walkable grid shared by every flow field: bounds, cell size, and per-cell walkability
    /// and cost, sampled once from level colliders. Changing a cell (gate destroyed, barricade
    /// built) marks the grid dirty so flow fields can be rebuilt.
    /// </summary>
    public sealed class GridDefinition
    {
        public readonly Vector3 Origin;   // world position of cell (0,0)'s min corner
        public readonly float CellSize;
        public readonly int Width;
        public readonly int Height;

        private readonly bool[] _walkable;
        private readonly float[] _cost;

        public int CellCount => Width * Height;
        public int Revision { get; private set; }

        public GridDefinition(Vector3 origin, float cellSize, int width, int height)
        {
            Origin = origin;
            CellSize = cellSize;
            Width = width;
            Height = height;
            _walkable = new bool[width * height];
            _cost = new float[width * height];
            for (int i = 0; i < _cost.Length; i++) { _walkable[i] = true; _cost[i] = 1f; }
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;
        public int ToIndex(Vector2Int c) => c.y * Width + c.x;
        public Vector2Int ToCoord(int index) => new(index % Width, index / Width);

        public Vector2Int WorldToCoord(Vector3 world) => new(
            Mathf.FloorToInt((world.x - Origin.x) / CellSize),
            Mathf.FloorToInt((world.z - Origin.z) / CellSize));

        public int WorldToIndex(Vector3 world)
        {
            Vector2Int c = WorldToCoord(world);
            return InBounds(c) ? ToIndex(c) : -1;
        }

        public Vector3 CellCenter(int index)
        {
            Vector2Int c = ToCoord(index);
            return new Vector3(Origin.x + (c.x + 0.5f) * CellSize, Origin.y, Origin.z + (c.y + 0.5f) * CellSize);
        }

        public bool IsWalkable(int index) => _walkable[index];
        public float CostMultiplier(int index) => _cost[index];

        public void SetCell(int index, bool walkable, float cost = 1f)
        {
            if (_walkable[index] == walkable && Mathf.Approximately(_cost[index], cost)) return;
            _walkable[index] = walkable;
            _cost[index] = cost;
            Revision++;
        }

        /// <summary>Nearest walkable cell to a world position (spiral search), or -1.</summary>
        public int NearestWalkable(Vector3 world, int maxRadius = 6, FlowField requiredPath = null)
        {
            Vector2Int c = WorldToCoord(world);
            for (int r = 0; r <= maxRadius; r++)
            {
                int best = -1;
                float bestDist = float.MaxValue;
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r) continue; // ring only
                    var nc = new Vector2Int(c.x + x, c.y + y);
                    if (!InBounds(nc)) continue;
                    int i = ToIndex(nc);
                    if (!_walkable[i] || (requiredPath != null && requiredPath.CostOfCell(i) >= FlowField.Unreachable)) continue;
                    float d = (CellCenter(i) - world).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = i; }
                }
                if (best >= 0) return best;
            }
            return -1;
        }
    }
}
