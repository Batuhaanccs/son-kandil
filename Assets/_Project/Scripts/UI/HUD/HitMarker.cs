using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Flashes the hit marker around the crosshair and plays crisp audio confirmation when the
    /// tracked source deals damage: white for a hit, yellow for a critical, red for a kill.
    /// </summary>
    public sealed class HitMarker : MonoBehaviour
    {
        [SerializeField] private DamageEventChannel damageChannel;
        [Tooltip("Only damage dealt by this object shows a marker (the player).")]
        [SerializeField] private GameObject trackedSource;
        [SerializeField] private CanvasGroup marker;
        [SerializeField] private UnityEngine.UI.Graphic[] tintTargets;
        [SerializeField, Min(0.01f)] private float duration = 0.16f;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private Color criticalColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color killColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField, Min(1)] private float punchScale = 1.4f;
        [SerializeField, Min(1)] private float killPunchScale = 1.8f;

        [Header("Audio Confirmation")]
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip criticalClip;
        [SerializeField] private AudioClip killClip;
        [SerializeField, Range(0f, 1f)] private float hitVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float criticalVolume = 0.58f;
        [SerializeField, Range(0f, 1f)] private float killVolume = 0.65f;
        [SerializeField, Min(0.01f)] private float minSoundInterval = 0.045f;

        private float _remaining;
        private float _activePunch = 1.4f;
        private int _currentPriority; // 1 = hit, 2 = crit, 3 = kill
        private float _lastSoundTime = float.NegativeInfinity;
        private int _lastSoundPriority;
        private AudioSource _audio;
        private static AudioClip _fallbackHit;
        private static AudioClip _fallbackCrit;
        private static AudioClip _fallbackKill;

        private void Awake()
        {
            if (marker != null) marker.alpha = 0f;
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _audio.ignoreListenerPause = false;
            EnsureFallbackClips();
        }

        private void OnEnable()
        {
            if (damageChannel != null) damageChannel.Raised += OnDamage;
        }

        private void OnDisable()
        {
            if (damageChannel != null) damageChannel.Raised -= OnDamage;
        }

        private void OnDamage(DamageReport report)
        {
            if (trackedSource != null && report.Source != trackedSource) return;

            int priority = report.Killed ? 3 : report.IsCritical ? 2 : 1;
            // Preserve a higher-priority flash (e.g. kill or crit) from the same shotgun blast.
            if (_remaining <= 0f || priority >= _currentPriority || _remaining < duration * 0.5f)
            {
                _currentPriority = priority;
                Color c = report.Killed ? killColor : report.IsCritical ? criticalColor : hitColor;
                foreach (var g in tintTargets)
                    if (g != null) g.color = c;
                _activePunch = report.Killed ? killPunchScale : report.IsCritical ? Mathf.Lerp(punchScale, killPunchScale, 0.5f) : punchScale;
                _remaining = report.Killed ? duration * 1.25f : duration;
            }

            PlayConfirmation(priority);
        }

        private void PlayConfirmation(int priority)
        {
            if (_audio == null) return;
            float now = Time.unscaledTime;
            bool inWindow = now - _lastSoundTime < minSoundInterval;
            if (inWindow && priority <= _lastSoundPriority) return;

            _lastSoundTime = now;
            _lastSoundPriority = priority;

            AudioClip clip = priority == 3 ? (killClip != null ? killClip : _fallbackKill)
                : priority == 2 ? (criticalClip != null ? criticalClip : _fallbackCrit)
                : (hitClip != null ? hitClip : _fallbackHit);
            float vol = priority == 3 ? killVolume : priority == 2 ? criticalVolume : hitVolume;
            if (clip == null) return;

            _audio.pitch = priority == 3 ? Random.Range(0.96f, 1.04f)
                : priority == 2 ? Random.Range(1.02f, 1.1f)
                : Random.Range(0.93f, 1.07f);
            _audio.PlayOneShot(clip, vol);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining = Mathf.Max(0f, _remaining - Time.unscaledDeltaTime);
            float t = Mathf.Clamp01(_remaining / duration);
            if (marker != null)
            {
                marker.alpha = t;
                marker.transform.localScale = Vector3.one * Mathf.Lerp(1f, _activePunch, t);
            }
            if (_remaining <= 0f) _currentPriority = 0;
        }

        private static void EnsureFallbackClips()
        {
            if (_fallbackHit == null) _fallbackHit = BuildHitClip();
            if (_fallbackCrit == null) _fallbackCrit = BuildCritClip();
            if (_fallbackKill == null) _fallbackKill = BuildKillClip();
        }

        private static AudioClip BuildHitClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 0.045f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 85f);
                float freq = Mathf.Lerp(1850f, 820f, (float)i / len);
                float click = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                            + Mathf.Sin(2f * Mathf.PI * (freq * 1.5f) * t) * 0.25f;
                data[i] = Mathf.Clamp(click * env, -1f, 1f);
            }
            var clip = AudioClip.Create("HitConfirm", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildCritClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 0.095f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 38f);
                float tone = Mathf.Sin(2f * Mathf.PI * 2200f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 3300f * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * 1100f * t) * 0.2f;
                data[i] = Mathf.Clamp(tone * env, -1f, 1f);
            }
            var clip = AudioClip.Create("CritConfirm", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildKillClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 0.14f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float envLow = Mathf.Exp(-t * 28f);
                float envHigh = Mathf.Exp(-t * 42f);
                float thumpFreq = Mathf.Lerp(260f, 95f, Mathf.Clamp01(t * 14f));
                float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * envLow * 0.72f;
                float chime = (Mathf.Sin(2f * Mathf.PI * 1560f * t) * 0.32f
                             + Mathf.Sin(2f * Mathf.PI * 2340f * t) * 0.2f) * envHigh;
                data[i] = Mathf.Clamp(thump + chime, -1f, 1f);
            }
            var clip = AudioClip.Create("KillConfirm", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
