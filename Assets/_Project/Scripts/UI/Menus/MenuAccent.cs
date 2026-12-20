using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.UI
{
    public sealed class MenuAccent : MonoBehaviour, ISelectHandler, IDeselectHandler,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private Selectable control;
        [SerializeField] private Image surface, hover;
        [SerializeField] private CanvasGroup focus;
        [SerializeField] private GameObject padlock;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private float pressSeconds = .08f, focusSeconds = .1f;
        [SerializeField] private Color brass = new Color32(255,196,101,255), ink = new Color32(17,15,22,255);
        private Color[] _colors;
        private Color _surface;
        private bool _selected, _over, _pressed;
        private float _remaining;

        private void Awake() => _colors = new Color[labels.Length];
        private void OnEnable() => Refresh();
        private void OnDisable()
        {
            Restore();
            _selected = _over = false;
            focus.alpha = 0;
        }
        public void OnSelect(BaseEventData e) => _selected = true;
        public void OnDeselect(BaseEventData e) => _selected = false;
        public void OnPointerEnter(PointerEventData e) => _over = true;
        public void OnPointerExit(PointerEventData e) => _over = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Press();
        }
        public void OnSubmit(BaseEventData e) => Press();

        private void Press()
        {
            if (!isActiveAndEnabled || !surface || !control.IsInteractable()) return;
            Restore();
            _pressed = true;
            _remaining = pressSeconds;
            _surface = surface.color;
            surface.color = brass;
            for (int i = 0; i < labels.Length; ++i)
            {
                _colors[i] = labels[i].color;
                labels[i].color = ink;
            }
        }

        public void Restore()
        {
            if (!_pressed) return;
            _pressed = false;
            surface.color = _surface;
            for (int i = 0; i < labels.Length; ++i) labels[i].color = _colors[i];
        }

        private void LateUpdate()
        {
            if (_pressed && (_remaining -= Time.unscaledDeltaTime) <= 0) Restore();
            Refresh();
        }

        private void Refresh()
        {
            bool ready = control.interactable;
            if (padlock && padlock.activeSelf == ready) padlock.SetActive(!ready);
            hover.enabled = ready && _over && !_selected;
            float target = ready && _selected ? 1 : 0;
            if (focus.alpha != target)
                focus.alpha = Mathf.MoveTowards(focus.alpha, target, Time.unscaledDeltaTime / Mathf.Max(.001f, focusSeconds));
        }
    }
}
