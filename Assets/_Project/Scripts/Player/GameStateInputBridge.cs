using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Connects input to the game flow without either knowing the other: the Pause key becomes a
    /// pause request, and every state change picks the input mode (gameplay only in Prep/Night, unpaused).
    /// </summary>
    public sealed class GameStateInputBridge : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private InputModeSwitcher modeSwitcher;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel pauseToggleRequested;

        private void OnEnable()
        {
            input.PausePressed += OnPausePressed;
            stateChannel.Raised += OnStateChanged;
            if (stateChannel.HasValue) OnStateChanged(stateChannel.Last);
        }

        private void OnDisable()
        {
            input.PausePressed -= OnPausePressed;
            stateChannel.Raised -= OnStateChanged;
        }

        private void OnPausePressed() => pauseToggleRequested.Raise();

        private void OnStateChanged(GameStateChange change)
        {
            bool gameplay = !change.Paused && change.Current is GameState.Prep or GameState.Night;
            if (gameplay) modeSwitcher.SetGameplay();
            else modeSwitcher.SetMenu();
        }
    }
}
