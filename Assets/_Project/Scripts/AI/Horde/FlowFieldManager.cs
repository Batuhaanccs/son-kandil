using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// Owns the walkable grid and the two flow fields the swarm uses:
    /// the gate field (static; rebuilt only when the level changes, e.g. the gate breaks)
    /// and the player field (rebuilt a few times per second, only if the player moved).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlowFieldManager : MonoBehaviour
    {
        [SerializeField] private FlowFieldSettings settings;
        [Tooltip("Collider of the current siege target (the gate). Cells it covers become the goal.")]
        [SerializeField] private Collider siegeTarget;
        [SerializeField] private Transform player;

        [Header("Debug")]
        [SerializeField] private bool drawGizmos;
        [SerializeField] private bool gizmoShowPlayerField;
        [SerializeField, Min(1)] private int gizmoStride = 2;

        public GridDefinition Grid { get; private set; }
        public FlowField SiegeField { get; private set; }
        public FlowField PlayerField { get; private set; }
        public Collider SiegeTarget => siegeTarget;
        public float LastBuildMilliseconds { get; private set; }
        public float LastPlayerBuildMilliseconds { get; private set; }

        private readonly List<int> _goals = new();
        private float _nextPlayerBuild;
        private Vector3 _lastPlayerPos = new(float.MaxValue, 0f, 0f);
        private int _builtRevision = -1;

        private void Awake()
        {
            BuildGrid();
            SiegeField = new FlowField(Grid);
            PlayerField = new FlowField(Grid);
            RebuildSiegeField();
        }

        private void Update()
        {
            if (Grid.Revision != _builtRevision) RebuildSiegeField();

            if (player != null && Time.time >= _nextPlayerBuild &&
                (player.position - _lastPlayerPos).sqrMagnitude >= settings.playerMoveThreshold * settings.playerMoveThreshold)
            {
                RebuildPlayerField();
            }
        }

        /// <summary>Samples level colliders once to mark blocked cells.</summary>
        public void BuildGrid()
        {
            int w = Mathf.CeilToInt(settings.size.x / settings.cellSize);
            int h = Mathf.CeilToInt(settings.size.y / settings.cellSize);
            Vector3 origin = settings.center - new Vector3(w * settings.cellSize, 0f, h * settings.cellSize) * 0.5f;
            Grid = new GridDefinition(origin, settings.cellSize, w, h);

            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            for (int i = 0; i < Grid.CellCount; i++)
                if (IsCellBlocked(i)) Grid.SetCell(i, false);
            Physics.queriesHitBackfaces = backfaces;
        }

        /// <summary>Change what the swarm besieges (gate, then the kandil once the gate falls).</summary>
        public void SetSiegeTarget(Collider target)
        {
            siegeTarget = target;
            RebuildSiegeField();
        }

        /// <summary>Re-sample a region after level geometry changed (gate destroyed, barricade built).</summary>
        public void RefreshArea(Bounds area, bool walkableOverride = false)
        {
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Vector2Int min = Grid.WorldToCoord(area.min), max = Grid.WorldToCoord(area.max);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var c = new Vector2Int(x, y);
                if (!Grid.InBounds(c)) continue;
                int i = Grid.ToIndex(c);
                Grid.SetCell(i, walkableOverride || !IsCellBlocked(i));
            }
            Physics.queriesHitBackfaces = backfaces;
        }

        /// <summary>
        /// A cell is blocked if level geometry overlaps its obstacle band, OR if the cell lies inside
        /// a solid. The second test matters for thick concave MeshColliders (ProBuilder walls): an overlap
        /// query only tests their triangles, so a probe fully inside a 2 m wall touches none and reads as
        /// free. A ray cast upwards from the band bottom with backfaces enabled hits the wall's top face
        /// from inside (normal pointing up) when the cell is inside; under a roof it hits the underside
        /// (normal pointing down) and the cell stays walkable. Caller enables queriesHitBackfaces.
        /// </summary>
        private bool IsCellBlocked(int cell)
        {
            float half = settings.cellSize * (0.5f - settings.probeInset);
            float bandHalf = (settings.obstacleHeightBand.y - settings.obstacleHeightBand.x) * 0.5f;
            Vector3 c = Grid.CellCenter(cell);
            c.y = settings.center.y + (settings.obstacleHeightBand.x + settings.obstacleHeightBand.y) * 0.5f;
            if (Physics.CheckBox(c, new Vector3(half, bandHalf, half), Quaternion.identity, settings.obstacleMask, QueryTriggerInteraction.Ignore))
                return true;

            Vector3 from = c;
            from.y = settings.center.y + settings.obstacleHeightBand.x;
            return Physics.Raycast(from, Vector3.up, out RaycastHit hit, InsideProbeHeight, settings.obstacleMask, QueryTriggerInteraction.Ignore)
                   && hit.normal.y > 0.5f;
        }

        private const float InsideProbeHeight = 50f;

        private void RebuildSiegeField()
        {
            _builtRevision = Grid.Revision;
            if (siegeTarget == null) return;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            _goals.Clear();
            Bounds b = siegeTarget.bounds;
            b.Expand(new Vector3(settings.cellSize, 0f, settings.cellSize));
            Vector2Int min = Grid.WorldToCoord(b.min), max = Grid.WorldToCoord(b.max);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var c = new Vector2Int(x, y);
                if (Grid.InBounds(c)) _goals.Add(Grid.ToIndex(c));
            }
            SiegeField.Build(_goals);
            LastBuildMilliseconds = (float)sw.Elapsed.TotalMilliseconds;
        }

        private void RebuildPlayerField()
        {
            _nextPlayerBuild = Time.time + settings.playerFieldInterval;
            _lastPlayerPos = player.position;
            int goal = Grid.NearestWalkable(player.position);
            if (goal < 0) return;
            _goals.Clear();
            _goals.Add(goal);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            PlayerField.Build(_goals, settings.playerFieldMaxCost);
            LastPlayerBuildMilliseconds = (float)sw.Elapsed.TotalMilliseconds;
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || Grid == null) return;
            FlowField field = gizmoShowPlayerField ? PlayerField : SiegeField;
            if (field == null) return;

            for (int y = 0; y < Grid.Height; y += gizmoStride)
            for (int x = 0; x < Grid.Width; x += gizmoStride)
            {
                int i = Grid.ToIndex(new Vector2Int(x, y));
                Vector3 c = Grid.CellCenter(i) + Vector3.up * 0.05f;
                if (!Grid.IsWalkable(i))
                {
                    Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
                    Gizmos.DrawCube(c, new Vector3(Grid.CellSize, 0.02f, Grid.CellSize) * 0.9f);
                    continue;
                }
                Vector2 d = field.DirectionOfCell(i);
                if (d == Vector2.zero) continue;
                Gizmos.color = Color.Lerp(Color.cyan, Color.yellow, Mathf.Clamp01(field.CostOfCell(i) / 60f));
                Vector3 dir = new Vector3(d.x, 0f, d.y) * (Grid.CellSize * 0.8f);
                Gizmos.DrawLine(c - dir * 0.5f, c + dir * 0.5f);
                Gizmos.DrawSphere(c + dir * 0.5f, Grid.CellSize * 0.08f);
            }
        }
    }
}
