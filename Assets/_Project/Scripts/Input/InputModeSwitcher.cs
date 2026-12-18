using UnityEngine;

namespace SonKandil.Input
{
    /// <summary>
    /// Owns the input mode and the cursor: gameplay (actions on, cursor locked) or menu
    /// (only Pause on, cursor free). The game state manager calls these when the state changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputModeSwitcher : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private bool startInGameplay = true;

        private void Start()
        {
            if (startInGameplay) SetGameplay();
            else SetMenu();
        }

        private void OnDisable()
        {
            input.DisableAll();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void SetGameplay()
        {
            input.EnableGameplay();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void SetMenu()
        {
            input.EnableMenuOnly();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
