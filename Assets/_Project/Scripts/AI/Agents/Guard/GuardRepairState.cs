using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// Walks to the inside of the gate and hammers it back together (free, slower than the player's
    /// gold repair). Drops it as soon as there is something to shoot or the gate is whole.
    /// </summary>
    public sealed class GuardRepairState : GuardState
    {
        private bool _working;

        public GuardRepairState(GuardBrain brain) : base(brain) { }
        public override string Name => "Repair";

        public override void Enter()
        {
            _working = false;
            Brain.SetAiming(false);
            if (Brain.RepairSpot != null) Motor.MoveTo(Brain.RepairSpot.position, Data.walkSpeed);
        }

        public override void Tick(float dt)
        {
            if (Brain.Target != null) { Brain.Machine.ChangeState(Brain.Engage); return; }
            if (!Brain.Roster.IsNight || (!Brain.GateNeedsRepair && Brain.GateHealth.Normalized >= 0.999f)) { Brain.Machine.ChangeState(Brain.PostState); return; }

            if (!_working && (Brain.RepairSpot == null || Motor.HasArrived(0.6f)))
            {
                _working = true;
                Motor.Stop();
                Brain.SetWorking(true);
            }
            if (!_working) return;
            if (Brain.GateHealth != null)
            {
                Motor.FaceTowards(Brain.GateHealth.transform.position);
                Brain.GateHealth.Heal(Data.repairPerSecond * dt);
            }
        }

        public override void Exit() => Brain.SetWorking(false);
    }
}
