using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Fit only the fixed instruments. Screen-space markers keep the full canvas.</summary>
    public sealed class HudSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform instruments;
        private RectTransform _canvas;
        private Rect _safe, _bounds;
        private Vector2 _screen;

        private void OnEnable()
        {
            TryGetComponent(out _canvas);
            _screen = Vector2.zero;
            LateUpdate();
        }

        private void LateUpdate()
        {
            Rect safe = Screen.safeArea;
            Rect bounds = _canvas.rect;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (screen == _screen && safe == _safe && bounds == _bounds) return;
            if (screen.x <= 0 || screen.y <= 0 || instruments == null) return;
            _screen = screen;
            _bounds = bounds;
            _safe = safe;
            Vector2 units = bounds.size / screen;
            instruments.anchoredPosition = Vector2.Scale(safe.center - screen * .5f, units);
            Vector2 fit = Vector2.Scale(safe.size, units) / instruments.sizeDelta;
            instruments.localScale = Vector3.one * Mathf.Min(fit.x, fit.y);
        }
    }
}
