using System.Collections.Generic;
using SonKandil.AI.Agents;
using SonKandil.AI.Agents.AlKarisi;
using SonKandil.AI.Agents.Guard;
using SonKandil.AI.Agents.Gulyabani;
using SonKandil.AI.Agents.Traveler;
using SonKandil.AI.Horde;
using SonKandil.AI.Perception;
using SonKandil.Input;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SonKandil.DebugTools
{
    /// <summary>
    /// F1: shows what the AI is thinking, in the game view.
    /// - Every elite: its NavMesh path, a label with its FSM state.
    /// - Gulyabani: view cone coloured by awareness (green unaware, yellow suspicious, red alerted),
    ///   suspicion, last known player position, whether it is flanking.
    /// - Al karısı: its path coloured by light (yellow = lit NavMesh area, violet = dark), how close
    ///   the player is to spotting it, snuff progress.
    /// - Swarm: the flow field arrows around the player and the number of agents.
    /// Pure presentation: reads the agents, never changes them.
    /// </summary>
    public sealed class AIDebugOverlay : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [Tooltip("Unlit vertex-colour material for GL lines (Hidden/Internal-Colored).")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private FlowFieldManager flowFields;
        [SerializeField] private HordeManager horde;
        [SerializeField] private GuardRoster guards;
        [SerializeField] private Color guardColor = new(0.4f, 0.6f, 1f);
        [SerializeField] private Transform player;
        [Tooltip("The gameplay camera: lines are drawn only into it, labels are placed with it.")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private bool startVisible;

        [Header("Flow field arrows")]
        [SerializeField, Min(1)] private float arrowRadius = 12f;
        [SerializeField, Min(1)] private int arrowStride = 2;

        [Header("Colours")]
        [SerializeField] private Color pathColor = new(0.3f, 0.9f, 1f);
        [SerializeField] private Color litColor = new(1f, 0.85f, 0.2f);
        [SerializeField] private Color darkColor = new(0.65f, 0.35f, 1f);
        [SerializeField] private Color flowColor = new(0.4f, 1f, 0.4f, 0.6f);

        private int _litMask;
        private bool _visible;
        private GUIStyle _label;
        private readonly List<(Vector3 a, Vector3 b, Color c)> _lines = new();

        private void Awake()
        {
            _visible = startVisible;
            int k = NavMesh.GetAreaFromName("LitKandil"), l = NavMesh.GetAreaFromName("LitLantern");
            _litMask = (k >= 0 ? 1 << k : 0) | (l >= 0 ? 1 << l : 0);
        }

        private void OnEnable()
        {
            input.DebugTogglePressed += Toggle;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            input.DebugTogglePressed -= Toggle;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
        }

        private void Toggle() => _visible = !_visible;

        // ---------------------------------------------------------------- collect lines (once per frame)

        private void LateUpdate()
        {
            _lines.Clear();
            if (!_visible) return;
            foreach (IEliteAgent e in EliteRegistry.All)
            {
                if (e == null || e.transform == null || e.Health == null || !e.Health.IsAlive) continue;
                if (e is GulyabaniBrain g) CollectGulyabani(g);
                else if (e is AlKarisiBrain a) CollectAlKarisi(a);
                else CollectPath(e.Motor, pathColor);
            }
            if (guards != null)
                foreach (GuardBrain g in guards.Guards)
                {
                    if (g == null) continue;
                    CollectPath(g.Motor, guardColor);
                    if (g.Target != null) Add(g.transform.position + Vector3.up * 1.5f, g.Target.position + Vector3.up, Color.red);
                }
            foreach (TravelerBrain t in TravelerRegistry.All)
                if (t != null) CollectPath(t.Motor, litColor);
            CollectFlowField();
        }

        private void CollectPath(NavAgentMotor motor, Color color)
        {
            NavMeshAgent agent = motor != null ? motor.Agent : null;
            if (agent == null || !agent.enabled || !agent.hasPath) return;
            Vector3[] c = agent.path.corners;
            for (int i = 1; i < c.Length; i++) Add(c[i - 1], c[i], color);
        }

        private void CollectGulyabani(GulyabaniBrain g)
        {
            CollectPath(g.Motor, pathColor);
            VisionSensor v = g.Vision;
            Color cone = g.Awareness.Level switch
            {
                AwarenessLevel.Alerted => Color.red,
                AwarenessLevel.Suspicious => Color.yellow,
                _ => Color.green
            };
            Transform eye = v.Eye;
            Vector3 origin = eye.position;
            Vector3 fwd = eye.forward; fwd.y = 0f; fwd.Normalize();
            const int segments = 12;
            Vector3 prev = origin;
            for (int i = 0; i <= segments; i++)
            {
                float ang = -v.FieldOfView * 0.5f + v.FieldOfView * i / segments;
                Vector3 p = origin + Quaternion.Euler(0f, ang, 0f) * fwd * v.Range;
                if (i == 0 || i == segments) Add(origin, p, cone);
                if (i > 0) Add(prev, p, cone);
                prev = p;
            }
            if (g.Awareness.HasLastKnown) Cross(g.Awareness.LastKnownPosition, 0.6f, Color.red);
        }

        private void CollectAlKarisi(AlKarisiBrain a)
        {
            NavMeshAgent agent = a.Motor.Agent;
            if (agent == null || !agent.enabled || !agent.hasPath) return;
            Vector3[] c = agent.path.corners;
            for (int i = 1; i < c.Length; i++)
            {
                // Split each leg into ~1 m pieces and colour each by the NavMesh area under it.
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(c[i - 1], c[i])));
                for (int k = 0; k < n; k++)
                {
                    Vector3 p0 = Vector3.Lerp(c[i - 1], c[i], (float)k / n);
                    Vector3 p1 = Vector3.Lerp(c[i - 1], c[i], (float)(k + 1) / n);
                    bool lit = NavMesh.SamplePosition((p0 + p1) * 0.5f, out NavMeshHit hit, 1f, NavMesh.AllAreas) && (hit.mask & _litMask) != 0;
                    Add(p0, p1, lit ? litColor : darkColor);
                }
            }
        }

        private void CollectFlowField()
        {
            if (flowFields == null || flowFields.SiegeField == null || player == null) return;
            GridDefinition grid = flowFields.Grid;
            FlowField field = flowFields.SiegeField;
            Vector2Int centre = grid.WorldToCoord(player.position);
            int r = Mathf.CeilToInt(arrowRadius / grid.CellSize);
            float len = grid.CellSize * 0.8f * arrowStride;
            for (int y = centre.y - r; y <= centre.y + r; y += arrowStride)
            for (int x = centre.x - r; x <= centre.x + r; x += arrowStride)
            {
                var coord = new Vector2Int(x, y);
                if (!grid.InBounds(coord)) continue;
                int cell = grid.ToIndex(coord);
                if (!grid.IsWalkable(cell)) continue;
                Vector2 d = field.DirectionOfCell(cell);
                if (d.sqrMagnitude < 0.01f) continue;
                Vector3 from = grid.CellCenter(cell) + Vector3.up * 0.1f;
                Vector3 dir = new Vector3(d.x, 0f, d.y).normalized * len;
                Vector3 to = from + dir;
                Add(from, to, flowColor);
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized * len * 0.2f;
                Add(to, to - dir * 0.3f + side, flowColor);
                Add(to, to - dir * 0.3f - side, flowColor);
            }
        }

        private void Add(Vector3 a, Vector3 b, Color c) => _lines.Add((a + Vector3.up * 0.05f, b + Vector3.up * 0.05f, c));

        private void Cross(Vector3 p, float s, Color c)
        {
            Add(p + new Vector3(-s, 0, -s), p + new Vector3(s, 0, s), c);
            Add(p + new Vector3(-s, 0, s), p + new Vector3(s, 0, -s), c);
        }

        // ---------------------------------------------------------------- draw

        private void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (!_visible || _lines.Count == 0 || lineMaterial == null || cam != viewCamera) return;
            lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadProjectionMatrix(GL.GetGPUProjectionMatrix(cam.projectionMatrix, false));
            GL.modelview = cam.worldToCameraMatrix;
            GL.Begin(GL.LINES);
            foreach (var (a, b, c) in _lines)
            {
                GL.Color(c);
                GL.Vertex(a);
                GL.Vertex(b);
            }
            GL.End();
            GL.PopMatrix();
        }

        private void OnGUI()
        {
            if (!_visible) return;
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
            Camera cam = viewCamera;
            GUI.Label(new Rect(10, Screen.height - 60, 700, 24),
                $"DURUM (F1)   ·   Sürü: {(horde != null ? horde.AliveCount : 0)} ajan   ·   akış alanı: kapıya giden oklar", _label);
            if (cam == null) return;
            foreach (TravelerBrain t in TravelerRegistry.All)
                if (t != null) DrawLabel(cam, t.transform.position + Vector3.up * 2.3f,
                    $"{t.DisplayName}: {t.StateName}\ncan {t.Health.Current:0}");
            foreach (IEliteAgent e in EliteRegistry.All)
            {
                if (e == null || e.transform == null || e.Health == null || !e.Health.IsAlive) continue;
                string text = e switch
                {
                    GulyabaniBrain g => $"Gulyabani: {g.StateName}\nşüphe {g.Awareness.Suspicion:P0}{(g.Machine.IsIn(g.Stalk) && g.Stalk.Flanking ? " · yandan dolanıyor" : "")}",
                    AlKarisiBrain a => $"Al karısı: {a.StateName}\nfark edilme {a.SpotProgress:P0}{(a.Machine.IsIn(a.Snuff) ? $" · üflüyor {a.Snuff.Progress:P0}" : "")}",
                    _ => e.StateName
                };
                DrawLabel(cam, e.transform.position + Vector3.up * 2.8f, text);
            }
            if (guards != null)
                foreach (GuardBrain g in guards.Guards)
                    if (g != null)
                        DrawLabel(cam, g.transform.position + Vector3.up * 2.3f,
                            $"Muhafız: {g.StateName}\ncan {g.Health.Current:0}{(g.InDanger ? " · tehlike!" : "")}");
        }

        private void DrawLabel(Camera cam, Vector3 world, string text)
        {
            Vector3 s = cam.WorldToScreenPoint(world);
            if (s.z <= 0f) return;
            var rect = new Rect(s.x - 150, Screen.height - s.y - 44, 300, 44);
            GUI.color = Color.black; GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text, _label);
            GUI.color = Color.white; GUI.Label(rect, text, _label);
        }
    }
}
