using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SonKandil.Journey
{
    /// <summary>Between two chapters: three boons are laid out, one (or two) may be taken.</summary>
    public sealed class GiftPage : MonoBehaviour
    {
        [SerializeField] private JourneyDirector director;
        [SerializeField] private CanvasGroup page;
        [SerializeField] private GiftCard[] cards = System.Array.Empty<GiftCard>();
        [SerializeField] private TMP_Text line;
        [SerializeField, Min(0)] private float dealSeconds = .14f;
        [SerializeField] private AudioSource dealSound, takeSound;

        private bool _dealing;

        private void Awake() => Show(false);

        private void OnEnable()
        {
            director.PhaseChanged += OnPhase;
            director.GiftsOffered += Deal;
            foreach (GiftCard c in cards) c.Chosen += Take;
        }

        private void OnDisable()
        {
            director.PhaseChanged -= OnPhase;
            director.GiftsOffered -= Deal;
            foreach (GiftCard c in cards) c.Chosen -= Take;
        }

        private void OnPhase(JourneyPhase phase) => Show(phase == JourneyPhase.Gift);

        private void Show(bool on)
        {
            page.alpha = on ? 1f : 0f;
            page.interactable = page.blocksRaycasts = on;
        }

        private void Deal(Boon[] offer, int left)
        {
            line.text = left > 1 ? "Bütün gizli yerleri buldun. İki armağan seç." : "Birini seç. Yol boyunca seninle kalır.";
            for (int i = 0; i < cards.Length; i++) cards[i].Show(i < offer.Length ? offer[i] : null, i * dealSeconds);
            dealSound.Play();
            // A double click must not take a card that is still on its way.
            _dealing = true;
            page.interactable = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Update()
        {
            if (!_dealing) return;
            foreach (GiftCard c in cards) if (!c.IsDealt) return;
            _dealing = false;
            page.interactable = director.Phase == JourneyPhase.Gift;
        }

        private void Take(Boon boon)
        {
            takeSound.Play();
            director.TakeGift(boon);
        }
    }
}
