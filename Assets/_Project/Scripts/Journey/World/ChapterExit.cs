using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The way down: ends the chapter.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ChapterExit : MonoBehaviour
    {
        [SerializeField] private JourneyDirector director;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Satchel _)) director.Finish();
        }
    }
}
