using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>The main menu's way into the journey: onward from the last chapter reached, or from the beginning.</summary>
    public sealed class JourneyEntrance : MonoBehaviour
    {
        [SerializeField] private string firstChapter = "Bolum1";
        [SerializeField] private Button enter;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string freshText = "Yolculuk", resumeText = "Yolculuğa devam";
        [Tooltip("Shown only while an unfinished journey is waiting.")]
        [SerializeField] private Button restart;

        private void Awake()
        {
            enter.onClick.AddListener(Enter);
            if (restart != null) restart.onClick.AddListener(Restart);
        }

        private void OnEnable()
        {
            bool waiting = JourneyCarryOver.TryPeek(out _);
            if (label != null) label.text = waiting ? resumeText : freshText;
            if (restart != null) restart.gameObject.SetActive(waiting);
        }

        /// <summary>Walks one chapter chosen on the map. The written journey keeps its place.</summary>
        public void Visit(string scene)
        {
            JourneyCarryOver.Clear();
            JourneyCarryOver.Visiting = JourneyCarryOver.TryPeek(out _); // with no journey waiting, this one becomes it
            Load(scene);
        }

        private void Enter()
        {
            JourneyCarryOver.Visiting = false;
            // A journey that cannot be read or opened stays written; only "restart" throws it away.
            if (JourneyCarryOver.TryResume(out string scene)) Load(scene);
            else { JourneyCarryOver.Clear(); Load(firstChapter); }
        }

        private void Restart()
        {
            JourneyCarryOver.Visiting = false;
            JourneyCarryOver.Clear();
            JourneyCarryOver.Forget();
            Load(firstChapter);
        }

        private void Load(string scene)
        {
            enter.interactable = false; // loading takes a moment; one press is enough
            if (restart != null) restart.interactable = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
