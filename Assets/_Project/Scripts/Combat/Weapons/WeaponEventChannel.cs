using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Raised when the equipped weapon changes.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Weapon Event Channel", fileName = "WeaponEvent")]
    public sealed class WeaponEventChannel : EventChannel<WeaponData> { }
}
