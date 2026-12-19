using SonKandil.AI.Horde;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Core.Noise;
using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    public sealed class TravelerSceneContext : MonoBehaviour
    {
        public Transform[] spawnPoints;
        public Transform[] waitPoints;
        public Transform wicketOutside;
        public Transform wicketInside;
        public Transform[] shelterSlots;
        public Transform[] fleePoints;
        public TransformAnchor player;
        public HordeManager horde;
        public BoolEventChannel wicketOpenChanged;
        public NoiseEventChannel noise;
        public SoundEventChannel sound;

        [Tooltip("Trigger covering the courtyard, including the inner end of the wicket.")]
        public BoxCollider courtyard;
        public bool IsOpen { get; private set; }

        // Keep the last gate state even while this context is disabled.
        private void Awake()
        {
            if (wicketOpenChanged != null) wicketOpenChanged.Raised += OnWicket;
        }

        private void OnDestroy()
        {
            if (wicketOpenChanged != null) wicketOpenChanged.Raised -= OnWicket;
        }

        private void OnWicket(bool open) => IsOpen = open;

        public bool Inside(Vector3 p)
        {
            if (courtyard != null && courtyard.enabled)
                return (courtyard.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
            return false;
        }

        internal Transform FreeSlot(TravelerBrain owner, Transform[] points, Transform skip, bool shelter)
        {
            if (points == null) return null;
            Transform best = null;
            float distance = float.MaxValue;
            foreach (Transform point in points)
            {
                if (point == null || point == skip) continue;
                float d = (point.position - owner.transform.position).sqrMagnitude;
                if (d >= distance || !owner.Route.CanReach(point.position)) continue;
                bool taken = false;
                foreach (TravelerBrain other in TravelerRegistry.All)
                {
                    if (other == owner || other == null) continue;
                    if ((shelter ? other.Shelter : other.WaitPoint) == point) { taken = true; break; }
                }
                if (taken) continue;
                best = point;
                distance = d;
            }
            return best;
        }
    }
}
