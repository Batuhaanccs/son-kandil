using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Ending tiers chosen by the share of named travelers rescued, plus a line for the nameless ones.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Travelers/Ending")]
    public sealed class EndingData : ScriptableObject
    {
        [System.Serializable]
        public sealed class Tier
        {
            [Range(0, 1)] public float minimumRatio;
            public string title;
            [TextArea] public string subtitle;
            [TextArea] public string[] lines;
        }

        public Tier[] tiers;
        [TextArea, Tooltip("{n} is the number of nameless survivors.")]
        public string anonymousLine;

        public Tier Select(int rescued, int total)
        {
            float ratio = total > 0 ? (float)rescued / total : 0;
            Tier best = null;
            if (tiers != null)
                foreach (var tier in tiers)
                    if (tier != null && ratio >= tier.minimumRatio &&
                        (best == null || tier.minimumRatio > best.minimumRatio)) best = tier;
            return best;
        }
    }
}
