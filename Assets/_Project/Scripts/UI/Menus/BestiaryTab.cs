using SonKandil.Core.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Turns the right page of the pause menu without changing the pause state.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class BestiaryTab : MonoBehaviour, ICancelHandler
    {
        [SerializeField] private GameObject[] notes;
        [SerializeField] private GameObject creatures;
        [SerializeField] private TMP_Text caption;
        [Tooltip("True while the creatures page covers the notebook: the Pause key then turns the page back.")]
        [SerializeField] private BoolEventChannel pageOpenChannel;
        [SerializeField] private VoidEventChannel pageCloseRequested;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Turn);
        private void OnEnable()
        {
            pageCloseRequested.Raised += Close;
            ShowCreatures(false);
        }

        private void OnDisable()
        {
            pageCloseRequested.Raised -= Close;
            pageOpenChannel.Raise(false);
        }

        private void Close() => ShowCreatures(false);
        private void Turn() => ShowCreatures(!creatures.activeSelf);

        public void OnCancel(BaseEventData eventData)
        {
            if (!creatures.activeSelf) return;
            ShowCreatures(false);
            eventData.Use();
        }

        private void ShowCreatures(bool show)
        {
            foreach (var note in notes) note.SetActive(!show);
            creatures.SetActive(show);
            pageOpenChannel.Raise(show);
            caption.text = show ? "Deftere dön" : "Yaratıklar";
        }
    }
}
