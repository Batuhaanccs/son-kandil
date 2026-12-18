using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Waves
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Night Result Event Channel", fileName = "NightResultEvent")]
    public sealed class NightResultEventChannel : EventChannel<NightResult> { }
}
