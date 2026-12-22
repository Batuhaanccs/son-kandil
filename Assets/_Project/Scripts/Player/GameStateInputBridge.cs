using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Connects input to the game flow without either knowing the other: the Pause key becomes a
    /// pause request, and every state change picks the input mode (gameplay only in Prep/Night, unpaused).
    /// While the shop is open the cursor is free, and the Pause key closes the shop instead of pausing.
    /// While a cinematic plays gameplay input is off and the Pause key is left to the cinematic.
    /// </summary>
    public sealed class GameStateInputBridge : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private InputModeSwitcher modeSwitcher;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel pauseToggleRequested;
        [SerializeField] private BoolEventChannel shopOpenChannel;
        [SerializeField] private VoidEventChannel shopCloseRequested;
        [Tooltip("A second page of the pause menu is open: the Pause key goes back one page first.")]
        [SerializeField] private BoolEventChannel pageOpenChannel;
        [SerializeField] private VoidEventChannel pageCloseRequested;
        [Tooltip("True while a cinematic plays: gameplay input is off and Esc belongs to the cinematic (skip).")]
        [SerializeField] private BoolEventChannel cutsceneChannel;

        private bool _shopOpen;
        private bool _pageOpen;
        private bool _cutscene;
        private GameStateChange _lastState;
        private bool _hasState;

        private void OnEnable()
        {
            input.PausePressed += OnPausePressed;
            stateChannel.Raised += OnStateChanged;
            if (shopOpenChannel != null) shopOpenChannel.Raised += OnShopOpen;
            if (cutsceneChannel != null) cutsceneChannel.Raised += OnCutscene;
            if (pageOpenChannel != null) pageOpenChannel.Raised += OnPageOpen;
            _cutscene = CutsceneState.IsPlaying(cutsceneChannel);
            if (stateChannel.HasValue) OnStateChanged(stateChannel.Last);
        }

        private void OnDisable()
        {
            input.PausePressed -= OnPausePressed;
            stateChannel.Raised -= OnStateChanged;
            if (shopOpenChannel != null) shopOpenChannel.Raised -= OnShopOpen;
            if (cutsceneChannel != null) cutsceneChannel.Raised -= OnCutscene;
            if (pageOpenChannel != null) pageOpenChannel.Raised -= OnPageOpen;
        }

        private void OnPausePressed()
        {
            if (_cutscene) return; // the cinematic itself listens for Esc (skip)
            if (_shopOpen && shopCloseRequested != null) shopCloseRequested.Raise();
            else if (_pageOpen && pageCloseRequested != null) pageCloseRequested.Raise();
            else pauseToggleRequested.Raise();
        }

        private void OnPageOpen(bool open) => _pageOpen = open;

        private void OnShopOpen(bool open)
        {
            _shopOpen = open;
            Apply();
        }

        private void OnCutscene(bool playing)
        {
            _cutscene = playing;
            Apply();
        }

        private void OnStateChanged(GameStateChange change)
        {
            _lastState = change;
            _hasState = true;
            Apply();
        }

        private void Apply()
        {
            bool gameplay = _hasState && !_shopOpen && !_cutscene && !_lastState.Paused && _lastState.Current is GameState.Prep or GameState.Night;
            if (gameplay) modeSwitcher.SetGameplay();
            else modeSwitcher.SetMenu();
        }
    }
}
