using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Restore keyboard and gamepad focus when a panel opens or the selected card disappears.</summary>
    public sealed class FocusPanel : MonoBehaviour
    {
        [SerializeField] private Selectable first;
        private bool _opening;

        private void OnEnable() => _opening = true;

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null || events.alreadySelecting) return;
            var selected = events.currentSelectedGameObject;
            if (!_opening && selected != null && selected.transform.IsChildOf(transform) &&
                selected.TryGetComponent<Selectable>(out var active) && active.IsInteractable() && active.IsActive()) return;
            _opening = false;
            if (first != null && first.IsActive() && first.IsInteractable())
            {
                events.SetSelectedGameObject(first.gameObject);
                return;
            }
            foreach (var button in GetComponentsInChildren<Button>())
            {
                if (!button.IsInteractable()) continue;
                events.SetSelectedGameObject(button.gameObject);
                return;
            }
        }
    }
}
