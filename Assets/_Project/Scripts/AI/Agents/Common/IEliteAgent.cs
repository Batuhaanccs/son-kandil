using SonKandil.Combat;

namespace SonKandil.AI.Agents
{
    /// <summary>What the night director needs from an elite enemy it spawns.</summary>
    public interface IEliteAgent
    {
        Health Health { get; }
        /// <summary>Gold for killing it (paid at dawn).</summary>
        int GoldReward { get; }
        /// <summary>Gets scene references (prefabs cannot hold them) and starts the agent.</summary>
        void Initialise(EliteSceneContext context);
        /// <summary>Dawn: die without rewards.</summary>
        void BurnAtDawn();
    }
}
