using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A named enemy whose life is shown across the top of the screen.</summary>
    public abstract class Lord : MonoBehaviour
    {
        public abstract string Title { get; }
        /// <summary>Life left, 0 to 1.</summary>
        public abstract float Life { get; }
        public abstract bool IsAlive { get; }
        /// <summary>Most of every blow is being turned away right now.</summary>
        public abstract bool Armored { get; }
        /// <summary>False while it hides: the bar and its music wait.</summary>
        public virtual bool IsPresent => true;
        /// <summary>What it says when a part of the fight begins. May be empty.</summary>
        public abstract string Words(int phase);
    }
}
