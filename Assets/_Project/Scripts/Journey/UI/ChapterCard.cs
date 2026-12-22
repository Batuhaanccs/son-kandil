using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>One chapter on the map: its painting wakes and slides a little under the pointer.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ChapterCard : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, ICancelHandler
    {
        [Tooltip("Scene this card opens.")]
        [SerializeField] private string scene;
        [SerializeField] private RawImage painting;
        [SerializeField] private Graphic frame;
        [SerializeField] private TMP_Text record;
        [SerializeField] private Color calm = new(.5f, .36f, .18f), chosen = new(1f, .74f, .32f), asleep = new(.5f, .47f, .5f);
        [SerializeField, Min(0)] private float rise = 16f;
        [Tooltip("How far the painting drifts while chosen (share of its width).")]
        [SerializeField, Range(0, .2f)] private float drift = .035f;
        [SerializeField] private string unwalked = "Henüz yürünmedi", best = "En iyi  {0}";

        private RectTransform _rect;
        private Vector2 _rest;
        private Rect _view;
        private float _wake;
        private bool _over;

        public event Action<string> Chosen;
        public event Action Cancelled;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _rest = _rect.anchoredPosition;
            _view = painting.uvRect;
            GetComponent<Button>().onClick.AddListener(() => Chosen?.Invoke(scene));
        }

        private void OnEnable()
        {
            _over = false;
            _wake = 0f;
            record.text = JourneyRecords.TryGet(scene, out float s) ? string.Format(best, $"{(int)s / 60}:{(int)s % 60:00}") : unwalked;
        }

        private void Update()
        {
            _wake = Mathf.MoveTowards(_wake, _over ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            float k = _wake * _wake * (3f - 2f * _wake);
            _rect.anchoredPosition = _rest + Vector2.up * (rise * k);
            frame.color = Color.Lerp(calm, chosen, k);
            painting.color = Color.Lerp(asleep, Color.white, k);
            Rect view = _view;
            view.x += Mathf.Sin(Time.unscaledTime * .6f) * drift * k;
            painting.uvRect = view;
        }

        public void OnPointerEnter(PointerEventData e) => EventSystem.current.SetSelectedGameObject(gameObject);
        public void OnSelect(BaseEventData e) => _over = true;
        public void OnDeselect(BaseEventData e) => _over = false;
        public void OnCancel(BaseEventData e) => Cancelled?.Invoke();
    }
}
