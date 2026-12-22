using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The quickest walk through each chapter.</summary>
    public static class JourneyRecords
    {
        private static string Key(string chapter) => "journey.best." + chapter;

        public static bool TryGet(string chapter, out float seconds)
        {
            seconds = PlayerPrefs.GetFloat(Key(chapter), 0f);
            return seconds > 0f;
        }

        /// <summary>Returns true if this walk beat an older one, or is the first.</summary>
        public static bool Offer(string chapter, float seconds)
        {
            if (TryGet(chapter, out float best) && best <= seconds) return false;
            PlayerPrefs.SetFloat(Key(chapter), seconds);
            PlayerPrefs.Save();
            return true;
        }
    }
}
