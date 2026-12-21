using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Flashes the hit marker around the crosshair and plays one confirmation when the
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
        [SerializeField] private SoundEventChannel sounds;
        [SerializeField] private SoundCue hitCue;
        [SerializeField] private SoundCue criticalCue;
        [SerializeField] private SoundCue killCue;
        [SerializeField, Min(0f)] private float minSoundInterval = 0.1f;

        private float _remaining;
        private float _activePunch = 1.4f;
        private int _currentPriority; // 1 = hit, 2 = crit, 3 = kill
        private int _pendingSound;
        private float _nextSoundTime;

        private void Awake()
        {
            if (marker != null) marker.alpha = 0f;
        }

        private void OnEnable()
        {
            if (damageChannel != null) damageChannel.Raised += OnDamage;
        }

        private void OnDisable()
        {
            if (damageChannel != null) damageChannel.Raised -= OnDamage;
            _pendingSound = 0;
            _nextSoundTime = 0f;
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

            // A single blast can hit several targets. Keep only the strongest result this frame.
            _pendingSound = Mathf.Max(_pendingSound, priority);
        }

        private void LateUpdate()
        {
            if (_pendingSound == 0) return;
            int priority = _pendingSound;
            _pendingSound = 0;
            if (sounds == null || Time.unscaledTime < _nextSoundTime) return;

            var cue = priority == 3 ? killCue : priority == 2 ? criticalCue : hitCue;
            sounds.Play(cue, Vector3.zero);
            _nextSoundTime = Time.unscaledTime + minSoundInterval;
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
    }
}
