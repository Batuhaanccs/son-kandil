using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The lights of a thousand stolen lamps, set free: they overtake the player and stream along the road
    /// ahead, so nobody who runs has to ask for the way. Positions are written straight into a particle system.
    /// </summary>
    public sealed class SoulStream : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private ParticleSystem lights;
        [SerializeField] private Road road = new();
        [SerializeField, Min(1)] private int count = 170;
        [Tooltip("Metres behind and ahead of the player between which the lights live.")]
        [SerializeField] private Vector2 window = new(-10f, 55f);
        [SerializeField] private Vector2 speed = new(11f, 20f), spread = new(.9f, 3.6f), height = new(.5f, 4.2f), size = new(.20f, .44f);
        [SerializeField] private Gradient tone = new();
        [SerializeField, Min(.1f)] private float fadeSeconds = 1.5f;

        private struct Soul { public float At, Speed, Side, Height, Phase, Size; }
        private Soul[] _souls;
        private ParticleSystem.Particle[] _drawn;
        private float _shown;
        private bool _flowing;

        public Road Road => road;

        private void Awake()
        {
            _souls = new Soul[count];
            _drawn = new ParticleSystem.Particle[count];
            lights.Pause();
        }

        /// <param name="on">False lets the lights that are out fade away.</param>
        public void Flow(bool on)
        {
            if (on && !_flowing && _shown <= 0f) Scatter();
            _flowing = on;
        }

        /// <summary>Spreads the lights along the road around the player at once.</summary>
        public void Scatter()
        {
            float at = road.Along(context.Player.position);
            for (int i = 0; i < count; i++) _souls[i] = New(at + Random.Range(window.x, window.y));
        }

        private Soul New(float at) => new()
        {
            At = at, Speed = Random.Range(speed.x, speed.y), Side = Random.Range(spread.x, spread.y) * (Random.value < .5f ? -1f : 1f),
            Height = Random.Range(height.x, height.y), Phase = Random.value * 6.28f, Size = Random.Range(size.x, size.y)
        };

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _shown = Mathf.MoveTowards(_shown, _flowing ? 1f : 0f, dt / fadeSeconds);
            if (_shown <= 0f)
            {
                if (lights.particleCount > 0) lights.Clear();
                return;
            }
            float here = road.Along(context.Player.position), length = road.Length;
            for (int i = 0; i < count; i++)
            {
                Soul s = _souls[i];
                s.At += s.Speed * dt;
                if (s.At > here + window.y || s.At < here + window.x * 1.5f) s = New(here + window.x + Random.value * 4f);
                _souls[i] = s;
                Vector3 middle = road.At(Mathf.Clamp(s.At, 0f, length), out Vector3 along);
                Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
                float t = Time.time * 1.7f + s.Phase;
                Vector3 at = middle + side * (s.Side + Mathf.Sin(t) * .7f) + Vector3.up * (s.Height + Mathf.Sin(t * 1.9f) * .35f);
                float ahead = Mathf.InverseLerp(window.x, window.y, s.At - here);
                float life = Mathf.Min(1f, ahead * 7f) * Mathf.Min(1f, (1f - ahead) * 5f) * (s.At > length ? 0f : 1f);
                // Nothing flickers right in front of the eyes.
                life *= Mathf.InverseLerp(2f, 5f, Vector3.Distance(at, context.PlayerChest));
                _drawn[i].position = at;
                _drawn[i].velocity = along * s.Speed;
                _drawn[i].startSize = s.Size * (.75f + .25f * Mathf.Sin(t * 5f));
                Color c = tone.Evaluate(Mathf.Repeat(s.Phase, 1f));
                c.a = life * _shown;
                _drawn[i].startColor = c;
                _drawn[i].startLifetime = 2f;
                _drawn[i].remainingLifetime = 1f;
                _drawn[i].randomSeed = (uint)(i + 1);
            }
            lights.SetParticles(_drawn, count);
        }
    }
}
