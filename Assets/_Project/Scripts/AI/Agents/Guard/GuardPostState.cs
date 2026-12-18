using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// Goes to its post behind the gate and watches. A target in range → Engage. Nothing to shoot
    /// for a while and the gate is hurt → Repair.
    /// </summary>
    public sealed class GuardPostState : GuardState
    {
        private float _idle;

        public GuardPostState(GuardBrain brain) : base(brain) { }
        public override string Name => "Post";

        public override void Enter()
        {
            _idle = 0f;
            Brain.SetAiming(false);
            if (Brain.Post != null) Motor.MoveTo(Brain.Post.position, Data.runSpeed);
        }

        public override void Tick(float dt)
        {
            if (Brain.Target != null) { Brain.Machine.ChangeState(Brain.Engage); return; }

            if (Brain.Post != null && Motor.HasArrived(0.5f)) Motor.FaceTowards(Brain.Post.position + Brain.Post.forward);
            Brain.Regenerate(dt);

            _idle += dt;
            if (_idle >= Data.idleBeforeRepair && Brain.GateNeedsRepair) Brain.Machine.ChangeState(Brain.Repair);
        }
    }
}
