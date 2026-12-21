using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>The main menu's way into the journey.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class JourneyEntrance : MonoBehaviour
    {
        [SerializeField] private string firstChapter = "Bolum1";

        private void Awake() => GetComponent<Button>().onClick.AddListener(Enter);

        private void Enter()
        {
            GetComponent<Button>().interactable = false; // loading takes a moment; one press is enough
            JourneyCarryOver.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(firstChapter);
        }
    }
}
