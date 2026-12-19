using System.Collections.Generic;
using SonKandil.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SonKandil.Core.GameFlow
{
    /// <summary>
    /// The only place that changes the game state. Other systems never call each other to change
    /// the flow: they raise request channels (night start, night completed, gate destroyed...) and
    /// listen to the state channel. Illegal transitions are rejected by a table, not scattered ifs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameStateManager : MonoBehaviour
    {
        [Header("Output")]
        [SerializeField] private GameStateEventChannel stateChannel;

        [Header("Requests (raised by UI and gameplay systems)")]
        [SerializeField] private VoidEventChannel startRunRequested;
        [SerializeField] private VoidEventChannel nightStartRequested;
        [SerializeField] private VoidEventChannel nightCompleted;
        [SerializeField] private VoidEventChannel runWon;
        [SerializeField] private VoidEventChannel dawnContinueRequested;
        [SerializeField] private VoidEventChannel pauseToggleRequested;
        [SerializeField] private VoidEventChannel restartRequested;
        [SerializeField] private VoidEventChannel mainMenuRequested;
        [SerializeField] private VoidEventChannel quitRequested;
        [Tooltip("Any of these ends the run as a loss (gate destroyed, player died...).")]
        [SerializeField] private VoidEventChannel[] loseTriggers;

        [Header("Options")]
        [Tooltip("Start in the main menu. A restart skips the menu once.")]
        [SerializeField] private bool startInMainMenu = true;
        [SerializeField] private bool logTransitions = true;

        private const string EndlessRecordKey = "SonKandil.Endless.NightsSurvived";
        // A restart consumes this value once, after reloading the scene.
        private static bool? s_restartEndless;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearRestart() => s_restartEndless = null;

        private static readonly Dictionary<GameState, GameState[]> Allowed = new()
        {
            { GameState.Boot,     new[] { GameState.MainMenu, GameState.Prep } },
            { GameState.MainMenu, new[] { GameState.Prep } },
            { GameState.Prep,     new[] { GameState.Night, GameState.Lose } },
            { GameState.Night,    new[] { GameState.Dawn, GameState.Win, GameState.Lose } },
            { GameState.Dawn,     new[] { GameState.Prep, GameState.Lose } },
            { GameState.Win,      new GameState[0] },
            { GameState.Lose,     new GameState[0] },
        };

        public GameState Current { get; private set; } = GameState.Boot;
        public int NightIndex { get; private set; }
        public bool Paused { get; private set; }
        public bool Endless { get; private set; }
        public static int EndlessRecord => PlayerPrefs.GetInt(EndlessRecordKey, 0);

        private void OnEnable()
        {
            Subscribe(startRunRequested, OnStartRun);
            Subscribe(nightStartRequested, OnNightStart);
            Subscribe(nightCompleted, OnNightCompleted);
            Subscribe(runWon, OnRunWon);
            Subscribe(dawnContinueRequested, OnDawnContinue);
            Subscribe(pauseToggleRequested, TogglePause);
            Subscribe(restartRequested, Restart);
            Subscribe(mainMenuRequested, ToMainMenu);
            Subscribe(quitRequested, Quit);
            if (loseTriggers != null)
                foreach (VoidEventChannel c in loseTriggers) Subscribe(c, OnLose);
        }

        private void OnDisable()
        {
            Unsubscribe(startRunRequested, OnStartRun);
            Unsubscribe(nightStartRequested, OnNightStart);
            Unsubscribe(nightCompleted, OnNightCompleted);
            Unsubscribe(runWon, OnRunWon);
            Unsubscribe(dawnContinueRequested, OnDawnContinue);
            Unsubscribe(pauseToggleRequested, TogglePause);
            Unsubscribe(restartRequested, Restart);
            Unsubscribe(mainMenuRequested, ToMainMenu);
            Unsubscribe(quitRequested, Quit);
            if (loseTriggers != null)
                foreach (VoidEventChannel c in loseTriggers) Unsubscribe(c, OnLose);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            bool menu = startInMainMenu && !s_restartEndless.HasValue;
            Endless = s_restartEndless.GetValueOrDefault();
            s_restartEndless = null;
            NightIndex = 0;
            TryEnter(menu ? GameState.MainMenu : GameState.Prep);
        }

        // ---- Request handlers --------------------------------------------------------------

        public void StartEndlessRun() => StartRun(true);
        private void OnStartRun() => StartRun(false);

        private void StartRun(bool endless)
        {
            if (Current != GameState.MainMenu) return;
            Endless = endless;
            TryEnter(GameState.Prep);
        }

        private void OnNightStart() => TryEnter(GameState.Night);
        private void OnNightCompleted()
        {
            if (Paused || Current != GameState.Night) return;
            if (Endless && NightIndex + 1 > EndlessRecord)
            {
                PlayerPrefs.SetInt(EndlessRecordKey, NightIndex + 1);
                PlayerPrefs.Save();
            }
            TryEnter(GameState.Dawn);
        }

        private void OnRunWon()
        {
            if (!Endless) TryEnter(GameState.Win);
        }
        private void OnLose() => TryEnter(GameState.Lose);

        private void OnDawnContinue()
        {
            if (Paused || Current != GameState.Dawn) return;
            NightIndex++;
            TryEnter(GameState.Prep);
        }

        private void TogglePause()
        {
            bool pausable = Current is GameState.Prep or GameState.Night or GameState.Dawn;
            if (!pausable && !Paused) return;
            Paused = !Paused;
            Time.timeScale = Paused ? 0f : 1f;
            AudioListener.pause = Paused;
            Broadcast(Current);
        }

        private void Restart()
        {
            s_restartEndless = Endless;
            ReloadScene();
        }

        private void ToMainMenu()
        {
            s_restartEndless = null;
            ReloadScene();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- Core ---------------------------------------------------------------------------

        /// <summary>Changes state if the transition table allows it. Returns false otherwise.</summary>
        public bool TryEnter(GameState next)
        {
            if (Paused) return false; // nothing advances while paused
            if (!Allowed.TryGetValue(Current, out GameState[] targets) || System.Array.IndexOf(targets, next) < 0)
            {
                if (logTransitions) Debug.LogWarning($"[GameState] Rejected {Current} -> {next}", this);
                return false;
            }
            GameState previous = Current;
            Current = next;
            if (logTransitions) Debug.Log($"[GameState] {previous} -> {next} (night {NightIndex + 1})", this);
            Broadcast(previous);
            return true;
        }

        private void Broadcast(GameState previous)
        {
            if (stateChannel != null)
                stateChannel.RaiseAndRemember(new GameStateChange(previous, Current, NightIndex, Paused, Endless));
        }

        private void ReloadScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void Subscribe(VoidEventChannel channel, System.Action handler)
        {
            if (channel != null) channel.Raised += handler;
        }

        private static void Unsubscribe(VoidEventChannel channel, System.Action handler)
        {
            if (channel != null) channel.Raised -= handler;
        }
    }
}
