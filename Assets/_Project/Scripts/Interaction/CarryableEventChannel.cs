using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Interaction
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Carryable Event Channel", fileName = "CarryableEvent")]
    public sealed class CarryableEventChannel : EventChannel<Carryable> { }
}
