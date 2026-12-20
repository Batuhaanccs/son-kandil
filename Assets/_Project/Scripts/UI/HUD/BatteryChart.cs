using SonKandil.AI.Agents.Tepegoz;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Input;
using SonKandil.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    // South is up: the approach reads left to right exactly as it does from the gate.
    [RequireComponent(typeof(CanvasGroup), typeof(CanvasRenderer))]
    public sealed class BatteryChart : MaskableGraphic
    {
        [SerializeField] private WallBattery battery;
        [SerializeField] private InputReader input;
        [SerializeField] private TMP_Text status, details;
        [SerializeField, Min(.001f)] private float mouseScale = .08f;
        [SerializeField, Min(1)] private float stickSpeed = 50;
        [SerializeField, Min(.02f)] private float refresh = .08f;

        private static readonly Color Ink = new Color32(24, 23, 32, 251);
        private static readonly Color Trim = new Color32(191, 138, 75, 255);
        private static readonly Color Faint = new Color32(212, 178, 118, 37);
        private static readonly Color Cream = new Color32(255, 234, 191, 255);
        private static readonly Color Rust = new Color32(249, 115, 88, 255);
        private static readonly Color Aqua = new Color32(110, 235, 206, 255);
        private static readonly Color Gold = new Color32(255, 193, 95, 255);
        private const float Scale = 7.5f;
        private CanvasGroup _group;
        private Vector3 _cursor = new(0, 0, -43);
        private WallGun _gun;
        private float _next;
        private bool _open;
        private int _lastSeconds = -1;
        private bool _lastClear;
        private int _lastCrew = -1;
        private VertexHelper _mesh;

        protected override void Awake()
        {
            base.Awake();
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0;
        }

        protected override void OnDisable()
        {
            if (_open && input) input.Surveying = false;
            _open = false;
            if (_group) _group.alpha = 0;
            base.OnDisable();
        }

        private void Update()
        {
            if (!Application.isPlaying || !battery || !input) return;
            bool show = battery.Active && input.SurveyHeld && Time.timeScale > 0;
            if (show != _open)
            {
                _open = input.Surveying = show;
                _group.alpha = show ? 1 : 0;
                _next = 0;
                SetVerticesDirty();
            }
            if (!show) return;
            Vector2 delta = input.Look * (input.LookIsDelta ? mouseScale : stickSpeed * Time.deltaTime);
            _cursor.x = Mathf.Clamp(_cursor.x - delta.x, -62, 62);
            _cursor.z = Mathf.Clamp(_cursor.z - delta.y, -82, -20);
            if (delta == Vector2.zero && Time.time < _next) return;
            _next = Time.time + refresh;
            _gun = battery.GunFor(_cursor);
            battery.Aim = _cursor;
            int seconds = Mathf.CeilToInt(battery.Remaining);
            if (_lastSeconds != seconds || _lastClear != (bool)_gun)
            {
                _lastSeconds = seconds;
                _lastClear = _gun;
                string order = !_gun ? "ATIŞ AÇISI KAPALI" : seconds > 0 ? $"DOLUM   {seconds} sn" : "Q    ATEŞ EMRİ";
                status.text = order;
            }
            status.color = !_gun ? Rust : seconds > 0 ? Cream : Aqua;
            if (_lastCrew != battery.Crew)
            {
                _lastCrew = battery.Crew;
                details.SetText("Barut ekibi  {0}    /    Hasar  {1:0}    /    Dolum  {2:0} sn",
                    battery.Crew, battery.Power, battery.Reload);
            }
            SetVerticesDirty();
        }

        private static Vector2 Map(Vector3 world) => new(-world.x * Scale, (-world.z - 46) * Scale);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_open || !battery) return;
            _mesh = vh;
            Box(Vector2.zero, 1056, 728, Ink);
            Frame(522,358,Trim);
            Frame(514,350,Faint);
            for (int x = -60; x <= 60; x += 10) Box(new Vector2(x * Scale, 24), 1, 520, Faint);
            for (int i = -3; i <= 3; i++) Box(new Vector2(0, i * 75 + 30), 980, 1, Faint);
            Box(Vector2.up * 284, 980, 2, Trim);
            Box(Vector2.down * 245, 980, 2, Trim);
            // Surveyed road and the unsupported strip along the curtain wall.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 p = new(side * 24, -195);
                for (int i = 1; i <= 24; i++)
                {
                    Vector2 q = new(side * (24 + i * .65f) + Mathf.Sin(i * .27f) * 13, -195 + i * 19);
                    Segment(p, q, 3, Faint);
                    p = q;
                }
            }
            Vector2 gate = Map(battery.transform.position);
            float depth = battery.BlindDepth * Scale;
            Box(gate + Vector2.up * (.5f * depth), 972, depth, new Color32(151, 83, 57, 44));
            for (int x = -480; x < 445; x += 24)
                Segment(gate + Vector2.right * x, gate + new Vector2(x + 32, depth), 2, new Color32(192, 106, 75, 48));
            // The arc is a range reference. Terrain and gun traverse can still veto a shot.
            for (int i = -84; i < 84; i += 3)
            {
                Vector2 p = gate + (Vector2)(Quaternion.Euler(0, 0, i) * Vector3.up) * (battery.Range * Scale);
                Vector2 q = gate + (Vector2)(Quaternion.Euler(0, 0, i + 2) * Vector3.up) * (battery.Range * Scale);
                if (p.y < 270 && q.y < 270 && Mathf.Abs(p.x) < 485 && Mathf.Abs(q.x) < 485)
                    Segment(p, q, 2, Trim);
            }
            Box(gate - Vector2.up * 6, 306, 10, Trim);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(gate + Vector2.right * side * 38, 30, 22, Trim);
                Box(gate + Vector2.right * side * 146, 24, 22, Trim);
                Diamond(gate + Vector2.right * side * 82.5f, 11, Gold);
            }
            Box(gate, 24, 16, Ink);
            Box(gate + Vector2.right * 71, 10, 19, Aqua);
            Vector2 aim = Map(_cursor);
            if (_gun) Segment(Map(_gun.transform.position), aim, 2, Trim);
            foreach (var enemy in battery.Swarm)
            {
                if (!enemy || !enemy.isActiveAndEnabled || !enemy.Health.IsAlive) continue;
                Vector3 pos = enemy.transform.position;
                Vector3 predicted = battery.Predict(pos, enemy.Velocity);
                bool inside = (predicted - _cursor).sqrMagnitude <= battery.Radius * battery.Radius;
                if (pos.z < -20 && pos.z > -80 && Mathf.Abs(pos.x) < 60)
                    Segment(Map(pos), Map(predicted), 2, inside ? Gold : new Color32(249, 115, 88, 110));
                Mark(pos, 6, Rust);
                if (inside && _gun) Mark(predicted, 4, Cream);
            }
            foreach (var enemy in battery.Elites)
            {
                if (enemy is not MonoBehaviour actor || !actor || !enemy.Health || !enemy.Health.IsAlive) continue;
                bool giant = enemy is TepegozBrain;
                Mark(actor.transform.position, giant ? 16 : 9, giant ? Gold : Rust);
                if (giant) Mark(actor.transform.position, 6, Ink);
            }
            foreach (var traveler in TravelerRegistry.All)
            {
                if (!traveler || !traveler.isActiveAndEnabled || traveler.IsInside) continue;
                Mark(traveler.transform.position, 9, Aqua);
                if (traveler.IsCarried) Ring(Clamped(traveler.transform.position), 16, Rust);
            }
            Mark(battery.Player.position, 9, Cream);
            Mark(battery.Player.position, 4, Ink);
            if (battery.InFlight) Ring(Clamped(battery.Destination), battery.Radius * Scale, Gold);
            Color tint = _gun ? Aqua : Rust;
            Ring(aim, battery.Radius * Scale, tint);
            Box(aim, 22, 2, tint);
            Box(aim, 2, 22, tint);
            _mesh = null;
        }

        private static Vector2 Clamped(Vector3 world)
        {
            Vector2 p = Map(world);
            p.x = Mathf.Clamp(p.x, -480, 480);
            p.y = Mathf.Clamp(p.y, -225, 265);
            return p;
        }

        private void Mark(Vector3 world, float size, Color c)
        {
            var p = Clamped(world);
            Diamond(p, size + 1, Ink);
            Diamond(p, size, c);
        }

        private void Frame(float x, float y, Color c)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box(new Vector2(0, sign * y), x * 2, 2, c);
                Box(new Vector2(sign * x, 0), 2, y * 2, c);
                for (int j = -1; j <= 1; j += 2) Diamond(new Vector2(sign * x, j * y), 7, c);
            }
        }

        private void Ring(Vector2 center, float radius, Color c)
        {
            Vector2 p = center + Vector2.right * radius;
            for (int i = 1; i <= 48; i++)
            {
                float a = i * Mathf.PI / 24;
                Vector2 q = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                if (i % 3 != 0 && p.y < 280 && q.y < 280 && p.y > -240 && q.y > -240 &&
                    Mathf.Abs(p.x) < 494 && Mathf.Abs(q.x) < 494) Segment(p, q, 3, c);
                p = q;
            }
        }

        private void Segment(Vector2 p, Vector2 q, float width, Color c)
        {
            Vector2 n = Vector2.Perpendicular(q - p).normalized * (.5f * width);
            Quad(p - n, p + n, q + n, q - n, c);
        }

        private void Box(Vector2 p, float width, float height, Color c)
        {
            Vector2 v = new(width * .5f, height * .5f);
            Vector2 u = new(-v.x, v.y);
            Quad(p - v, p + u, p + v, p - u, c);
        }

        private void Diamond(Vector2 p, float size, Color c) =>
            Quad(p + Vector2.left * size, p + Vector2.up * size, p + Vector2.right * size, p + Vector2.down * size, c);

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int k = _mesh.currentVertCount;
            _mesh.AddVert(a, tint, Vector2.zero);
            _mesh.AddVert(b, tint, Vector2.zero);
            _mesh.AddVert(c, tint, Vector2.zero);
            _mesh.AddVert(d, tint, Vector2.zero);
            _mesh.AddTriangle(k, k + 1, k + 2);
            _mesh.AddTriangle(k, k + 2, k + 3);
        }
    }
}
