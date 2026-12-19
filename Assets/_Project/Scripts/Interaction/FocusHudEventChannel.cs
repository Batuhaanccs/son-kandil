using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Interaction
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Focus HUD Event Channel", fileName = "FocusHud")]
    public sealed class FocusHudEventChannel : EventChannel<FocusHudState> { }
}
