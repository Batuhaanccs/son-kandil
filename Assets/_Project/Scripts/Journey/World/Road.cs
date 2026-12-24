using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A line of points through a level that can be asked "how far along is this?" and "what lies so many metres ahead?".</summary>
    [Serializable]
    public sealed class Road
    {
        [SerializeField] private Vector3[] points = Array.Empty<Vector3>();
        private float[] _reached;

        public Road() { }
        public Road(Vector3[] points) => this.points = points;

        public Vector3[] Points => points;
        public float Length
        {
            get { Measure(); return _reached.Length > 0 ? _reached[^1] : 0f; }
        }

        private void Measure()
        {
            if (_reached != null && _reached.Length == points.Length) return;
            _reached = new float[points.Length];
            for (int i = 1; i < points.Length; i++) _reached[i] = _reached[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }

        /// <summary>Metres from the start to the place on the road nearest to this position.</summary>
        public float Along(Vector3 position)
        {
            Measure();
            float best = float.MaxValue, at = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a = points[i - 1], d = points[i] - a;
                float k = d.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(position - a, d) / d.sqrMagnitude) : 0f;
                float off = (a + d * k - position).sqrMagnitude;
                if (off >= best) continue;
                best = off;
                at = _reached[i - 1] + d.magnitude * k;
            }
            return at;
        }

        public Vector3 At(float metres) => At(metres, out _);

        public Vector3 At(float metres, out Vector3 direction)
        {
            Measure();
            direction = Vector3.forward;
            if (points.Length == 0) return Vector3.zero;
            if (points.Length == 1) return points[0];
            int i = 1;
            while (i < points.Length - 1 && _reached[i] < metres) i++;
            Vector3 d = points[i] - points[i - 1];
            float length = _reached[i] - _reached[i - 1];
            direction = d.normalized;
            return points[i - 1] + d * (length > 0f ? Mathf.Clamp01((metres - _reached[i - 1]) / length) : 0f);
        }
    }
}
