using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.UI
{
    public sealed class FocusPanel : MonoBehaviour
    {
        [SerializeField] private Selectable first;
        [SerializeField] private CanvasGroup group, fade;
        [SerializeField] private RectTransform sheet;
        [SerializeField] private float duration = .12f, slide;
        [Tooltip("Seconds a page stays open before a button is chosen, so a last jump or shot does not press it.")]
        [SerializeField, Min(0)] private float settle;
        private readonly List<Button> _buttons = new();
        private Selectable _preferred;
        private bool _opening;
        private float _elapsed, _readyFor;
        private Vector2 _rest;

        public void Prefer(Selectable target)
        {
            _preferred = target;
            _opening = true;
        }

        private void OnEnable()
        {
            _opening = true;
            if (!group) return;
            group.interactable = group.blocksRaycasts = true;
            group.alpha = 1;
            _rest = sheet.anchoredPosition;
            _elapsed = 0;
            Animate();
        }

        private void OnDisable()
        {
            _preferred = null;
            if (!group) return;
            group.interactable = group.blocksRaycasts = false;
            group.alpha = 0;
            sheet.anchoredPosition = _rest;
        }

        private void Animate()
        {
            float t = duration > 0 ? Mathf.Clamp01(_elapsed / duration) : 1;
            fade.alpha = t;
            if (slide != 0) sheet.anchoredPosition = _rest + Vector2.right * (slide * (1 - t));
        }

        private static bool Ready(Selectable s) => s && s.IsInteractable() && s.IsActive();

        private void LateUpdate()
        {
            if (group && _elapsed < duration)
            {
                _elapsed += Time.unscaledDeltaTime;
                Animate();
            }
            var events = EventSystem.current;
            if (events == null || events.alreadySelecting) return;
            var selected = events.currentSelectedGameObject;
            if (!_opening && selected && selected.transform.IsChildOf(transform) &&
                selected.TryGetComponent<Selectable>(out var active) && Ready(active)) return;
            _opening = false;
            var next = Ready(_preferred) ? _preferred : first;
            if (!Ready(next))
            {
                GetComponentsInChildren(false, _buttons);
                foreach (var button in _buttons)
                    if (Ready(button)) { next = button; break; }
            }
            if (!Ready(next)) { _readyFor = 0f; return; }
            _readyFor += Time.unscaledDeltaTime;
            if (_readyFor < settle) return;
            _readyFor = 0f;
            events.SetSelectedGameObject(next.gameObject);
        }
    }
}
