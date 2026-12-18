using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Stops, raises its arms (telegraph), strikes if the player is still in reach, recovers.</summary>
    public sealed class GulyabaniAttackState : GulyabaniState
    {
        private float _timer;
        private bool _struck;

        public GulyabaniAttackState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Attack";

        public override void Enter()
        {
            Motor.Stop();
            _timer = 0f;
            _struck = false;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.windupFrames, 1f, loop: true);
        }

        public override void Tick(float dt)
        {
            Transform player = Brain.Player;
            if (player != null && !_struck) Motor.FaceTowards(player.position);
            _timer += dt;

            if (!_struck && _timer >= Data.attackWindup)
            {
                _struck = true;
                Brain.Sprite.Play(Data.strikeFrames, 1f, loop: true);
                Brain.NextAttackTime = Time.time + Data.attackCooldown;
                if (player != null)
                {
                    Vector3 d = player.position - Brain.transform.position; d.y = 0f;
                    // Dodgeable: only lands if the player is still close (a bit of leeway) and in front.
                    bool inReach = d.sqrMagnitude <= Data.attackRange * Data.attackRange * 1.44f &&
                                   Vector3.Dot(Brain.transform.forward, d.normalized) > 0.3f;
                    if (inReach && player.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                        target.TakeDamage(new DamageInfo(Data.attackDamage, DamageType.Melee, player.position + Vector3.up,
                            d.normalized, Brain.gameObject));
                }
            }

            if (_struck && _timer >= Data.attackWindup + Data.attackRecover)
                Brain.Machine.ChangeState(Brain.Chase);
        }
    }
}
