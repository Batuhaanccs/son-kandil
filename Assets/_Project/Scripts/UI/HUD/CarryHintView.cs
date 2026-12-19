using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Shows the carry controls (throw / set down) only while the player is holding something.
    /// Driven by the carrier's channel; the label object is switched on and off.
    /// </summary>
    public sealed class CarryHintView : MonoBehaviour
    {
        [SerializeField] private BoolEventChannel carryingChannel;
        [SerializeField] private GameObject label;

        private void Awake() => Show(false);

        private void OnEnable() => carryingChannel.Raised += Show;

        private void OnDisable() => carryingChannel.Raised -= Show;

        private void Show(bool carrying) => label.SetActive(carrying);
    }
}
