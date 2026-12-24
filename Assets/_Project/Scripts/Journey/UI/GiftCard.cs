using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>One boon on the gift page. It rises a little under the pointer.</summary>
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public sealed class GiftCard : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private RawImage art;
        [SerializeField] private TMP_Text title, effect, tale;
        [SerializeField] private Graphic frame;
        [SerializeField] private Color calm = new(.5f, .36f, .18f), chosen = new(1f, .74f, .32f);
        [SerializeField, Min(0)] private float rise = 18f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Vector2 _rest;
        private float _lift, _shown, _delay;
        private bool _over;
        private Boon _boon;

        public event Action<Boon> Chosen;
        /// <summary>Lies on the table and may be taken.</summary>
        public bool IsDealt => _boon == null || _shown >= 1f;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _rest = _rect.anchoredPosition;
            GetComponent<Button>().onClick.AddListener(() => { if (_boon != null && IsDealt) Chosen?.Invoke(_boon); });
        }

        /// <param name="delay">Seconds before the card is dealt.</param>
        public void Show(Boon boon, float delay)
        {
            _boon = boon;
            gameObject.SetActive(boon != null);
            if (boon == null) return;
            art.texture = boon.art;
            art.uvRect = boon.artCell;
            title.text = boon.title;
            effect.text = boon.effect;
            tale.text = boon.tale;
            _shown = _lift = 0f;
            _delay = delay;
            _over = false;
            Place();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_delay > 0f) { _delay -= dt; return; }
            _shown = Mathf.MoveTowards(_shown, 1f, dt * 3.2f);
            _lift = Mathf.MoveTowards(_lift, _over ? 1f : 0f, dt * 7f);
            Place();
        }

        private void Place()
        {
            float k = 1f - (1f - _shown) * (1f - _shown);
            _group.alpha = k;
            _rect.anchoredPosition = _rest + Vector2.up * (_lift * rise - (1f - k) * 90f);
            frame.color = Color.Lerp(calm, chosen, _lift);
        }

        public void OnPointerEnter(PointerEventData e) => EventSystem.current.SetSelectedGameObject(gameObject);
        public void OnSelect(BaseEventData e) => _over = true;
        public void OnDeselect(BaseEventData e) => _over = false;
    }
}
