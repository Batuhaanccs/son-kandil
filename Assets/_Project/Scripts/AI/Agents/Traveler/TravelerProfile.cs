using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [CreateAssetMenu(menuName = "Son Kandil/Travelers/Profile")]
    public sealed class TravelerProfile : ScriptableObject
    {
        [Tooltip("A nameless traveler: may come any night, any number of times, and is never mourned by name.")]
        public bool anonymous;
        public string displayName = "Yolcu";
        public string profession;
        public Material spriteMaterial;
        [TextArea] public string rescueLine;
        [TextArea] public string vendorGreeting;
        [TextArea] public string epilogueLine;
        [TextArea] public string lostEpilogueLine;
        [Min(0)] public int rescueGold;
    }
}
