using SonKandil.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Shows the prompt of the interactable under the crosshair and the hold progress.</summary>
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private InteractionPromptEventChannel promptChannel;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Image holdFill;

        private void OnEnable()
        {
            promptChannel.Raised += OnPrompt;
            OnPrompt(InteractionPrompt.Hidden);
        }

        private void OnDisable() => promptChannel.Raised -= OnPrompt;

        private void OnPrompt(InteractionPrompt p)
        {
            root.SetActive(p.Visible);
            if (!p.Visible) return;
            text.text = p.Text;
            if (holdFill != null)
            {
                holdFill.fillAmount = p.HoldProgress;
                holdFill.enabled = p.HoldProgress > 0f;
            }
        }
    }
}
