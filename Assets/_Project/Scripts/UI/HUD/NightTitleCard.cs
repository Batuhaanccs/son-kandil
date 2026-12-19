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
        [SerializeField, Min(0.1f)] private float duration = 3f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.45f;
        [SerializeField] private Entry[] nights =
        {
            new Entry { title = "Birinci Gece", subtitle = "Bir kervan yolda. Ardında Karakoncolos sürüsü." },
            new Entry { title = "İkinci Gece", subtitle = "Ustalar yolda. Gulyabani kum tepelerinden iniyor." },
            new Entry { title = "Üçüncü Gece", subtitle = "Kadınlar yolda. Al karısı su başında bekliyor." },
            new Entry { title = "Dördüncü Gece", subtitle = "Askerler dönüyor. Bozkır bu gece hiç susmuyor." },
            new Entry { title = "Beşinci Gece", subtitle = "Son kervan yolda. Dağın ardında tek bir göz açıldı." }
        };

        private CanvasGroup _group;
        private float _remaining;
        private bool _paused;

        private void Awake()
        {
            TryGetComponent(out _group);
            _group.blocksRaycasts = _group.interactable = false;
            _group.alpha = 0f;
        }

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnState;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
            _group.alpha = _remaining = 0f;
        }

        private void OnState(GameStateChange change)
        {
            _paused = change.Paused;
            if (change.Current != GameState.Night || _paused) _group.alpha = 0f;
            if (change.Current != GameState.Night) { _remaining = 0f; return; }
            if (_paused || change.Previous == change.Current || title == null || subtitle == null) return;
            int i = change.NightIndex;
            bool hasEntry = nights != null && i >= 0 && i < nights.Length;
            title.text = hasEntry ? nights[i].title : $"{i + 1}. Gece";
            subtitle.text = hasEntry ? nights[i].subtitle : "";
            _remaining = duration;
        }

        private void Update()
        {
            if (_paused || _remaining <= 0f) return;
            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            float fade = Mathf.Min(fadeSeconds, duration * 0.5f);
            float edge = Mathf.Min(duration - _remaining, _remaining);
            _group.alpha = fade > 0f ? Mathf.Clamp01(edge / fade) : (_remaining > 0f ? 1f : 0f);
        }
    }
}
