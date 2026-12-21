using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Wind-up (readable pose), strike, recovery. What the strike does depends on the creature.</summary>
    public sealed class FiendAttackState : FiendState
    {
        private bool _struck;
        private Vector3 _from, _to;
        public FiendAttackState(Fiend me) : base(me) { }
        public override string Name => "Saldırı";
        /// <summary>Set by a drumming shaman or a boss: shortens the wind-up.</summary>
        private float Windup => Data.windup / Mathf.Lerp(1f, Me.Fervor, .5f);

        public override void Enter()
        {
            _struck = false;
            Me.Stop();
            Me.View.Hold(Data.windupFrame);
            Me.Voice(Data.attackCue);
        }

        public override void Tick(float dt)
        {
            if (Elapsed < Windup)
            {
                Me.Face(Me.Context.Player.position, 540f);
                return;
            }
            float t = Elapsed - Windup;
            if (!_struck)
            {
                _struck = true;
                Me.View.Hold(Data.strikeFrame);
                Strike();
            }
            if (t < Data.strike) During(t / Data.strike, dt);
            else if (t < Data.strike + dt * 1.5f && Data.attack == FiendAttack.Leap) Land();
            if (t >= Data.strike + Data.recover) Me.Machine.ChangeState(Me.Chase);
        }

        private void Strike()
        {
            Transform player = Me.Context.Player;
            switch (Data.attack)
            {
                case FiendAttack.Claw:
                    if (Me.PlayerDistance <= Data.attackRange * 1.25f && Me.Facing(player.position) > .3f && Me.SeesPlayer)
                        Me.HitPlayer(Data.damage, DamageType.Melee);
                    break;
                case FiendAttack.Bolt:
                    FireBolts();
                    break;
                case FiendAttack.Breath:
                    Me.View.Breathe(Me.Context.PlayerChest);
                    if (Me.PlayerDistance <= Data.areaRadius && Me.Facing(player.position) > .75f && Me.SeesPlayer)
                        Me.HitPlayer(Data.damage, DamageType.Fire);
                    break;
                case FiendAttack.Leap:
                    _from = Me.transform.position;
                    _to = Me.GroundNear(player.position + Me.Context.PlayerVelocity * (Data.strike * .5f), _from);
                    Me.SetFlight(true);
                    break;
                case FiendAttack.Charge:
                    _from = Me.transform.forward;
                    break;
                case FiendAttack.Drum:
                    Me.BeatDrum();
                    break;
            }
        }

        private void During(float k, float dt)
        {
            if (Data.attack == FiendAttack.Leap)
            {
                Vector3 p = Vector3.Lerp(_from, _to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * Mathf.Clamp(Vector3.Distance(_from, _to) * .35f, 1.2f, 4f);
                Me.transform.position = p;
            }
            else if (Data.attack == FiendAttack.Charge)
            {
                Me.Slide(_from * (Data.chaseSpeed * 2.6f * dt));
                if (Me.PlayerDistance < 1.7f)
                {
                    Me.HitPlayer(Data.damage, DamageType.Melee, 9f);
                    Me.EndStrikeEarly();
                }
            }
        }

        private void Land()
        {
            Me.SetFlight(false);
            Me.Slam(Data.areaRadius, Data.damage);
        }

        private void FireBolts()
        {
            Vector3 muzzle = Me.Muzzle;
            Vector3 aim = Me.Context.PlayerChest;
            float time = Vector3.Distance(muzzle, aim) / Data.boltSpeed;
            aim += Me.Context.PlayerVelocity * (time * Data.lead);
            Quaternion look = Quaternion.LookRotation(aim - muzzle);
            for (int i = 0; i < Data.boltCount; i++)
            {
                float a = Data.boltCount == 1 ? 0f : Mathf.Lerp(-Data.boltSpread, Data.boltSpread, i / (Data.boltCount - 1f));
                EnemyBolt bolt = Me.Context.Pool.Spawn(Data.bolt, muzzle, look * Quaternion.Euler(0f, a, 0f));
                bolt.Launch(Me.Context, Me.gameObject, Data.boltSpeed, Data.damage);
            }
        }

        public override void Exit()
        {
            Me.SetFlight(false);
            Me.View.Release();
            Me.StartCooldown();
            Me.Context.ReleaseToken(Me);
        }
    }
}
