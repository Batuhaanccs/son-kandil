using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>The road laid out in the main menu: any chapter can be walked on its own, without touching the journey that is under way.</summary>
    public sealed class ChapterMap : MonoBehaviour
    {
        [SerializeField] private JourneyEntrance entrance;
        [SerializeField] private Button open, back;
        [SerializeField] private GameObject menu, page;
        [SerializeField] private ChapterCard[] cards = System.Array.Empty<ChapterCard>();

        private void Awake()
        {
            open.onClick.AddListener(() => Show(true));
            back.onClick.AddListener(() => Show(false));
            foreach (ChapterCard card in cards)
            {
                card.Chosen += entrance.Visit;
                card.Cancelled += () => Show(false);
            }
        }

        private void Show(bool map)
        {
            page.SetActive(map);
            menu.SetActive(!map);
        }
    }
}
