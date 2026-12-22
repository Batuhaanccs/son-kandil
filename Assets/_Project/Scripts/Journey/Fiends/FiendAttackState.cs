using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Wind-up (readable pose), strike, recovery. What the strike does depends on the creature.</summary>
    public sealed class FiendAttackState : FiendState
    {
        private bool _struck, _landed;
        private int _fired;
        private Vector3 _from, _to;
        public FiendAttackState(Fiend me) : base(me) { }
        public override string Name => "Saldırı";
        private FiendData Move => Me.Move;
        /// <summary>Set by a drumming shaman or a boss: shortens the wind-up.</summary>
        private float Windup => Move.windup / Mathf.Lerp(1f, Me.Fervor, .5f);

        public override void Enter()
        {
            _struck = _landed = false;
            _fired = 0;
            Me.Stop();
            Me.View.Hold(Move.windupFrame);
            Me.Voice(Move.attackCue);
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
                Me.View.Hold(Move.strikeFrame);
                Strike();
            }
            if (t < Move.strike) During(t / Move.strike, dt);
            else if (!_landed && Move.attack == FiendAttack.Leap) Land();
            if (t >= Move.strike + Move.recover) Me.Machine.ChangeState(Me.Chase);
        }

        private void Strike()
        {
            Transform player = Me.Context.Player;
            switch (Move.attack)
            {
                case FiendAttack.Claw:
                    if (Me.PlayerDistance <= Move.attackRange * 1.25f && Me.Facing(player.position) > .3f && Me.SeesPlayer)
                        Me.HitPlayer(Move.damage, DamageType.Melee);
                    break;
                case FiendAttack.Bolt:
                case FiendAttack.Rain:
                    Volley();
                    break;
                case FiendAttack.Ring:
                    Me.Context.Shake(Me.transform.position, 1.2f, true);
                    ShockRing ring = Me.Context.Pool.Spawn(Move.ring, Me.transform.position, Quaternion.identity);
                    ring.Launch(Me.Context, Me.gameObject, Move.areaRadius, Move.ringSpeed, Move.damage);
                    break;
                case FiendAttack.Breath:
                    Me.View.Breathe(Me.Context.PlayerChest);
                    if (Me.PlayerDistance <= Move.areaRadius && Me.Facing(player.position) > .75f && Me.SeesPlayer)
                        Me.HitPlayer(Move.damage, DamageType.Fire);
                    break;
                case FiendAttack.Leap:
                    _from = Me.transform.position;
                    _to = Me.GroundNear(player.position + Me.Context.PlayerVelocity * (Move.strike * .5f), _from);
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
            if (_fired > 0 && _fired < Move.volleys && k * Move.volleys >= _fired) Volley();
            if (Move.attack == FiendAttack.Leap)
            {
                Vector3 p = Vector3.Lerp(_from, _to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * Mathf.Clamp(Vector3.Distance(_from, _to) * .35f, 1.2f, 4f);
                Me.transform.position = p;
            }
            else if (Move.attack == FiendAttack.Charge)
            {
                Me.Slide(_from * (Move.chaseSpeed * 2.6f * dt));
                if (Me.PlayerDistance < 1.7f)
                {
                    Me.HitPlayer(Move.damage, DamageType.Melee, 9f);
                    Me.EndStrikeEarly();
                }
            }
        }

        private void Land()
        {
            _landed = true;
            Me.SetFlight(false);
            Me.Slam(Move.areaRadius, Move.damage);
        }

        private void Volley()
        {
            if (Move.volleys > 1) Me.Face(Me.Context.Player.position, 2000f);
            if (Move.attack == FiendAttack.Rain) MarkGround(); else FireBolts((_fired - (Move.volleys - 1) * .5f) * Move.volleySweep);
            _fired++;
        }

        private void MarkGround()
        {
            Vector3 at = Me.Context.Player.position;
            for (int i = 0; i < Move.boltCount; i++)
            {
                Vector2 off = i == 0 ? Vector2.zero : Random.insideUnitCircle * Move.markScatter;
                Vector3 spot = Me.GroundNear(at + Me.Context.PlayerVelocity * (Move.markDelay * Move.lead) + new Vector3(off.x, 0f, off.y), at);
                Me.Context.Pool.Spawn(Move.mark, spot, Quaternion.identity).Launch(Me.Context, Me.gameObject, Move.areaRadius, Move.markDelay + i * .07f, Move.damage);
            }
        }

        private void FireBolts(float turn)
        {
            Vector3 muzzle = Me.Muzzle;
            Vector3 aim = Me.Context.PlayerChest;
            float time = Vector3.Distance(muzzle, aim) / Move.boltSpeed;
            aim += Me.Context.PlayerVelocity * (time * Move.lead);
            Quaternion look = Quaternion.LookRotation(aim - muzzle);
            for (int i = 0; i < Move.boltCount; i++)
            {
                float a = Move.boltCount == 1 ? 0f : Mathf.Lerp(-Move.boltSpread, Move.boltSpread, i / (Move.boltCount - 1f));
                EnemyBolt bolt = Me.Context.Pool.Spawn(Move.bolt, muzzle, look * Quaternion.Euler(0f, a + turn, 0f));
                bolt.Launch(Me.Context, Me.gameObject, Move.boltSpeed, Move.damage);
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
