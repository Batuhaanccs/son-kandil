using UnityEngine;

namespace SonKandil.AI.Horde
{
    [CreateAssetMenu(menuName = "Son Kandil/AI/Flow Field Settings", fileName = "FlowFieldSettings")]
    public sealed class FlowFieldSettings : ScriptableObject
    {
        [Header("Grid")]
        [Tooltip("World-space centre of the grid (XZ). Y is the ground height.")]
        public Vector3 center = Vector3.zero;
        [Tooltip("Size of the covered area in metres (X, Z).")]
        public Vector2 size = new Vector2(130f, 130f);
        [Min(0.25f)] public float cellSize = 1f;

        [Header("Obstacle sampling")]
        [Tooltip("Layers that block movement (walls, buildings, props).")]
        public LayerMask obstacleMask;
        [Tooltip("Height band checked for obstacles, above ground (min, max). Low steps below min are walkable.")]
        public Vector2 obstacleHeightBand = new Vector2(0.3f, 1.6f);
        [Tooltip("Shrink of the probe box inside a cell (0 = full cell). Larger lets agents squeeze closer to walls.")]
        [Range(0f, 0.45f)] public float probeInset = 0.1f;

        [Header("Updates")]
        [Tooltip("Seconds between rebuilds of the player-chasing field.")]
        [Min(0.05f)] public float playerFieldInterval = 0.3f;
        [Tooltip("Player field is only rebuilt when the player moved at least this far (m).")]
        [Min(0)] public float playerMoveThreshold = 0.75f;
        [Tooltip("Search radius (path cost in cells) of the player field. Only needs to cover the chase range.")]
        [Min(1)] public float playerFieldMaxCost = 32f;
    }
}
