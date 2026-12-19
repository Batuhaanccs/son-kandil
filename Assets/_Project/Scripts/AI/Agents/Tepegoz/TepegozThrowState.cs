using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// Lifts the rock overhead (a long, readable telegraph), then throws it along an arc at where the
    /// player will be. The rock is a dodgeable projectile, not a hitscan.
    /// </summary>
    public sealed class TepegozThrowState : TepegozState
    {
        private float _timer;
        private bool _thrown;

        public TepegozThrowState(TepegozBrain brain) : base(brain) { }
        public override string Name => "Throw";

        public override void Enter()
        {
            Motor.Stop();
            _timer = 0f;
            _thrown = false;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.liftFrames, 1f, loop: true);
            Brain.PlaySound(Data.roarCue, 0.5f);
        }

        public override void Tick(float dt)
        {
            _timer += dt;
            if (Brain.Player != null) Motor.FaceTowards(Brain.Player.position, 180f);
            if (!_thrown && _timer >= Data.throwWindup)
            {
                _thrown = true;
                Brain.Sprite.Play(Data.throwFrames, 1f, loop: true);
                Brain.ThrowRock();
            }
            // Walking frames already show the next rock in hand.
            if (_timer >= Data.throwWindup + Mathf.Max(Data.throwRecover, Data.rockFlightTime))
                Brain.Machine.ChangeState(Brain.AtGate ? Brain.Smash : Brain.Approach);
        }
    }
}
