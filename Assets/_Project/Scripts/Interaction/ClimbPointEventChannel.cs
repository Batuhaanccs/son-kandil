using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>Raised by a rope when the player takes hold of it; the player's climb component answers.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Climb Point Event Channel", fileName = "ClimbRequested")]
    public sealed class ClimbPointEventChannel : EventChannel<ClimbPoint> { }
}
