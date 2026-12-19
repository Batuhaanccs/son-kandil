using UnityEngine;

namespace SonKandil.Core.Runtime
{
    /// <summary>
    /// A light an enemy can put out (the kandil). Lets the AI act on it without depending on the
    /// game-flow assembly that owns it.
    /// </summary>
    public interface ISnuffableLight
    {
        bool IsLit { get; }
        Vector3 Position { get; }
        void Snuff();
    }
}
