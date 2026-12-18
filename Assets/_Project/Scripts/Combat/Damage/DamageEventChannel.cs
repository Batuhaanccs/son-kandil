using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Combat
{
    [CreateAssetMenu(menuName = "Son Kandil/Events/Damage Event Channel", fileName = "DamageEvent")]
    public sealed class DamageEventChannel : EventChannel<DamageReport> { }
}
