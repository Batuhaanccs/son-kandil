using SonKandil.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SonKandil.DebugTools
{
    /// <summary>
    /// TEMPORARY test helper: F9 toggles player invulnerability so playtests are not cut short by the
    /// lose screen. Delete this file (and its component on the Player) before submission.
    /// Runs early in the frame so it re-asserts the flag before enemies deal damage.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class DebugGodMode : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private bool startEnabled;

        private bool _enabled;
        private GUIStyle _style;

        private void Awake() => _enabled = startEnabled;

        private void Update()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            return; // never a cheat in a release build
#endif
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                _enabled = !_enabled;
                if (!_enabled && target != null) target.Invulnerable = false;
            }
            if (_enabled && target != null) target.Invulnerable = true;
        }

        private void OnGUI()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            return;
#endif
            if (!_enabled) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.4f, 0.3f) } };
            GUI.Label(new Rect(Screen.width - 260, 10, 250, 30), "ÖLÜMSÜZ MOD (F9)", _style);
        }
    }
}
