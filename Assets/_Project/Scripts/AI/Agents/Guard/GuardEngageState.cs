using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// Stands, aims at the current target and fires a shot every fire interval (aim → shoot
    /// animation → shot after a short delay). Loses the target → back to the post.
    /// </summary>
    public sealed class GuardEngageState : GuardState
    {
        private float _nextShot;
        private float _boltAt = -1f;

        public GuardEngageState(GuardBrain brain) : base(brain) { }
        public override string Name => "Engage";

        public override void Enter()
        {
            Motor.Stop();
            Brain.SetAiming(true);
            _nextShot = Time.time + 0.4f; // raise the musket first
            _boltAt = -1f;
        }

        public override void Tick(float dt)
        {
            Transform target = Brain.Target;
            if (target == null && _boltAt < 0f) { Brain.Machine.ChangeState(Brain.PostState); return; }
            if (target != null) Motor.FaceTowards(target.position, 360f);

            if (_boltAt >= 0f && Time.time >= _boltAt)
            {
                _boltAt = -1f;
                Brain.FireAtTarget();
            }

            if (target != null && _boltAt < 0f && Time.time >= _nextShot)
            {
                _nextShot = Time.time + Data.fireInterval * Brain.Roster.FireIntervalMultiplier;
                _boltAt = Time.time + Data.shotDelay;
                Brain.PlayShoot();
            }
        }

        public override void Exit() => Brain.SetAiming(false);
    }
}
