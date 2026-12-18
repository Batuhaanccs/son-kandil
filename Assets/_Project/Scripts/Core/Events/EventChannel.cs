using System;
using UnityEngine;

namespace SonKandil.Core.Events
{
    /// <summary>
    /// ScriptableObject-based event channel. Systems that raise an event and systems that react
    /// to it only share a reference to the channel asset, never to each other.
    /// </summary>
    public abstract class EventChannel<T> : ScriptableObject
    {
#if UNITY_EDITOR
        [TextArea, SerializeField] private string description;
#endif
        public event Action<T> Raised;

        public void Raise(T value) => Raised?.Invoke(value);
    }
}
