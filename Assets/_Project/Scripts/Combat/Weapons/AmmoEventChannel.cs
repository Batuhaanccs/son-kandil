using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Combat
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Ammo Event Channel", fileName = "AmmoEvent")]
    public sealed class AmmoEventChannel : EventChannel<AmmoState> { }
}
