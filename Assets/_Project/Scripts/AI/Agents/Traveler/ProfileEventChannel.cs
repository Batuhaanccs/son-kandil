using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Profile Event Channel")]
    public sealed class ProfileEventChannel : EventChannel<TravelerProfile> { }
}
