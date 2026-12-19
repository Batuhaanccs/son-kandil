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
            if (stateChannel.HasValue) OnState(stateChannel.Last);
            else ShowOnly(null);
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            nightResultChannel.Raised -= OnNightResult;
        }

        private void OnState(GameStateChange c)
        {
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

        private void OnNightResult(NightResult r)
        {
            _totalGold += r.TotalGold;
            _totalKills += r.Kills;
            if (dawnSummary == null) return;
            string how = r.FinishedEarly
                ? $"Şafaktan {Mathf.CeilToInt(r.SecondsLeft)} sn önce temizlendi: +{r.EarlyBonusGold} altın bonus"
                : "Şafak söktü, kalan yaratıklar güneşte yandı";
            dawnSummary.text = $"Gece {r.NightIndex + 1} atlatıldı\n\nKandil: {r.KandilLevel}\n" +
                               $"Hayatta kalma: +{r.BaseGold} altın\nÖldürülen {r.Kills} yaratık: +{r.KillGold} altın\n{how}\n" +
                               $"Kazanç: <b>{r.TotalGold} altın</b>";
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
