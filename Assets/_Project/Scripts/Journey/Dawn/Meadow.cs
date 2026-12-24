using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SonKandil.Journey
{
    /// <summary>
    /// Sows grass and flowers over the whole land when the chapter opens, and blossoms on the dead trees.
    /// All of it is folded up and invisible; the shader unfolds each plant when <see cref="LivingLand"/>
    /// says that its place lives. Plants are crossed drawings baked into a few dozen big meshes.
    /// </summary>
    public sealed class Meadow : MonoBehaviour
    {
        /// <summary>One drawing of the sheet and where it likes to grow.</summary>
        [Serializable]
        public struct Kind
        {
            [Tooltip("Cell of the 4 x 2 sheet, counted from the top left.")]
            public int cell;
            [Tooltip("How common it is, and how strongly it keeps to its own patches (0 = everywhere).")]
            [Min(0)] public float share;
            [Range(0, 1)] public float patchy;
            public Vector2 height;
        }

        [SerializeField] private Material plants, blossoms;
        [SerializeField] private Kind[] kinds = Array.Empty<Kind>();
        [Tooltip("The ground on which seeds may fall.")]
        [SerializeField] private Transform ground;
        [SerializeField] private Rect area = new(-60f, -170f, 120f, 345f);
        [SerializeField] private float highest = 7f;
        [Tooltip("Plants per square metre beside the way, and far from it.")]
        [SerializeField, Min(0)] private float near = 2.4f, far = .55f;
        [SerializeField] private Vector2 nearToFar = new(7f, 26f);
        [Tooltip("The way through the land, and the paved roads on which nothing grows.")]
        [SerializeField] private Road way = new();
        [SerializeField] private Road[] paved = Array.Empty<Road>();
        [SerializeField, Min(0)] private float pavedHalfWidth = 1.5f;
        [Tooltip("x, z, radius: water, altar, hearths.")]
        [SerializeField] private Vector3[] bare = Array.Empty<Vector3>();
        [Tooltip("Tips of the dead branches: place and size of a cluster.")]
        [SerializeField] private Vector4[] twigs = Array.Empty<Vector4>();
        [SerializeField, Min(8)] private float chunk = 26f;
        [SerializeField] private int seed = 7;

        private const int Stone = 1 << 6;

        private sealed class Sheet
        {
            public readonly List<Vector3> Root = new();
            public readonly List<Vector2> Uv = new();
            public readonly List<Vector4> Reach = new();   // corner seen from the root, moment of birth
            public readonly List<Vector2> Sway = new();    // own rhythm, how far it bends
            public readonly List<int> Index = new();
        }

        public int Count { get; private set; }

        private void Start()
        {
            Sow();
            Bloom();
        }

        private void Sow()
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var sheets = new Dictionary<Vector2Int, Sheet>();
            float step = 1f / Mathf.Sqrt(Mathf.Max(.05f, near));
            for (float z = area.yMin; z < area.yMax; z += step)
            for (float x = area.xMin; x < area.xMax; x += step)
            {
                var at = new Vector3(x + R(0f, step), 30f, z + R(0f, step));
                float chance = R(0f, 1f);
                if (chance > Density(at) || IsBare(at)) continue;
                if (!Physics.Raycast(at, Vector3.down, out RaycastHit hit, 60f, Stone, QueryTriggerInteraction.Ignore)) continue;
                if (hit.point.y > highest || hit.normal.y < .8f || !hit.collider.transform.IsChildOf(ground)) continue;
                Kind kind = Pick(at, R(0f, 1f));
                float h = R(kind.height.x, kind.height.y);
                Plant(At(sheets, at), hit.point - Vector3.up * .06f, kind.cell, h, R(0f, 180f), R(.12f, .62f), R(0f, 1f), 1f, true);
                Count++;
            }
            Build(sheets, plants, "Meadow");
        }

        private void Bloom()
        {
            var rng = new System.Random(seed + 1);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var sheets = new Dictionary<Vector2Int, Sheet>();
            foreach (Vector4 t in twigs)
                Plant(At(sheets, t), t, rng.Next(8), t.w * R(.85f, 1.2f), R(0f, 180f), R(.35f, .85f), R(0f, 1f), .35f, false);
            Build(sheets, blossoms, "Blossom");
        }

        private float Density(Vector3 at)
        {
            float off = Vector3.Distance(Flat(way.At(way.Along(new Vector3(at.x, 0f, at.z)))), Flat(at));
            return Mathf.Lerp(1f, far / Mathf.Max(.01f, near), Mathf.InverseLerp(nearToFar.x, nearToFar.y, off));
        }

        private bool IsBare(Vector3 at)
        {
            foreach (Vector3 b in bare) if ((at.x - b.x) * (at.x - b.x) + (at.z - b.y) * (at.z - b.y) < b.z * b.z) return true;
            foreach (Road r in paved) if (Vector3.Distance(Flat(r.At(r.Along(new Vector3(at.x, 0f, at.z)))), Flat(at)) < pavedHalfWidth) return true;
            return false;
        }

        // Every kind has a map of its own patches; where two of them meet they mix.
        private Kind Pick(Vector3 at, float dice)
        {
            float all = 0f;
            for (int i = 0; i < kinds.Length; i++) all += Weight(i, at);
            dice *= all;
            for (int i = 0; i < kinds.Length; i++)
            {
                dice -= Weight(i, at);
                if (dice <= 0f) return kinds[i];
            }
            return kinds[0];
        }

        private float Weight(int i, Vector3 at)
        {
            float patch = Mathf.PerlinNoise(at.x * .075f + i * 37.3f + 200f, at.z * .075f + i * 11.9f + 200f);
            return kinds[i].share * Mathf.Lerp(1f, Mathf.Pow(Mathf.InverseLerp(.42f, .74f, patch), 1.5f) * 4f, kinds[i].patchy);
        }

        private Sheet At(Dictionary<Vector2Int, Sheet> sheets, Vector3 p)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / chunk), Mathf.FloorToInt(p.z / chunk));
            if (!sheets.TryGetValue(key, out Sheet s)) sheets[key] = s = new Sheet();
            return s;
        }

        private static void Plant(Sheet s, Vector3 root, int cell, float size, float yaw, float birth, float rhythm, float bend, bool stands)
        {
            float u0 = cell % 4 * .25f, v0 = cell < 4 ? .5f : 0f;
            for (int q = 0; q < 2; q++)
            {
                Vector3 side = Quaternion.Euler(0f, yaw + q * 90f, 0f) * Vector3.right * (size * .5f);
                float low = stands ? 0f : -size * .5f;
                int n = s.Root.Count;
                for (int c = 0; c < 4; c++)
                {
                    bool right = c is 1 or 2, up = c >= 2;
                    Vector3 reach = (right ? side : -side) + Vector3.up * (up ? low + size : low);
                    s.Root.Add(root);
                    s.Uv.Add(new Vector2(u0 + (right ? .249f : .001f), v0 + (up ? .498f : .002f)));
                    s.Reach.Add(new Vector4(reach.x, reach.y, reach.z, birth));
                    s.Sway.Add(new Vector2(rhythm, !stands ? bend : up ? bend : 0f));
                }
                s.Index.Add(n); s.Index.Add(n + 2); s.Index.Add(n + 1);
                s.Index.Add(n); s.Index.Add(n + 3); s.Index.Add(n + 2);
            }
        }

        private void Build(Dictionary<Vector2Int, Sheet> sheets, Material material, string label)
        {
            foreach (Sheet s in sheets.Values)
            {
                var mesh = new Mesh { name = label, indexFormat = s.Root.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(s.Root);
                mesh.SetUVs(0, s.Uv);
                mesh.SetUVs(1, s.Reach);
                mesh.SetUVs(2, s.Sway);
                mesh.SetTriangles(s.Index, 0);
                Bounds b = mesh.bounds;
                b.Expand(4f);
                mesh.bounds = b;
                mesh.UploadMeshData(true);
                var part = new GameObject(label);
                part.transform.SetParent(transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = part.AddComponent<MeshRenderer>();
                draw.sharedMaterial = material;
                draw.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh);
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
