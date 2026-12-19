using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Hands a Health to whoever listens (e.g. a boss announcing itself to the boss health bar).</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Health Event Channel", fileName = "HealthEvent")]
    public sealed class HealthEventChannel : EventChannel<Health> { }
}
