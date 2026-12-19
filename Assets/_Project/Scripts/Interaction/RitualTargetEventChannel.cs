using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>Raised by a ritual target (the kandil) when the player takes it in hand.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Ritual Target Event Channel", fileName = "RitualRequested")]
    public sealed class RitualTargetEventChannel : EventChannel<IRitualTarget> { }
}
