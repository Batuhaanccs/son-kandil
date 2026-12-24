using System;
using System.Collections;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The sun Erlik hung above his throne. It cracks when he falls, and its light pours into the kandil.</summary>
    public sealed class StolenSun : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Renderer disc;
        [SerializeField] private Light glow;
        [SerializeField] private ParticleSystem splinters, stream;
        [SerializeField] private SoundCue crackCue, pourCue;
        [SerializeField, Min(.1f)] private float crackSeconds = 2.8f, pourSeconds = 3.6f;
        [SerializeField, Min(0)] private float power = 170f;
        [Header("The light on its way")]
        [SerializeField, Min(1)] private int motes = 420;
        [SerializeField, Min(.1f)] private float flight = 1.3f;
        [SerializeField, Min(0)] private float bend = 9f;
        [SerializeField] private Vector2 moteSize = new(.10f, .34f);
        [SerializeField] private Gradient tone = new();

        private static readonly int CrackId = Shader.PropertyToID("_Crack"), AlphaId = Shader.PropertyToID("_Alpha");
        private MaterialPropertyBlock _block;
        private ParticleSystem.Particle[] _drawn;
        private Vector3 _size;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _drawn = new ParticleSystem.Particle[motes];
            _size = disc.transform.localScale;
            stream.Pause();
            Close();
        }

        /// <summary>Back to the black disc: the player fell before it was free.</summary>
        public void Close()
        {
            Draw(0f, 0f, 1f);
            glow.enabled = false;
            stream.Clear();
        }

        private void Draw(float crack, float alpha, float size)
        {
            disc.enabled = alpha > 0f;
            disc.GetPropertyBlock(_block);
            _block.SetFloat(CrackId, crack);
            _block.SetFloat(AlphaId, alpha);
            disc.SetPropertyBlock(_block);
            disc.transform.localScale = _size * size;
        }

        public IEnumerator Crack()
        {
            context.Play(crackCue, transform.position);
            glow.enabled = true;
            float next = 0f;
            for (float t = 0f; t < crackSeconds; t += Time.deltaTime)
            {
                float k = t / crackSeconds;
                // It breaks in jerks, not evenly.
                float jerk = Mathf.Lerp(Mathf.Floor(k * 5f) / 5f, k, .35f);
                Draw(Mathf.Max(.02f, jerk * .92f), Mathf.Clamp01(k * 8f), 1f + .03f * Mathf.Sin(Time.time * 40f) * k);
                glow.intensity = power * jerk * jerk;
                if (t >= next)
                {
                    next += crackSeconds / 5f;
                    context.Shake(transform.position, .5f + k, true);
                    splinters.Emit(14 + (int)(k * 30f));
                }
                yield return null;
            }
            splinters.Emit(120);
            context.Shake(transform.position, 1.8f, true);
            Draw(1f, 1f, 1f);
        }

        /// <param name="arrived">Told how much of the light has reached the lamp, 0 to 1.</param>
        public IEnumerator Pour(HandLamp lamp, Action<float> arrived)
        {
            context.Play(pourCue, context.Player.position);
            var born = new float[motes];
            var from = new Vector3[motes];
            var by = new Vector3[motes];
            var size = new float[motes];
            float last = pourSeconds - flight;
            for (int i = 0; i < motes; i++)
            {
                born[i] = last * Mathf.Pow(i / (float)motes, .8f);
                Vector2 r = UnityEngine.Random.insideUnitCircle * (_size.x * .24f);
                from[i] = transform.position + transform.right * r.x + transform.up * r.y;
                by[i] = UnityEngine.Random.onUnitSphere * bend;
                size[i] = UnityEngine.Random.Range(moteSize.x, moteSize.y);
            }
            for (float t = 0f; t < pourSeconds; t += Time.deltaTime)
            {
                int n = 0;
                Vector3 goal = lamp.Wick;
                for (int i = 0; i < motes; i++)
                {
                    float k = (t - born[i]) / flight;
                    if (k is < 0f or > 1f) continue;
                    float s = k * k * (3f - 2f * k), u = 1f - s;
                    Vector3 middle = Vector3.Lerp(from[i], goal, .45f) + by[i];
                    Vector3 at = from[i] * (u * u) + middle * (2f * u * s) + goal * (s * s);
                    _drawn[n].position = at;
                    _drawn[n].velocity = ((middle - from[i]) * u + (goal - middle) * s) * (2f / flight);
                    _drawn[n].startSize = size[i] * Mathf.Lerp(1f, .16f, s);
                    Color c = tone.Evaluate(s);
                    c.a = Mathf.Min(1f, k * 8f);
                    _drawn[n].startColor = c;
                    _drawn[n].startLifetime = 2f;
                    _drawn[n].remainingLifetime = 1f;
                    n++;
                }
                stream.SetParticles(_drawn, n);
                float gone = Mathf.InverseLerp(0f, last, t);
                Draw(1f, 1f, Mathf.Lerp(1f, .05f, gone * gone));
                glow.intensity = power * (1f - gone * .92f);
                arrived(Mathf.InverseLerp(flight * .8f, pourSeconds, t));
                yield return null;
            }
            stream.Clear();
            Draw(0f, 0f, 1f);
            glow.enabled = false;
            arrived(1f);
        }
    }
}
