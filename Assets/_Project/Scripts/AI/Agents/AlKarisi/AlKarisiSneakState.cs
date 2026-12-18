using UnityEngine;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>
    /// Creeps towards the kandil. The NavMesh path is priced so lit ground is expensive (area costs
    /// set by the brain), so it takes the dark way round, along the walls and through the arcades,
    /// and steps into the light only at the end.
    /// </summary>
    public sealed class AlKarisiSneakState : AlKarisiState
    {
        private const float RepathInterval = 1f;
        private float _repathTimer;

        public AlKarisiSneakState(AlKarisiBrain brain) : base(brain) { }
        public override string Name => "Sneak";

        public override void Enter()
        {
            Brain.PlayWalk();
            Brain.ShunLight(true);
            _repathTimer = 0f;
        }

        public override void Tick(float dt)
        {
            var kandil = Brain.Kandil;
            if (kandil == null || !kandil.IsLit) { Brain.Machine.ChangeState(Brain.Flee); return; } // nothing to do: leave

            Vector3 d = kandil.Position - Brain.transform.position; d.y = 0f;
            if (d.sqrMagnitude <= Data.snuffReach * Data.snuffReach)
            {
                Brain.Machine.ChangeState(Brain.Snuff);
                return;
            }

            _repathTimer -= dt;
            if (_repathTimer > 0f) return;
            _repathTimer = RepathInterval;
            // Aim for the edge of its reach on this side, not the flame itself: the kandil stands on a
            // plinth that is not walkable, so the flame is not a reachable NavMesh destination.
            Vector3 fromKandil = -d.normalized;
            Motor.MoveTo(kandil.Position + fromKandil * (Data.snuffReach * 0.8f), Data.sneakSpeed);
        }
    }
}
