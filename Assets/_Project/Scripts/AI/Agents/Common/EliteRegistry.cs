using System.Collections.Generic;

namespace SonKandil.AI.Agents
{
    /// <summary>
    /// Living elite agents, for tools that need to see all of them (the AI debug overlay) without
    /// scene searches. Agents add themselves when enabled and remove themselves when disabled.
    /// </summary>
    public static class EliteRegistry
    {
        private static readonly List<IEliteAgent> Agents = new();

        public static IReadOnlyList<IEliteAgent> All => Agents;

        public static void Add(IEliteAgent agent)
        {
            if (!Agents.Contains(agent)) Agents.Add(agent);
        }

        public static void Remove(IEliteAgent agent) => Agents.Remove(agent);
    }
}
