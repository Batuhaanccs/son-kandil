using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The chain of drawings. The coils run along the trail the shoulders left behind, the neck bends
    /// between the shoulders and the head, and when it dies every piece falls on its own and turns to bone.
    /// </summary>
    public sealed class SerpentBody : MonoBehaviour
    {
        [SerializeField] private SerpentPiece head;
        [SerializeField] private SerpentPiece[] neck = Array.Empty<SerpentPiece>(), coils = Array.Empty<SerpentPiece>();
        [Tooltip("The player's eye: every drawing turns to it.")]
        [SerializeField] private Transform eye;
        [Tooltip("Distance between two coils as a share of their size: below 1 they overlap.")]
        [SerializeField, Range(.2f, 1)] private float spacing = .62f;

        [Header("Living motion")]
        [SerializeField, Min(0)] private float waveHeight = 1f;
        [SerializeField] private float waveSpeed = 2.4f, wavePhase = .6f;

        [Header("Death")]
        [SerializeField, Min(0)] private float gravity = 19f, fallEvery = .07f;
        [SerializeField, Min(0)] private int boneFrame = 7;
        [SerializeField, Min(.1f)] private float burnSeconds = 2.4f;
        [SerializeField] private LayerMask ground = 1 << 6;

        private const float Grain = .4f;
        private const int Capacity = 640;
        private readonly Vector3[] _trail = new Vector3[Capacity];
        private int _newest;
        private Vector3 _shoulders;
        private Vector3 _whip;
        private float _whipShare;

        private SerpentPiece[] _all;
        private Vector3[] _along, _speeds;
        private float[] _landed, _offsets;
        private float _collapse = -1f;

        /// <summary>A piece has hit the ground (where, is it the head).</summary>
        public event Action<Vector3, bool> Landed;

        public SerpentPiece Head => head;
        public Vector3 Eye => eye.position;

        private void Awake()
        {
            _all = new SerpentPiece[1 + neck.Length + coils.Length];
            _all[0] = head;
            neck.CopyTo(_all, 1);
            coils.CopyTo(_all, 1 + neck.Length);
            _along = new Vector3[_all.Length];
            _speeds = new Vector3[_all.Length];
            _landed = new float[_all.Length];
            _offsets = new float[coils.Length];
            for (int i = 1; i < coils.Length; i++) _offsets[i] = _offsets[i - 1] + (coils[i - 1].Cell + coils[i].Cell) * .5f * spacing;
        }

        /// <summary>Whole again, with the body hanging straight down behind the shoulders.</summary>
        public void Restore(Vector3 shoulders)
        {
            _collapse = -1f;
            _whipShare = 0f;
            _shoulders = shoulders;
            _newest = 0;
            for (int i = 0; i < Capacity; i++) _trail[Wrap(-i)] = shoulders + Vector3.down * (i * Grain);
            for (int i = 0; i < _all.Length; i++)
            {
                _all[i].Dissolve = 0f;
                _all[i].Glow = 1f;
                _all[i].Frame = -1;
                _landed[i] = 0f;
                _speeds[i] = Vector3.zero;
            }
        }

        public void Show(bool on)
        {
            foreach (SerpentPiece p in _all) { p.Visible = on; p.Solid = on; }
            enabled = on;
        }

        /// <summary>Bends the end of the tail toward a point (0 = follows the body).</summary>
        public void Whip(Vector3 point, float share)
        {
            _whip = point;
            _whipShare = share;
        }

        public void Drive(Vector3 shoulders, Vector3 tangent, Vector3 headAt, Vector3 look)
        {
            Feed(shoulders);
            Vector3 view = eye.position;
            Put(0, headAt, look, view);

            float reach = Vector3.Distance(shoulders, headAt);
            Vector3 a = shoulders + tangent * (reach * .5f), b = headAt - look * (reach * .4f);
            for (int i = 0; i < neck.Length; i++)
            {
                float u = 1f - (i + 1f) / (neck.Length + 1f), v = 1f - u;
                Vector3 at = v * v * v * shoulders + 3f * v * v * u * a + 3f * v * u * u * b + u * u * u * headAt;
                Vector3 along = 3f * v * v * (a - shoulders) + 6f * v * u * (b - a) + 3f * u * u * (headAt - b);
                Put(1 + i, at, along, view);
            }

            int tail = coils.Length - Mathf.Min(7, coils.Length);
            Vector3 root = Behind(_offsets[tail]), last = root;
            for (int i = 0; i < coils.Length; i++)
            {
                float s = _offsets[i];
                Vector3 at = Behind(s), along = Behind(Mathf.Max(0f, s - 1f)) - Behind(s + 1f);
                at += Vector3.up * (Mathf.Sin(Time.time * waveSpeed - i * wavePhase) * waveHeight * Mathf.Clamp01(i * .3f));
                if (_whipShare > 0f && i > tail)
                {
                    float k = (i - tail) / (float)(coils.Length - 1 - tail);
                    Vector3 arc = Vector3.Lerp(root, _whip, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 4f);
                    at = Vector3.Lerp(at, arc, _whipShare);
                    along = Vector3.Lerp(along.normalized, (last - at).normalized, _whipShare);
                }
                last = at;
                Put(1 + neck.Length + i, at, along, view);
            }
        }

        private void Put(int index, Vector3 at, Vector3 along, Vector3 view)
        {
            _along[index] = along;
            _all[index].Place(at, along, view);
        }

        // ---- The trail ---------------------------------------------------------------------------

        private static int Wrap(int i) => (i % Capacity + Capacity) % Capacity;

        private void Feed(Vector3 shoulders)
        {
            _shoulders = shoulders;
            Vector3 way = shoulders - _trail[_newest];
            float left = way.magnitude;
            if (left < Grain) return;
            way /= left;
            for (; left >= Grain; left -= Grain)
            {
                Vector3 next = _trail[_newest] + way * Grain;
                _newest = Wrap(_newest + 1);
                _trail[_newest] = next;
            }
        }

        /// <summary>The place this many metres behind the shoulders.</summary>
        private Vector3 Behind(float metres)
        {
            float first = Vector3.Distance(_shoulders, _trail[_newest]);
            if (metres <= first) return first < .001f ? _shoulders : Vector3.Lerp(_shoulders, _trail[_newest], metres / first);
            float steps = (metres - first) / Grain;
            int k = Mathf.Min(Mathf.FloorToInt(steps), Capacity - 3);
            return Vector3.Lerp(_trail[Wrap(_newest - k)], _trail[Wrap(_newest - k - 1)], steps - Mathf.Floor(steps));
        }

        // ---- Death -------------------------------------------------------------------------------

        /// <summary>The tail goes first, the head last.</summary>
        public void Collapse()
        {
            _collapse = 0f;
            foreach (SerpentPiece p in _all) p.Solid = false;
        }

        private void LateUpdate()
        {
            if (_collapse < 0f) return;
            float dt = Time.deltaTime;
            _collapse += dt;
            Vector3 view = eye.position;
            for (int i = 0; i < _all.Length; i++)
            {
                SerpentPiece p = _all[i];
                Vector3 at = p.transform.position;
                float rest = p.Cell * (i == 0 ? .3f : .17f);
                if (_landed[i] <= 0f && _collapse >= (_all.Length - 1 - i) * fallEvery)
                {
                    _speeds[i] += Vector3.down * (gravity * dt);
                    Vector3 step = _speeds[i] * dt;
                    if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, rest - step.y, ground, QueryTriggerInteraction.Ignore))
                    {
                        at = hit.point + Vector3.up * rest;
                        _landed[i] = Time.time;
                        _along[i].y *= .15f;
                        Landed?.Invoke(hit.point, i == 0);
                    }
                    else at += step;
                }
                else if (_landed[i] > 0f)
                {
                    // The hide burns away; bones are left of the body, nothing of the head.
                    float k = (Time.time - _landed[i]) / burnSeconds;
                    if (i == 0) { p.Glow = 0f; p.Dissolve = Mathf.Clamp01(k * .5f - .6f); }
                    else if (k < 1f) p.Dissolve = k * .9f;
                    else { p.Frame = boneFrame; p.Dissolve = 0f; }
                }
                p.Place(at, _along[i], view);
            }
        }
    }
}
