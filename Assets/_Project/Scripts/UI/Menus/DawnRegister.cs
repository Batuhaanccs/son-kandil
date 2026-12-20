using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.UI
{
    // Up from the cards enters the register. Down past the last line returns to the cards.
    [RequireComponent(typeof(ScrollRect))]
    public sealed class DawnRegister : Selectable
    {
        [SerializeField] private float step = 72;
        private ScrollRect _scroll;

        protected override void Awake()
        {
            base.Awake();
            _scroll = GetComponent<ScrollRect>();
        }

        public override void OnMove(AxisEventData e)
        {
            float limit = Mathf.Max(0, _scroll.content.rect.height - _scroll.viewport.rect.height);
            float y = _scroll.content.anchoredPosition.y;
            if (e.moveDir == MoveDirection.Up || (e.moveDir == MoveDirection.Down && y < limit - .5f))
            {
                _scroll.StopMovement();
                float delta = e.moveDir == MoveDirection.Up ? -step : step;
                _scroll.content.anchoredPosition = Vector2.up * Mathf.Clamp(y + delta, 0, limit);
                e.Use();
            }
            else base.OnMove(e);
        }
    }
}
