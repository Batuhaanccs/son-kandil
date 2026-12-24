using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The throne hall answers its lord: its lights and air change with every phase and turn golden when he falls.</summary>
    public sealed class HallMood : MonoBehaviour
    {
        [Serializable]
        public struct Mood
        {
            public Color light, fog;
            [Min(0)] public float strength;
            [Tooltip("Share of the chapter's ambient light that stays.")]
            [Range(0, 2)] public float ambient;
            [Range(0, 1)] public float blend;
            [Min(0)] public float density;
        }

        [SerializeField] private JourneyContext context;
        [SerializeField] private Light[] lights = Array.Empty<Light>();
        [Tooltip("One per phase of the lord.")]
        [SerializeField] private Mood[] phases = Array.Empty<Mood>();
        [SerializeField] private Mood after;
        [SerializeField, Min(.1f)] private float seconds = 1.4f;

        private Color[] _colors;
        private float[] _powers;
        private Color _fog, _sky, _equator, _ground;
        private float _density, _k = 1f;
        private Mood _from, _to, _now;
        private Lord _lord;
        private bool _fallen;

        private void Awake()
        {
            _colors = Array.ConvertAll(lights, l => l.color);
            _powers = Array.ConvertAll(lights, l => l.intensity);
            _fog = RenderSettings.fogColor;
            _density = RenderSettings.fogDensity;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _from = _to = _now = Rest;
        }

        private Mood Rest => new() { light = Color.white, fog = _fog, strength = 1f, ambient = 1f, blend = 0f, density = _density };

        private void OnEnable()
        {
            context.LordRose += OnRose;
            context.LordTurned += OnTurned;
            context.LordFell += OnFell;
        }

        private void OnDisable()
        {
            context.LordRose -= OnRose;
            context.LordTurned -= OnTurned;
            context.LordFell -= OnFell;
        }

        private void OnRose(Lord lord) { _lord = lord; _fallen = false; Turn(phases.Length > 0 ? phases[0] : Rest); }
        private void OnTurned(Lord lord, int phase) { if (phase < phases.Length) Turn(phases[phase]); }
        private void OnFell(Lord lord) { _fallen = true; Turn(after); }

        private void Turn(Mood mood)
        {
            _from = _now;
            _to = mood;
            _k = 0f;
        }

        private void Update()
        {
            // The player fell and the lord went back to his seat: so does the light.
            if ((_lord == null || !_lord.IsPresent) && !_fallen && (_to.strength != 1f || _to.ambient != 1f)) Turn(Rest);
            if (_k >= 1f) return;
            _k = Mathf.MoveTowards(_k, 1f, Time.deltaTime / seconds);
            float s = Mathf.SmoothStep(0f, 1f, _k);
            _now = new Mood
            {
                light = Color.Lerp(_from.light, _to.light, s), fog = Color.Lerp(_from.fog, _to.fog, s), strength = Mathf.Lerp(_from.strength, _to.strength, s),
                ambient = Mathf.Lerp(_from.ambient, _to.ambient, s), blend = Mathf.Lerp(_from.blend, _to.blend, s), density = Mathf.Lerp(_from.density, _to.density, s)
            };
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].color = Color.Lerp(_colors[i], _now.light, _now.blend);
                lights[i].intensity = _powers[i] * _now.strength;
            }
            RenderSettings.fogColor = _now.fog;
            RenderSettings.fogDensity = _now.density;
            RenderSettings.ambientSkyColor = _sky * _now.ambient;
            RenderSettings.ambientEquatorColor = _equator * _now.ambient;
            RenderSettings.ambientGroundColor = _ground * _now.ambient;
        }
    }
}
