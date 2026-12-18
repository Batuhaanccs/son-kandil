using System;
using UnityEngine;

namespace SonKandil.Core.Events
{
    /// <summary>Event channel without a payload (e.g. "gate destroyed", "pause requested").</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Void Event Channel", fileName = "VoidEvent")]
    public sealed class VoidEventChannel : ScriptableObject
    {
#if UNITY_EDITOR
        [TextArea, SerializeField] private string description;
#endif
        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}
