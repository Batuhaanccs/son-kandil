using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Core.Omens
{
    /// <summary>
    /// Carries the current night's omen and its moments (gusts, lightning, peak). Remembers the
    /// active omen so sensors and lights enabled mid-night pick it up, and exposes the combined
    /// sense multipliers so perception code only reads two numbers.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Omen Event Channel", fileName = "OmenEvent")]
    public sealed class OmenEventChannel : EventChannel<OmenSignal>
    {
        public NightOmen Current { get; private set; }
        public bool InPeak { get; private set; }

        public float VisionMultiplier =>
            Current == null ? 1f : Current.visionMultiplier * (InPeak ? Current.peakVisionMultiplier : 1f);

        public float HearingMultiplier => Current == null ? 1f : Current.hearingMultiplier;

        public void Send(NightOmen omen, OmenSignalType type)
        {
            switch (type)
            {
                case OmenSignalType.Begin: Current = omen; InPeak = false; break;
                case OmenSignalType.End: Current = null; InPeak = false; break;
                case OmenSignalType.PeakBegin: InPeak = true; break;
                case OmenSignalType.PeakEnd: InPeak = false; break;
            }
            Raise(new OmenSignal(omen, type));
        }

        private void OnEnable()
        {
            // Do not leak a night's weather between play sessions.
            Current = null;
            InPeak = false;
        }
    }
}
