using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Waves
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Night Progress Event Channel", fileName = "NightProgressEvent")]
    public sealed class NightProgressEventChannel : EventChannel<NightProgress> { }
}
