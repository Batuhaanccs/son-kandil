using UnityEngine;

namespace SonKandil.Core.Events
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Screen Shake Event Channel", fileName = "ScreenShakeEvent")]
    public sealed class ScreenShakeEventChannel : EventChannel<ScreenShakeRequest> { }
}
