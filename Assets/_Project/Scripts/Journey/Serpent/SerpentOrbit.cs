using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The path the serpent's shoulders follow: a ring around the shaft that changes height, width and pace smoothly.</summary>
    public sealed class SerpentOrbit
    {
        private readonly Vector3 _centre;
        private float _angle, _radius, _speed, _climb;

        public SerpentOrbit(Vector3 centre) => _centre = centre;

        public Vector3 Position { get; private set; }
        public Vector3 Tangent { get; private set; } = Vector3.forward;
        public float Height { get; private set; }

        public void Place(float angle, float radius, float height)
        {
            _angle = angle;
            _radius = radius;
            Height = height;
            _speed = _climb = 0f;
            Position = At(angle);
            Tangent = Vector3.up;
        }

        public void Step(float dt, float speed, float acceleration, float radius, float height, float climbSpeed)
        {
            _speed = Mathf.MoveTowards(_speed, speed, acceleration * dt);
            _radius = Mathf.MoveTowards(_radius, radius, 6f * dt);
            Height = Mathf.SmoothDamp(Height, height, ref _climb, .55f, climbSpeed, dt);
            _angle += _speed / Mathf.Max(1f, _radius) * dt;
            Vector3 before = Position;
            Position = At(_angle);
            Vector3 way = Position - before;
            if (way.sqrMagnitude > 1e-6f) Tangent = way.normalized;
        }

        /// <summary>How far ahead of the shoulders a point lies around the ring, in radians (0 to 2π).</summary>
        public float Gap(Vector3 point) =>
            Mathf.Repeat(Mathf.Atan2(point.z - _centre.z, point.x - _centre.x) - _angle, Mathf.PI * 2f);

        private Vector3 At(float angle) =>
            new(_centre.x + Mathf.Cos(angle) * _radius, Height, _centre.z + Mathf.Sin(angle) * _radius);
    }
}
