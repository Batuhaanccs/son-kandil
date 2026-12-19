using System;
using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// When the kandil catches, the fires of the caravanserai answer it: a wave runs outwards from the
    /// kandil, and each torch and brazier first draws in (dims, as if the kandil pulled its breath)
    /// and then flares up before settling. Lights with a <see cref="LightFlicker"/> are scaled through
    /// it; plain lights are driven directly. Purely visual, started by the ignited event.
    /// </summary>
    public sealed class IgnitionWave : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel ignited;
        [Tooltip("Where the wave starts (the kandil).")]
        [SerializeField] private Transform origin;
        [Tooltip("Courtyard and wall fires that answer the kandil.")]
        [SerializeField] private Light[] lights = Array.Empty<Light>();
        [Tooltip("Metres per second the wave travels.")]
        [SerializeField, Min(1f)] private float speed = 28f;
        [Tooltip("Intensity multiplier over each light's own answer (time in seconds → multiplier).")]
        [SerializeField] private AnimationCurve response = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.12f, 0.2f), new Keyframe(0.3f, 2.6f), new Keyframe(1.2f, 1f));

        private float[] _delays;
        private float[] _bases;
        private LightFlicker[] _flickers;
        private float _startedAt = -1f;
        private float _duration;

        private void Awake()
        {
            _delays = new float[lights.Length];
            _bases = new float[lights.Length];
            _flickers = new LightFlicker[lights.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lights[i].TryGetComponent(out _flickers[i]);
                _bases[i] = lights[i].intensity;
            }
            _duration = response.length > 0 ? response[response.length - 1].time : 0f;
        }

        private void OnEnable() => ignited.Raised += Begin;
        private void OnDisable()
        {
            ignited.Raised -= Begin;
            if (_startedAt >= 0f) Apply(float.MaxValue);
        }

        private void Begin()
        {
            Vector3 o = origin != null ? origin.position : transform.position;
            float last = 0f;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                _delays[i] = Vector3.Distance(o, lights[i].transform.position) / speed;
                if (_flickers[i] == null) _bases[i] = lights[i].intensity;
                last = Mathf.Max(last, _delays[i]);
            }
            _startedAt = Time.time;
            _duration = last + (response.length > 0 ? response[response.length - 1].time : 0f);
        }

        private void Update()
        {
            if (_startedAt < 0f) return;
            float t = Time.time - _startedAt;
            Apply(t);
            if (t > _duration) _startedAt = -1f;
        }

        private void Apply(float t)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                float local = t - _delays[i];
                float m = local <= 0f || t == float.MaxValue ? 1f : response.Evaluate(local);
                if (_flickers[i] != null) _flickers[i].Multiplier = m;
                else lights[i].intensity = _bases[i] * m;
            }
        }
    }
}
