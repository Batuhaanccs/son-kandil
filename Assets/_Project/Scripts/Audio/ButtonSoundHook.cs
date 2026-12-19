using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.Audio
{
    /// <summary>
    /// Added to buttons by <see cref="UIButtonSounds"/>: plays hover (pointer enter, keyboard select)
    /// and click sounds through the nearest UIButtonSounds above it. Self-contained, so a button
    /// cloned at runtime (shop rows, blessing cards) keeps working without any extra wiring.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ButtonSoundHook : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        private UIButtonSounds _owner;
        private Selectable _selectable;

        private void Awake()
        {
            _owner = GetComponentInParent<UIButtonSounds>(true);
            _selectable = GetComponent<Selectable>();
            if (TryGetComponent(out Button button)) button.onClick.AddListener(OnClick);
        }

        private void OnClick() { if (_owner != null) _owner.PlayClick(); }
        public void OnPointerEnter(PointerEventData e) { if (Interactable) _owner.PlayHover(); }
        public void OnSelect(BaseEventData e) { if (Interactable && !(e is PointerEventData)) _owner.PlayHover(); }

        private bool Interactable => _owner != null && (_selectable == null || _selectable.IsInteractable());
    }
}
