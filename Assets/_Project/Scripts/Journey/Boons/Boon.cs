using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A gift of the ancestors, chosen between two chapters. Every number is neutral unless set.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Boon")]
    public sealed class Boon : ScriptableObject
    {
        [Tooltip("Written into the saved journey: never change it.")]
        public string id;
        public string title;
        [Tooltip("What it does, in plain words.")]
        [TextArea] public string effect;
        [Tooltip("Whose gift it is.")]
        [TextArea] public string tale;
        public Texture art;
        public Rect artCell = new(0, 0, 1, 1);

        [Header("Added")]
        public float health;

        [Header("Factors")]
        [Min(0)] public float damageTaken = 1f;
        [Min(0)] public float flameDrain = 1f;
        [Min(0)] public float burstCost = 1f;
        [Min(0)] public float burstRadius = 1f;
        [Min(0)] public float ammoCapacity = 1f;
        [Min(0)] public float weaponDamage = 1f;
        [Min(0)] public float finishHeal = 1f;
        [Min(.1f)] public float dashCooldown = 1f;
    }
}
