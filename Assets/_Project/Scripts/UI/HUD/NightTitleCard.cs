using SonKandil.Combat;
using SonKandil.Waves;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NightTitleCard : MonoBehaviour
    {
        [System.Serializable]
        private struct Entry
        {
            public string title;
            public string subtitle;
        }

        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private TMP_Text title, subtitle;
        [SerializeField, Min(0.1f)] private float duration = 2.4f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.18f;
        [SerializeField] private Entry[] nights =
        {
            new Entry { title = "Birinci Gece", subtitle = "Kervanın peşinde Karakoncoloslar var." },
            new Entry { title = "İkinci Gece", subtitle = "Ustalar yolda. Gulyabani kum tepelerinden iniyor." },
            new Entry { title = "Üçüncü Gece", subtitle = "Kadınlar yolda. Al karısı su başında bekliyor." },
            new Entry { title = "Dördüncü Gece", subtitle = "Askerler dönüyor. Bozkır bu gece hiç susmuyor." },
            new Entry { title = "Beşinci Gece", subtitle = "Son kervan yolda. Dağın ardında tek bir göz açıldı." }
        };

        [SerializeField, Min(0)] private float fadeInSeconds = .15f;
        [SerializeField] private CanvasGroup normalGroup;
        [SerializeField] private Health player, gate;
        [SerializeField] private Kandil kandil;
        [SerializeField] private BoolEventChannel cutsceneChannel, overlayOpenChannel;

        private CanvasGroup _group;
        private float _remaining;
        private bool _overlay;

        private void Awake()
        {
            TryGetComponent(out _group);
            _group.blocksRaycasts = _group.interactable = false;
            StopCard();
        }

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            if (player != null) player.Damaged += OnDamage;
            if (gate != null) gate.Damaged += OnDamage;
            if (kandil != null) kandil.SnuffedChanged += Interrupt;
            if (cutsceneChannel != null) cutsceneChannel.Raised += Interrupt;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised += OnOverlay;
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            if (player != null) player.Damaged -= OnDamage;
            if (gate != null) gate.Damaged -= OnDamage;
            if (kandil != null) kandil.SnuffedChanged -= Interrupt;
            if (cutsceneChannel != null) cutsceneChannel.Raised -= Interrupt;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised -= OnOverlay;
            StopCard();
        }

        private void OnDamage(DamageInfo _) => StopCard();
        private void OnOverlay(bool open) { _overlay = open; Interrupt(open); }
        private void Interrupt(bool active) { if (active) StopCard(); }

        private void StopCard()
        {
            _remaining = _group.alpha = 0;
            if (normalGroup != null) normalGroup.alpha = 1;
        }

        private void OnState(GameStateChange change)
        {
            StopCard();
            // An open shop closes itself on the same state change, possibly after this handler ran.
            if (change.Current == GameState.Night) _overlay = false;
            int i = change.NightIndex;
            if (change.Current != GameState.Night || change.Paused || change.Endless ||
                change.Previous == change.Current || _overlay || CutsceneState.IsPlaying(cutsceneChannel) ||
                (kandil != null && kandil.IsSnuffed) || i < 0 || i >= nights.Length) return;
            title.text = nights[i].title;
            subtitle.text = nights[i].subtitle;
            if (normalGroup != null) normalGroup.alpha = 0;
            _remaining = fadeInSeconds + duration + fadeSeconds;
        }

        private void Update()
        {
            if (_remaining <= 0) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0) { StopCard(); return; }
            float elapsed = fadeInSeconds + duration + fadeSeconds - _remaining;
            float outgoing = _remaining < fadeSeconds ? _remaining / fadeSeconds : 1;
            _group.alpha = elapsed < fadeInSeconds ? Mathf.Clamp01(elapsed / fadeInSeconds) : outgoing;
            if (normalGroup != null) normalGroup.alpha = 1 - outgoing;
        }
    }
}
