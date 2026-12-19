using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Traveler Event Channel")]
    public sealed class TravelerEventChannel : EventChannel<TravelerBrain> { }
}
