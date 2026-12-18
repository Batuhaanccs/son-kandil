using SonKandil.Core.Events;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Ability hint that greys out while on cooldown. The channel carries the cooldown length (0 = ready).</summary>
    public sealed class CooldownLabel : MonoBehaviour
    {
        [SerializeField] private FloatEventChannel cooldownChannel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color readyColor = new Color(0.95f, 0.9f, 0.8f);
        [SerializeField] private Color coolingColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);

        private void OnEnable()
        {
            cooldownChannel.Raised += OnCooldown;
            OnCooldown(0f);
        }

        private void OnDisable() => cooldownChannel.Raised -= OnCooldown;

        private void OnCooldown(float seconds) => label.color = seconds > 0f ? coolingColor : readyColor;
    }
}
