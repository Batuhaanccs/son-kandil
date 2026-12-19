using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.Audio
{
    /// <summary>Runtime helper added by <see cref="UIButtonSounds"/>: forwards pointer-enter on an interactable button.</summary>
    [AddComponentMenu("")]
    public sealed class ButtonSoundHook : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        private UIButtonSounds _owner;
        private Selectable _selectable;

        internal void Init(UIButtonSounds owner)
        {
            _owner = owner;
            _selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData e) { if (Interactable) _owner.PlayHover(); }
        public void OnSelect(BaseEventData e) { if (Interactable && !(e is PointerEventData)) _owner.PlayHover(); }

        private bool Interactable => _owner != null && (_selectable == null || _selectable.IsInteractable());
    }
}
