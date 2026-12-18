using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Core.Noise
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Noise Event Channel", fileName = "NoiseEvent")]
    public sealed class NoiseEventChannel : EventChannel<NoiseEvent> { }
}
