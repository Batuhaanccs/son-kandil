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

        private void Enter()
        {
            // A journey that cannot be read or opened stays written; only "restart" throws it away.
            if (JourneyCarryOver.TryResume(out string scene)) Load(scene);
            else { JourneyCarryOver.Clear(); Load(firstChapter); }
        }

        private void Restart()
        {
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
