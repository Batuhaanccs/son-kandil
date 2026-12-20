using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// At the gate: raise both fists, bring them down. Each slam breaks the gate a little more and
    /// sends a shockwave that knocks the player about if they stand too close below.
    /// </summary>
    public sealed class TepegozSmashState : TepegozState
    {
        private float _timer;
        private bool _slammed;

        public TepegozSmashState(TepegozBrain brain) : base(brain) { }
        public override string Name => "Smash";

        public override void Enter()
        {
            Motor.Stop();
            Begin();
        }

        private void Begin()
        {
            _timer = 0f;
            _slammed = false;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.liftFrames, 1f, loop: true);
        }

        public override void Tick(float dt)
        {
            _timer += dt * Brain.AttackSpeedMultiplier;
            Motor.FaceTowards(Brain.GateCentre, 120f);
            if (!_slammed && _timer >= Data.smashWindup)
            {
                _slammed = true;
                Brain.Sprite.Play(Data.throwFrames, 1f, loop: true);
                Brain.Slam();
            }
            if (_timer < Data.smashWindup + Data.smashRecover) return;
            if (!Brain.GateStanding) { Brain.Machine.ChangeState(Brain.Approach); return; }
            if (Brain.CanThrow()) { Brain.Machine.ChangeState(Brain.Throw); return; }
            Begin();
        }
    }
}
