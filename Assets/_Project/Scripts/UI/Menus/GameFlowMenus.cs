using System.Text;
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
        [SerializeField] private TMP_Text loseSummary;
        [SerializeField] private TMP_Text endlessRecord;

        [Header("Travelers at dawn")]
        [SerializeField] private TravelerEventChannel travelerRescued, travelerLost;
        [Tooltip("Dawn panel text: the night's closing lines, the counts, then the named travelers.")]
        [SerializeField] private TMP_Text dawnTravelers;
        [Tooltip("Closing lines per night (0-based); a night without an entry shows none.")]
        [SerializeField, TextArea(2, 4)] private string[] dawnLines =
        {
            "Şafak söktü. Sürü bozkıra çekildi.\nKapı yerinde, kandil yanıyor.",
            "Gulyabani güneşi sevmez. Kum tepelerine gömüldü.",
            "Gün doğdu. Su başında kimse kalmadı.\nKuyunun ağzına bir tutam saç takılmış.",
            "Sabah geldi ama rüzgâr dinmedi.\nDağın ardından bir gölge kalktı. Yarın son gece."
        };
        [Tooltip("Rescued count: none, one, many ({n} = count).")]
        [SerializeField] private string[] rescuedLines =
            { "Bu gece kimse ışığa ulaşamadı.", "Bir can bu gece ışığa ulaştı.", "{n} can bu gece ışığa ulaştı." };
        [Tooltip("Lost count: none, one, many ({n} = count).")]
        [SerializeField] private string[] lostLines =
            { "Yolda kimse kalmadı.", "Biri yolda kaldı.", "{n} kişi yolda kaldı." };
        [Tooltip("Names of the travelers lost tonight are written in this faded colour.")]
        [SerializeField] private Color rescuedNameColor = new Color32(255, 209, 92, 255);
        [SerializeField] private Color lostNameColor = new Color32(171, 162, 152, 200);

        private readonly StringBuilder _names = new();
        private int _rescued, _lost;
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
                _names.Clear();
                _rescued = _lost = 0;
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
            ShowOnly(panel);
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

        private void OnRescued(TravelerBrain traveler) => Record(traveler, true);
        private void OnLost(TravelerBrain traveler) => Record(traveler, false);

        private void Record(TravelerBrain traveler, bool rescued)
        {
            if (traveler == null) return;
            if (rescued) _rescued++;
            else _lost++;
            if (!traveler.IsAnonymous && traveler.Profile != null)
            {
                _names.Append('\n');
                if (rescued)
                {
                    _names.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(rescuedNameColor)).Append('>')
                        .Append(traveler.DisplayName).Append("</color>");
                    if (!string.IsNullOrWhiteSpace(traveler.Profile.rescueLine))
                        _names.Append("  ·  <i>").Append(traveler.Profile.rescueLine.Trim()).Append("</i>");
                }
                else
                    _names.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(lostNameColor)).Append('>')
                        .Append(traveler.DisplayName).Append("</color>");
            }
            // Sunrise rescues may arrive after the panel has already opened.
            RefreshTravelers();
        }

        private void RefreshTravelers()
        {
            if (dawnTravelers == null || _dawnNight < 0) return;
            string intro = dawnLines != null && _dawnNight < dawnLines.Length && !string.IsNullOrEmpty(dawnLines[_dawnNight])
                ? dawnLines[_dawnNight] + "\n\n" : "";
            dawnTravelers.text = $"{intro}{CountLine(_rescued, rescuedLines)} {CountLine(_lost, lostLines)}{_names}";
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
            string how = r.FinishedEarly
                ? $"{Mathf.CeilToInt(r.SecondsLeft)} sn erken bitirdin    +{r.EarlyBonusGold} altın"
                : "Gün ışığı kalan yaratıkları yaktı.";
            dawnSummary.text = $"{r.NightIndex + 1}. gecenin sonu    ·    {r.KandilLevel} kandil\n" +
                               $"Nöbet  +{r.BaseGold}     /     {r.Kills} yaratık  +{r.KillGold}\n{how}\n" +
                               $"<color=#FFB550><size=135%>+{r.TotalGold} altın</size></color>";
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
