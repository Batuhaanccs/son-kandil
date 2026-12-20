using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>
    /// A dawn blessing: a free, often unique boon offered three at a time after a night survived.
    /// Gold buys what the bazaar sells; blessings add what gold cannot, so a full purse is no longer
    /// the only measure of a good run. Each kind is a small subclass, each blessing an asset.
    /// </summary>
    public abstract class Blessing : ScriptableObject
    {
        public string displayName = "Kutsama";
        [TextArea] public string description;
        [Tooltip("Short line of flavour under the effect.")]
        public string flavour;
        [Tooltip("Relative chance of being offered.")]
        [Min(0.01f)] public float weight = 1f;
        [Tooltip("How many times it can be taken in one run (0 = no limit).")]
        [Min(0)] public int maxTakes = 1;

        public virtual string Effect => description;
        public virtual bool Available(int nightsSurvived, bool endless) => true;
        public abstract bool CanApply(ShopContext context);
        public abstract void Apply(ShopContext context);
    }
}
