using UnityEngine;

namespace SonKandil.Core.Runtime
{
    /// <summary>Puts this transform into a <see cref="TransformAnchor"/> while enabled.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class AnchorRegistrar : MonoBehaviour
    {
        [SerializeField] private TransformAnchor anchor;

        private void OnEnable() => anchor.Provide(transform);
        private void OnDisable() => anchor.Clear(transform);
    }
}
