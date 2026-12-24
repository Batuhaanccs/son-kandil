using System;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Remembers where the light of the sun has touched the dead steppe. A map seen from above is painted
    /// around the lamp a few times a second and never fades; the ground, the plants, the trees and the
    /// springs all read it, so everything wakes up behind the watchman.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class LivingLand : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private SunLamp sun;
        [Tooltip("The land from above: x, z of the corner and its size in metres.")]
        [SerializeField] private Rect area = new(-66f, -180f, 132f, 430f);
        [SerializeField, Min(.1f)] private float metresPerTexel = .5f;
        [Tooltip("What the ash turns into.")]
        [SerializeField] private Texture2D meadow;
        [SerializeField, Min(.5f)] private float meadowScale = 5f;

        [Header("The lamp")]
        [SerializeField, Min(1)] private float radius = 11f;
        [SerializeField, Min(.1f)] private float secondsToWake = 1.2f;
        [Tooltip("A burst of the lamp wakes the land this far, for so long.")]
        [SerializeField, Min(0)] private float burstRadius = 20f, burstSeconds = .9f;
        [SerializeField, Range(1, 60)] private int paintsPerSecond = 15;

        [Header("Voice")]
        [SerializeField] private SoundCue growCue;
        [Tooltip("Heard each time so many square metres have come to life.")]
        [SerializeField, Min(1)] private float voiceEvery = 260f;

        private const string Keyword = "_WAKE";
        private static readonly int MapId = Shader.PropertyToID("_WakeMap"), RectId = Shader.PropertyToID("_WakeRect"), WaveId = Shader.PropertyToID("_WakeWave"),
            LampId = Shader.PropertyToID("_WakeLamp"), MeadowId = Shader.PropertyToID("_WakeMeadow"), ScaleId = Shader.PropertyToID("_WakeMeadowScale");

        private const float WaveEdge = 16f;
        private float[] _life;
        private byte[] _bytes;
        private Texture2D _map;
        private int _w, _h;
        private float _next, _burstUntil, _unheard;
        private Vector3 _waveFrom;
        private float _wave;

        /// <summary>Square metres that live.</summary>
        public float Living { get; private set; }

        private void Awake()
        {
            _w = Mathf.CeilToInt(area.width / metresPerTexel);
            _h = Mathf.CeilToInt(area.height / metresPerTexel);
            _life = new float[_w * _h];
            _bytes = new byte[_w * _h];
            _map = new Texture2D(_w, _h, TextureFormat.R8, false, true) { name = "WakeMap", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _map.SetPixelData(_bytes, 0);
            _map.Apply(false);
            Shader.SetGlobalTexture(MapId, _map);
            Shader.SetGlobalTexture(MeadowId, meadow);
            Shader.SetGlobalFloat(ScaleId, meadowScale);
            Shader.SetGlobalVector(RectId, new Vector4(area.x, area.y, 1f / (_w * metresPerTexel), 1f / (_h * metresPerTexel)));
            Shader.SetGlobalVector(WaveId, Vector4.zero);
        }

        private void OnEnable()
        {
            Shader.EnableKeyword(Keyword);
            context.Lamp.Burst += OnBurst;
        }

        private void OnDisable()
        {
            Shader.DisableKeyword(Keyword);
            context.Lamp.Burst -= OnBurst;
        }

        private void OnDestroy()
        {
            if (_map != null) Destroy(_map);
        }

        private void OnBurst() => _burstUntil = Time.time + burstSeconds;

        /// <summary>How alive the land is here, 0 to 1.</summary>
        public float At(Vector3 place)
        {
            float wave = Mathf.Clamp01((_wave - Flat(place - _waveFrom)) / WaveEdge);
            int x = (int)((place.x - area.x) / metresPerTexel), z = (int)((place.z - area.y) / metresPerTexel);
            return x < 0 || z < 0 || x >= _w || z >= _h ? wave : Mathf.Max(wave, _life[z * _w + x]);
        }

        /// <summary>The wave of the morning: everything within this distance lives, no matter what stands between.</summary>
        public void Wave(Vector3 from, float reach)
        {
            _waveFrom = from;
            _wave = reach;
            Shader.SetGlobalVector(WaveId, new Vector4(from.x, from.z, reach, 1f / WaveEdge));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 lamp = context.Player.position;
            Shader.SetGlobalVector(LampId, new Vector4(lamp.x, lamp.y, lamp.z, sun.IsLit ? 1f : 0f));
            if (dt <= 0f || !sun.IsLit || Time.time < _next) return;
            float passed = Mathf.Min(.2f, 1f / paintsPerSecond + Time.time - _next);
            _next = Time.time + 1f / paintsPerSecond;
            Paint(lamp, Time.time < _burstUntil ? burstRadius : radius, passed / (Time.time < _burstUntil ? secondsToWake * .4f : secondsToWake));
            if (_unheard < voiceEvery) return;
            _unheard = 0f;
            context.Play(growCue, lamp, .55f);
        }

        private void Paint(Vector3 at, float reach, float amount)
        {
            float cx = (at.x - area.x) / metresPerTexel, cz = (at.z - area.y) / metresPerTexel, r = reach / metresPerTexel;
            int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(_w - 1, (int)(cx + r)), z0 = Mathf.Max(0, (int)(cz - r)), z1 = Mathf.Min(_h - 1, (int)(cz + r));
            float metres = metresPerTexel * metresPerTexel, gained = 0f;
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = z * _w + x;
                float was = _life[i];
                if (was >= 1f) continue;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / r;
                if (d >= 1f) continue;
                // The middle wakes first; the outermost metre stays half asleep, so the edge is never a circle.
                float most = Mathf.Clamp01((1f - d) * 5f);
                if (was >= most) continue;
                float now = Mathf.Min(most, was + amount * Mathf.Lerp(.35f, 1.6f, 1f - d));
                _life[i] = now;
                _bytes[i] = (byte)(now * 255f);
                gained += now - was;
            }
            if (gained <= 0f) return;
            Living += gained * metres;
            _unheard += gained * metres;
            _map.SetPixelData(_bytes, 0);
            _map.Apply(false);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
