using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>Steps through the hardships and says what the chosen one means.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class HardshipButton : MonoBehaviour
    {
        [SerializeField] private HardshipChoice choice;
        [SerializeField] private TMP_Text label, line;
        [SerializeField] private string prefix = "Zorluk: ";
        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable()
        {
            _button.onClick.AddListener(choice.Next);
            choice.Changed += Show;
            Show();
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(choice.Next);
            choice.Changed -= Show;
        }

        private void Show()
        {
            label.text = prefix + choice.Current.title;
            if (line != null) line.text = choice.Current.line;
        }
    }
}
