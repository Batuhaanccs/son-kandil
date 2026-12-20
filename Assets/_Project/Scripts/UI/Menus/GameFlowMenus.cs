using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Main menu, pause, dawn summary, win and lose panels. Shows the panel for the current state;
    /// buttons only raise request channels, the GameStateManager decides what happens.
    /// </summary>
    public sealed class GameFlowMenus : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightResultEventChannel nightResultChannel;

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject dawnPanel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private TMP_Text dawnSummary;
        [SerializeField] private TMP_Text winSummary;
        [SerializeField] private TMP_Text winTitle;
        [SerializeField] private EpilogueCinematic epilogue;
        [SerializeField] private TMP_Text loseSummary;
        [SerializeField] private TMP_Text endlessRecord;

        [Header("Travelers at dawn")]
        [SerializeField] private TravelerEventChannel travelerRescued, travelerLost;
        [Tooltip("Headline for the rescued traveler count.")]
        [SerializeField] private TMP_Text dawnTravelers;
        [Tooltip("Closing lines per night (0-based); a night without an entry shows none.")]
        [SerializeField, TextArea(2, 4)] private string[] dawnLines =
        {
            "Şafak söktü. Sürü bozkıra çekildi.\nKapı yerinde, kandil yanıyor.",
            "Gulyabani güneşi sevmez. Kum tepelerine gömüldü.",
            "Gün doğdu. Su başında kimse kalmadı.\nKuyunun ağzına bir tutam saç takılmış.",
            "Sabah geldi ama rüzgâr dinmedi.\nDağın ardından bir gölge kalktı. Yarın son gece."
        };
        [Tooltip("Register title for a traveler without a name.")]
        [SerializeField] private string anonymousName = "Bir yolcu";
        [Tooltip("Rescued count: none, one, many ({n} = count).")]
        [SerializeField] private string[] rescuedLines =
            { "Bu gece kimse hana ulaşamadı", "Bir kişi hana ulaştı", "{n} kişi hana ulaştı" };
        [Tooltip("Lost count: none, one, many ({n} = count).")]
        [SerializeField] private string[] lostLines =
            { "Yolda kimse kalmadı.", "Biri yolda kaldı.", "{n} kişi yolda kaldı." };
        [Tooltip("Names of the travelers lost tonight are written in this faded colour.")]
        [SerializeField] private Color rescuedNameColor = new Color32(255, 209, 92, 255);
        [SerializeField] private Color lostNameColor = new Color32(171, 162, 152, 200);

        [SerializeField] private TMP_Text lostCount, killsLabel, earlyLabel, watchGold, killGold, earlyGold, totalGold;
        [SerializeField] private ScrollRect register;
        [SerializeField] private DawnEntry entryTemplate;
        private readonly List<DawnEntry> _entries = new();
        private int _used;
        private float _height;
        private int _rescued, _lost;
        // A sheltered traveler can be reported again when dawn counts the survivors: list each one once per night.
        private readonly System.Collections.Generic.HashSet<TravelerBrain> _recorded = new();
        private int _dawnNight = -1;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button[] restartButtons;
        [SerializeField] private Button[] mainMenuButtons;
        [SerializeField] private Button dawnContinueButton;

        [Header("Requests")]
        [SerializeField] private VoidEventChannel startRunRequested;
        [SerializeField] private VoidEventChannel quitRequested;
        [SerializeField] private VoidEventChannel pauseToggleRequested;
        [SerializeField] private VoidEventChannel restartRequested;
        [SerializeField] private VoidEventChannel mainMenuRequested;
        [SerializeField] private VoidEventChannel dawnContinueRequested;

        private int _totalGold, _totalKills;

        private void Awake()
        {
            Bind(startButton, startRunRequested);
            Bind(quitButton, quitRequested);
            Bind(resumeButton, pauseToggleRequested);
            Bind(dawnContinueButton, dawnContinueRequested);
            if (restartButtons != null) foreach (Button b in restartButtons) Bind(b, restartRequested);
            if (mainMenuButtons != null) foreach (Button b in mainMenuButtons) Bind(b, mainMenuRequested);
        }

        private void Start()
        {
            // The pause panel can remain inactive for the entire run.
            if (pausePanel)
                foreach (var volume in pausePanel.GetComponentsInChildren<VolumeSlider>(true))
                    volume.RestoreVolume();
        }

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            nightResultChannel.Raised += OnNightResult;
            if (travelerRescued != null) travelerRescued.Raised += OnRescued;
            if (travelerLost != null) travelerLost.Raised += OnLost;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
            else ShowOnly(null);
        }

        private void OnDisable()
        {
            if (epilogue) epilogue.Cancel();
            stateChannel.Raised -= OnState;
            nightResultChannel.Raised -= OnNightResult;
            if (travelerRescued != null) travelerRescued.Raised -= OnRescued;
            if (travelerLost != null) travelerLost.Raised -= OnLost;
        }

        private void OnState(GameStateChange c)
        {
            // A new night starts a new tally (late arrivals during the day belong to no dawn panel).
            if (c.Current == GameState.Night && c.Previous != GameState.Night)
            {
                foreach (var entry in _entries) entry.gameObject.SetActive(false);
                _used = 0;
                _height = 0;
                if (register) register.content.anchoredPosition = Vector2.zero;
                _rescued = _lost = 0;
                _recorded.Clear();
                _dawnNight = -1;
            }
            if (c.Current == GameState.Dawn)
            {
                _dawnNight = c.NightIndex;
                RefreshTravelers();
            }
            GameObject panel = c.Paused ? pausePanel : c.Current switch
            {
                GameState.MainMenu => mainMenuPanel,
                GameState.Dawn => dawnPanel,
                GameState.Win => winPanel,
                GameState.Lose => losePanel,
                _ => null
            };
            if (c.Current != GameState.Win && epilogue) epilogue.Cancel();
            if (panel == winPanel && winPanel && epilogue && epilogue.TryPlay(ShowVictory))
                panel = null;
            ShowOnly(panel);
            // Entries recorded during the night were measured while the panel was hidden: measure them again now.
            if (c.Current == GameState.Dawn && !c.Paused) RelayoutRegister();
            if (c.Current == GameState.MainMenu && endlessRecord != null)
                endlessRecord.text = $"Sonsuz rekoru   ·   {GameStateManager.EndlessRecord} gece";
            if (c.Current == GameState.Lose && loseSummary != null)
            {
                int survived = c.NightIndex + (c.Previous == GameState.Dawn ? 1 : 0);
                loseSummary.text = c.Endless
                    ? $"Sonsuz   ·   {survived} gece atlatıldı\nRekor   ·   {GameStateManager.EndlessRecord} gece"
                    : $"Sefer   ·   {survived} gece atlatıldı";
            }
            if (c.Current == GameState.Win && winSummary != null)
                winSummary.text = $"{c.NightIndex + 1} gece boyunca kervansarayı korudun.\nToplam: {_totalKills} yaratık, {_totalGold} altın.";
        }

        private void ShowVictory(EndingData.Tier tier)
        {
            if (!isActiveAndEnabled || stateChannel.Last.Current != GameState.Win) return;
            if (tier != null)
            {
                if (winTitle) winTitle.text = tier.title;
                if (winSummary) winSummary.text = tier.subtitle + "\n" + winSummary.text;
            }
            ShowOnly(winPanel);
        }

        private void OnRescued(TravelerBrain traveler) => Record(traveler, true);
        private void OnLost(TravelerBrain traveler) => Record(traveler, false);

        private void Record(TravelerBrain traveler, bool rescued)
        {
            if (traveler == null || !_recorded.Add(traveler)) return;
            if (rescued) _rescued++;
            else _lost++;
            if (entryTemplate && register)
            {
                bool named = !traveler.IsAnonymous && traveler.Profile != null;
                string arrival = traveler.IsInside ? "Topçulara barut taşıyor" : "Şafakta yolunu buldu";
                string line = rescued ? (named ? traveler.Profile.rescueLine : arrival) : "Yolda kaldı";
                Append(named ? traveler.DisplayName : anonymousName, line, rescued, false);
            }
            // Sunrise rescues may arrive after the panel has already opened.
            RefreshTravelers();
        }

        private void RefreshTravelers()
        {
            if (dawnTravelers == null || _dawnNight < 0) return;
            dawnTravelers.text = CountLine(_rescued, rescuedLines);
            if (lostCount) lostCount.text = CountLine(_lost, lostLines);
            if (!register || !entryTemplate) return;

            // The closing line occupies the next free slot until another arrival replaces it.
            float height = _height;
            if (dawnLines != null && _dawnNight < dawnLines.Length && !string.IsNullOrEmpty(dawnLines[_dawnNight]))
                height += Append("", dawnLines[_dawnNight], false, true);
            register.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            register.GetComponent<DawnRegister>().interactable = height > register.viewport.rect.height;
        }

        private void RelayoutRegister()
        {
            if (!register || !entryTemplate) return;
            Canvas.ForceUpdateCanvases();
            _height = 0;
            for (int i = 0; i < _used; i++) _height += _entries[i].Relayout(_height);
            RefreshTravelers();
        }

        private float Append(string title, string line, bool rescued, bool closing)
        {
            if (_used == _entries.Count) _entries.Add(Instantiate(entryTemplate, register.content));
            var entry = _entries[_used];
            entry.gameObject.SetActive(true);
            float size = entry.Show(_height, title, line, rescued, closing, rescued ? rescuedNameColor : lostNameColor);
            if (!closing)
            {
                _height += size;
                ++_used;
            }
            return size;
        }

        private static string CountLine(int count, string[] lines)
        {
            if (lines == null || lines.Length == 0) return "";
            return lines[Mathf.Min(count, lines.Length - 1)].Replace("{n}", count.ToString());
        }

        private void OnNightResult(NightResult r)
        {
            _totalGold += r.TotalGold;
            _totalKills += r.Kills;
            if (dawnSummary == null) return;
            dawnSummary.text = $"{r.NightIndex + 1}. gece · {r.KandilLevel} fitil";
            if (!totalGold) return;
            killsLabel.text = $"{r.Kills} yaratık";
            earlyLabel.text = r.FinishedEarly ? $"{Mathf.CeilToInt(r.SecondsLeft)} sn erken bitirdin" : "Erken bitirme";
            watchGold.text = $"+{r.BaseGold}";
            killGold.text = $"+{r.KillGold}";
            earlyGold.text = $"+{r.EarlyBonusGold}";
            totalGold.text = $"+{r.TotalGold} altın";
        }

        private void ShowOnly(GameObject panel)
        {
            Set(mainMenuPanel, panel);
            Set(pausePanel, panel);
            Set(dawnPanel, panel);
            Set(winPanel, panel);
            Set(losePanel, panel);
        }

        private static void Set(GameObject p, GameObject active)
        {
            if (p != null) p.SetActive(p == active);
        }

        private static void Bind(Button b, VoidEventChannel channel)
        {
            if (b != null && channel != null) b.onClick.AddListener(channel.Raise);
        }
    }
}

