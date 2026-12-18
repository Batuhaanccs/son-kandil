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
    /// </summary>
    public sealed class GameStateInputBridge : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private InputModeSwitcher modeSwitcher;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel pauseToggleRequested;
        [SerializeField] private BoolEventChannel shopOpenChannel;
        [SerializeField] private VoidEventChannel shopCloseRequested;

        private bool _shopOpen;
        private GameStateChange _lastState;
        private bool _hasState;

        private void OnEnable()
        {
            input.PausePressed += OnPausePressed;
            stateChannel.Raised += OnStateChanged;
            if (shopOpenChannel != null) shopOpenChannel.Raised += OnShopOpen;
            if (stateChannel.HasValue) OnStateChanged(stateChannel.Last);
        }

        private void OnDisable()
        {
            input.PausePressed -= OnPausePressed;
            stateChannel.Raised -= OnStateChanged;
            if (shopOpenChannel != null) shopOpenChannel.Raised -= OnShopOpen;
        }

        private void OnPausePressed()
        {
            if (_shopOpen && shopCloseRequested != null) shopCloseRequested.Raise();
            else pauseToggleRequested.Raise();
        }

        private void OnShopOpen(bool open)
        {
            _shopOpen = open;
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
            bool gameplay = _hasState && !_shopOpen && !_lastState.Paused && _lastState.Current is GameState.Prep or GameState.Night;
            if (gameplay) modeSwitcher.SetGameplay();
            else modeSwitcher.SetMenu();
        }
    }
}
