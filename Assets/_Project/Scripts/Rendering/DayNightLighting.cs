using SonKandil.Core.Omens;
using SonKandil.Core.GameFlow;
using UnityEngine;
using UnityEngine.Rendering;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Drives the time-of-day look from the game state channel: warm afternoon while the player
    /// prepares, moonlight during the night, a pink-gold sunrise at dawn. Blends every lighting value
    /// (directional light, trilight ambient, fog, procedural sky) between <see cref="LightingPreset"/>
    /// assets, so a phase change reads as time passing instead of a hard cut.
    /// Works on a runtime copy of the sky material, so the asset on disk never changes in Play mode.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightLighting : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private Light skyLight;
        [SerializeField] private Material skyMaterial;

        [Header("Presets")]
        [SerializeField] private LightingPreset menu;
        [SerializeField] private LightingPreset day;
        [SerializeField] private LightingPreset night;
        [SerializeField] private LightingPreset dawn;

        [Tooltip("Seconds to blend from one preset to the next.")]
        [SerializeField, Min(0f)] private float transitionSeconds = 4f;

        [System.Serializable]
        private struct OmenLook
        {
            public NightOmen omen;
            [Tooltip("Replaces the night preset under this omen.")]
            public LightingPreset night;
            [Tooltip("Optional: the look during the omen's peak (eclipse).")]
            public LightingPreset peak;
            [Tooltip("Seconds to blend into and out of the peak.")]
            [Min(0f)] public float peakBlendSeconds;
        }

        [Header("Omens")]
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private OmenLook[] omenLooks = System.Array.Empty<OmenLook>();

        private static readonly int ZenithId = Shader.PropertyToID("_ZenithColor");
        private static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
        private static readonly int GroundId = Shader.PropertyToID("_GroundColor");
        private static readonly int GlowId = Shader.PropertyToID("_HorizonGlow");
        private static readonly int StarsId = Shader.PropertyToID("_StarBrightness");
        private static readonly int DiscDirId = Shader.PropertyToID("_MoonDirection");
        private static readonly int DiscColorId = Shader.PropertyToID("_MoonColor");
        private static readonly int DiscSizeId = Shader.PropertyToID("_MoonSize");
        private static readonly int DiscHaloId = Shader.PropertyToID("_MoonHalo");
        private static readonly int CloudDensityId = Shader.PropertyToID("_CloudDensity");
        private static readonly int CloudSpeedId = Shader.PropertyToID("_CloudSpeed");
        private static readonly int EclipseId = Shader.PropertyToID("_Eclipse");

        private Material _skyInstance;
        private Material _skyOriginal;
        private LightingPreset _from;
        private LightingPreset _to;
        private float _t = 1f;
        private float _blendSeconds;
        private bool _receivedState;
        private GameState _state;
        private bool _paused;

        private void OnEnable()
        {
            _blendSeconds = transitionSeconds;
            if (omenChannel != null) omenChannel.Raised += OnOmen;
            if (skyMaterial != null)
            {
                _skyOriginal = RenderSettings.skybox;
                _skyInstance = new Material(skyMaterial) { name = skyMaterial.name + " (runtime)" };
                RenderSettings.skybox = _skyInstance;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;

            LightingPreset start = night;
            if (stateChannel != null)
            {
                stateChannel.Raised += OnStateChanged;
                if (stateChannel.HasValue)
                {
                    _state = stateChannel.Last.Current;
                    var current = PresetFor(_state);
                    if (current != null) start = current;
                    _receivedState = true;
                }
            }
            Snap(start);
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            if (_from != null && _from.hideFlags == HideFlags.DontSave) Destroy(_from);
            _from = null;
            _to = null;
            _receivedState = false;
            if (_skyInstance != null)
            {
                if (RenderSettings.skybox == _skyInstance) RenderSettings.skybox = _skyOriginal;
                Destroy(_skyInstance);
            }
        }

        private LightingPreset PresetFor(GameState state)
        {
            switch (state)
            {
                case GameState.Prep: return day;
                case GameState.Night: return NightPreset();
                case GameState.Dawn:
                case GameState.Win: return dawn;
                // The base night, not the omen's: the omen is cleared on the same state change and
                // listeners run in no fixed order.
                case GameState.Lose: return night;
                default: return menu != null ? menu : night;
            }
        }

        /// <summary>The night look under the current omen (its peak look while the peak lasts).</summary>
        private LightingPreset NightPreset()
        {
            if (omenChannel == null || omenChannel.Current == null) return night;
            foreach (OmenLook look in omenLooks)
            {
                if (look.omen != omenChannel.Current) continue;
                if (omenChannel.InPeak && look.peak != null) return look.peak;
                return look.night != null ? look.night : night;
            }
            return night;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (_state != GameState.Night) return;
            float seconds = transitionSeconds;
            if (signal.Type == OmenSignalType.PeakBegin || signal.Type == OmenSignalType.PeakEnd)
            {
                foreach (OmenLook look in omenLooks)
                    if (look.omen == signal.Omen && look.peakBlendSeconds > 0f) seconds = look.peakBlendSeconds;
            }
            else if (signal.Type != OmenSignalType.Begin) return;
            BlendTo(NightPreset(), seconds);
        }

        private void BlendTo(LightingPreset target, float seconds)
        {
            if (target == null || target == _to) return;
            // Start from wherever the current blend has got to, so quick changes never pop.
            var captured = Capture();
            if (_from != null && _from.hideFlags == HideFlags.DontSave) Destroy(_from);
            _from = captured;
            _to = target;
            _t = 0f;
            _blendSeconds = seconds;
        }

        private void OnStateChanged(GameStateChange change)
        {
            _state = change.Current;
            _paused = change.Paused;
            var target = PresetFor(change.Current);
            if (target == null) return;
            // The first state of a session (boot -> menu, or a scene reload on restart) appears
            // instantly; only later changes are played as time passing.
            if (!_receivedState || change.Previous == GameState.Boot)
            {
                _receivedState = true;
                if (_from != null && _from.hideFlags == HideFlags.DontSave) Destroy(_from);
                Snap(target);
                return;
            }
            if (target == _to) return;
            // Start from wherever the current blend has got to, so quick state changes never pop.
            var captured = Capture();
            if (_from != null && _from.hideFlags == HideFlags.DontSave) Destroy(_from);
            _from = captured;
            _to = target;
            _t = 0f;
            _blendSeconds = transitionSeconds;
        }

        private void Snap(LightingPreset preset)
        {
            if (preset == null) return;
            _from = preset;
            _to = preset;
            _t = 1f;
            Apply(preset, preset, 1f);
        }

        private void Update()
        {
            if (_to == null || _t >= 1f) return;
            // The pause menu freezes the night's sky (an eclipse must not finish behind it).
            if (_paused && _state == GameState.Night) return;
            // Unscaled: the sky keeps turning while the dawn summary pauses gameplay.
            _t = _blendSeconds <= 0f ? 1f : Mathf.Min(1f, _t + Time.unscaledDeltaTime / _blendSeconds);
            Apply(_from, _to, Mathf.SmoothStep(0f, 1f, _t));
        }

        /// <summary>Snapshot of the values currently on screen, used as the start of a new blend.</summary>
        private LightingPreset Capture()
        {
            var p = ScriptableObject.CreateInstance<LightingPreset>();
            p.hideFlags = HideFlags.DontSave;
            if (skyLight != null)
            {
                p.lightColor = skyLight.color;
                p.lightIntensity = skyLight.intensity;
                var e = skyLight.transform.eulerAngles;
                p.lightAngles = new Vector2(e.x, e.y);
            }
            p.ambientSky = RenderSettings.ambientSkyColor;
            p.ambientEquator = RenderSettings.ambientEquatorColor;
            p.ambientGround = RenderSettings.ambientGroundColor;
            p.fogColor = RenderSettings.fogColor;
            p.fogDensity = RenderSettings.fogDensity;
            if (_skyInstance != null)
            {
                p.zenith = _skyInstance.GetColor(ZenithId);
                p.horizon = _skyInstance.GetColor(HorizonId);
                p.horizonGlow = _skyInstance.GetColor(GlowId);
                p.starBrightness = _skyInstance.GetFloat(StarsId);
                p.discColor = _skyInstance.GetColor(DiscColorId);
                p.discSize = _skyInstance.GetFloat(DiscSizeId);
                p.discHalo = _skyInstance.GetFloat(DiscHaloId);
                p.cloudDensity = _skyInstance.GetFloat(CloudDensityId);
                p.cloudSpeed = _skyInstance.GetFloat(CloudSpeedId);
                p.eclipse = _skyInstance.GetFloat(EclipseId);
            }
            return p;
        }

        private void Apply(LightingPreset a, LightingPreset b, float k)
        {
            if (skyLight != null)
            {
                skyLight.color = Color.Lerp(a.lightColor, b.lightColor, k);
                skyLight.intensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, k);
                var angles = new Vector2(Mathf.LerpAngle(a.lightAngles.x, b.lightAngles.x, k), Mathf.LerpAngle(a.lightAngles.y, b.lightAngles.y, k));
                skyLight.transform.rotation = Quaternion.Euler(angles.x, angles.y, 0f);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(a.ambientSky, b.ambientSky, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.ambientEquator, b.ambientEquator, k);
            RenderSettings.ambientGroundColor = Color.Lerp(a.ambientGround, b.ambientGround, k);
            RenderSettings.fogColor = Color.Lerp(a.fogColor, b.fogColor, k);
            RenderSettings.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, k);

            if (_skyInstance == null) return;
            var horizon = Color.Lerp(a.horizon, b.horizon, k);
            _skyInstance.SetColor(ZenithId, Color.Lerp(a.zenith, b.zenith, k));
            _skyInstance.SetColor(HorizonId, horizon);
            _skyInstance.SetColor(GroundId, Color.Lerp(horizon, RenderSettings.fogColor, 0.6f) * 0.7f);
            _skyInstance.SetColor(GlowId, Color.Lerp(a.horizonGlow, b.horizonGlow, k));
            _skyInstance.SetFloat(StarsId, Mathf.Lerp(a.starBrightness, b.starBrightness, k));
            _skyInstance.SetColor(DiscColorId, Color.Lerp(a.discColor, b.discColor, k));
            _skyInstance.SetFloat(DiscSizeId, Mathf.Lerp(a.discSize, b.discSize, k));
            _skyInstance.SetFloat(DiscHaloId, Mathf.Lerp(a.discHalo, b.discHalo, k));
            _skyInstance.SetFloat(CloudDensityId, Mathf.Lerp(a.cloudDensity, b.cloudDensity, k));
            _skyInstance.SetFloat(CloudSpeedId, Mathf.Lerp(a.cloudSpeed, b.cloudSpeed, k));
            _skyInstance.SetFloat(EclipseId, Mathf.Lerp(a.eclipse, b.eclipse, k));
            if (skyLight != null) _skyInstance.SetVector(DiscDirId, -skyLight.transform.forward);
        }
    }
}
