using SonKandil.Combat;
using SonKandil.Waves;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Omens;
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
        [SerializeField] private RunData run;
        [SerializeField] private TMP_Text title, subtitle;
        [SerializeField, Min(0.1f)] private float duration = 2.4f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.18f;
        [SerializeField] private Entry[] nights =
        {
            new Entry { title = "Birinci Gece", subtitle = "Kervanın peşinde Karakoncoloslar var." },
            new Entry { title = "İkinci Gece", subtitle = "Demir Tırnak kılık değiştirir. Yaklaşınca hızlanır." },
            new Entry { title = "Üçüncü Gece", subtitle = "Kıl Barak zırhlı. Başını hedef al." },
            new Entry { title = "Dördüncü Gece", subtitle = "Evren ateş saçar. Kapıya varmadan vur." },
            new Entry { title = "Beşinci Gece", subtitle = "Son kervan yolda. Dağın ardında tek bir göz açıldı." }
        };

        [SerializeField, Min(0)] private float fadeInSeconds = .15f;
        [SerializeField] private CanvasGroup normalGroup;
        [SerializeField] private Health player, gate;
        [SerializeField] private Kandil kandil;
        [SerializeField] private BoolEventChannel cutsceneChannel, overlayOpenChannel;

        [Header("Omen")]
        [SerializeField] private OmenEventChannel omenChannel;
        [Tooltip("Third line: the omen's name and what it means. Hidden on a calm night.")]
        [SerializeField] private TMP_Text omenLabel;
        [Tooltip("Shown and hidden with the omen line (its backing tab). Empty = the label itself.")]
        [SerializeField] private GameObject omenRoot;
        [Tooltip("Extra seconds the card stays up when the night has an omen to read.")]
        [SerializeField, Min(0f)] private float omenExtraSeconds = 1.8f;

        private CanvasGroup _group;
        private float _remaining;
        private float _total;
        private bool _omenShown;
        private bool _peakCard;
        private bool _overlay;

        public static bool IsCardVisible { get; private set; }
        public static bool IsOmenTabVisible { get; private set; }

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
            if (gate != null) gate.Damaged += OnGateDamage;
            if (kandil != null) kandil.SnuffedChanged += Interrupt;
            if (cutsceneChannel != null) cutsceneChannel.Raised += Interrupt;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised += OnOverlay;
            if (omenChannel != null) omenChannel.Raised += OnOmen;
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            if (player != null) player.Damaged -= OnDamage;
            if (gate != null) gate.Damaged -= OnGateDamage;
            if (kandil != null) kandil.SnuffedChanged -= Interrupt;
            if (cutsceneChannel != null) cutsceneChannel.Raised -= Interrupt;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised -= OnOverlay;
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            StopCard();
        }

        private void OnDamage(DamageInfo _) => StopCard();
        // The darkest-hour card arrives mid-fight; only the player's own wounds cut it short.
        private void OnGateDamage(DamageInfo _) { if (!_peakCard) StopCard(); }
        private void OnOverlay(bool open) { _overlay = open; Interrupt(open); }
        private void Interrupt(bool active) { if (active) StopCard(); }

        private void StopCard()
        {
            _remaining = _group.alpha = 0;
            IsCardVisible = false;
            IsOmenTabVisible = false;
            if (normalGroup != null) normalGroup.alpha = 1;
        }

        private void OnState(GameStateChange change)
        {
            StopCard();
            // An open shop closes itself on the same state change, possibly after this handler ran.
            if (change.Current == GameState.Night) _overlay = false;
            int i = change.NightIndex;
            if (change.Current != GameState.Night || change.Paused ||
                change.Previous == change.Current || _overlay || CutsceneState.IsPlaying(cutsceneChannel) ||
                (kandil != null && kandil.IsSnuffed) || i < 0) return;
            if (change.Endless)
            {
                int template = run != null ? run.TemplateIndex(i, true) : i;
                string line = template >= 0 && template < nights.Length
                    ? nights[template].subtitle : "Kervan şafağa kadar sana emanet.";
                if (run != null && run.HasTwinGiants(i, true))
                    line = "İki Tepegöz yolda. İkincisi geriden geliyor.";
                else if (run != null && template == run.nights.Length - 1)
                    line = "Dağın ardında tek bir göz açıldı.";
                int columns = run != null ? run.ColumnCount(i, true) : 0;
                if (columns > 0)
                    line = run.HasTwinGiants(i, true) ? $"İki Tepegöz ve {columns} ek kol." : $"Kuşatma başladı. {columns} ek kol yolda.";
                if (gate != null && gate.ArmorReduction > 0f)
                    Show($"Sonsuz · Gece {i + 1}", $"Zırh %{gate.ArmorReduction * 100f:0}  ·  {line}");
                else Show($"Sonsuz · Gece {i + 1}", line);
            }
            else
            {
                if (i >= nights.Length) return;
                Show(nights[i].title, nights[i].subtitle);
            }
            _peakCard = false;
            // The director may announce the omen before or after this handler runs.
            if (omenChannel != null) ShowOmen(omenChannel.Current);
        }

        private void Show(string titleText, string subtitleText)
        {
            title.text = titleText;
            subtitle.text = subtitleText;
            _omenShown = false;
            SetOmenVisible(false);
            if (normalGroup != null) normalGroup.alpha = 0;
            _total = _remaining = fadeInSeconds + duration + fadeSeconds;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.Begin)
            {
                if (_remaining > 0) ShowOmen(signal.Omen);
                return;
            }
            if (signal.Type != OmenSignalType.PeakBegin || signal.Omen == null || _overlay ||
                CutsceneState.IsPlaying(cutsceneChannel) || (kandil != null && kandil.IsSnuffed)) return;
            // The darkest hour gets its own card.
            Show(signal.Omen.peakLine, signal.Omen.peakSubline);
            _peakCard = true;
        }

        private void SetOmenVisible(bool on)
        {
            if (omenRoot != null) omenRoot.SetActive(on);
            else if (omenLabel != null) omenLabel.gameObject.SetActive(on);
        }

        private void ShowOmen(NightOmen omen)
        {
            if (omen == null || _omenShown || omenLabel == null || string.IsNullOrEmpty(omen.cardLine)) return;
            _omenShown = true;
            omenLabel.text = $"<b>{omen.displayName}</b>   ·   {omen.cardLine}";
            SetOmenVisible(true);
            _total += omenExtraSeconds;
            _remaining += omenExtraSeconds;
        }

        private void Update()
        {
            if (_remaining <= 0) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0) { StopCard(); return; }
            IsCardVisible = true;
            IsOmenTabVisible = _omenShown;
            float elapsed = _total - _remaining;
            float outgoing = _remaining < fadeSeconds ? _remaining / fadeSeconds : 1;
            _group.alpha = elapsed < fadeInSeconds ? Mathf.Clamp01(elapsed / fadeInSeconds) : outgoing;
            if (normalGroup != null) normalGroup.alpha = 1 - outgoing;
        }
    }
}
