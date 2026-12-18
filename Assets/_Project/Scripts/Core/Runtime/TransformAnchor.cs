using System;
using UnityEngine;

namespace SonKandil.Core.Runtime
{
    /// <summary>
    /// A runtime slot for one scene object (e.g. the player), shared through an asset. The object
    /// registers itself; runtime-spawned prefabs (elite enemies) read it. Replaces Find/singletons.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Runtime/Transform Anchor", fileName = "Anchor")]
    public sealed class TransformAnchor : ScriptableObject
    {
        [NonSerialized] private Transform _value;

        public Transform Value => _value;
        public bool IsSet => _value != null;

        public event Action<Transform> Changed;

        public void Provide(Transform t)
        {
            _value = t;
            Changed?.Invoke(t);
        }

        public void Clear(Transform t)
        {
            if (_value != t) return;
            _value = null;
            Changed?.Invoke(null);
        }
    }
}
