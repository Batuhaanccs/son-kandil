using SonKandil.Core.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SonKandil.DebugTools
{
    /// <summary>
    /// Test and recording helper: F10 asks the night director to run the clock out, so dawn arrives
    /// through the normal path (reward, blessing, omen cleared). Lets a playtest or a video reach a
    /// later night quickly. Editor and development builds only.
    /// </summary>
    public sealed class DebugNightSkip : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel skipRequested;

        private void Update()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            return; // never a cheat in a release build
#endif
            if (skipRequested != null && Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
                skipRequested.Raise();
        }
    }
}
