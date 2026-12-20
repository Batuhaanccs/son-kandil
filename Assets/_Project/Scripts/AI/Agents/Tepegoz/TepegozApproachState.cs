using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// Walks to the gate, heavy steps shaking the ground. On the way, and whenever it is idle at the
    /// gate, it hurls a rock at the player if they are in range and the throw is ready.
    /// </summary>
    public sealed class TepegozApproachState : TepegozState
    {
        public TepegozApproachState(TepegozBrain brain) : base(brain) { }
        public override string Name => "Approach";

        public override void Enter()
        {
            Brain.Sprite.Play(Data.walkFrames, Data.walkFps, loop: true, restart: false);
            Motor.MoveTo(Brain.GateFront, Data.walkSpeed * Brain.MoveSpeedMultiplier);
        }

        public override void Tick(float dt)
        {
            if (Brain.CanThrow()) { Brain.Machine.ChangeState(Brain.Throw); return; }
            if (Brain.AtGate) { Brain.Machine.ChangeState(Brain.Smash); return; }
            Motor.MoveTo(Brain.GateFront, Data.walkSpeed * Brain.MoveSpeedMultiplier);
            Brain.Sprite.SpeedFactor = Mathf.Max(0.3f, Motor.SpeedFraction * Brain.MoveSpeedMultiplier);
            Brain.TickFootsteps(dt * Brain.MoveSpeedMultiplier);
        }
    }
}
