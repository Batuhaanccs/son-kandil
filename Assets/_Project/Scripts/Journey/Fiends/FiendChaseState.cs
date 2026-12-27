using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Knows where the player is. Melee creatures close in from slightly different angles; ranged ones
    /// hold their distance, strafe and look for a line of sight. Starts an attack when it gets a token.
    /// </summary>
    public sealed class FiendChaseState : FiendState
    {
        private float _think, _strafe = 1f, _strafeUntil, _outOfReach;
        private readonly float _flank = Random.Range(-1f, 1f);
        public FiendChaseState(Fiend me) : base(me) { }
        public override string Name => "Kovalama";
        public override void Enter() { _think = _outOfReach = 0f; Me.ChooseMove(); }

        public override void Tick(float dt)
        {
            if (Me.SeesPlayer) Me.Remember();
            else if (Me.SecondsSinceSeen > Data.memorySeconds)
            {
                Me.Machine.ChangeState(Me.Search);
                return;
            }

            float distance = Me.PlayerDistance;
            if (Me.SeesPlayer && Me.AttackReady && distance <= Me.Move.attackRange && distance >= Me.Move.minimumRange &&
                Me.Context.TryTakeToken(Me, Me.Move.IsRanged))
            {
                Me.Machine.ChangeState(Me.Attack);
                return;
            }

            // A lord does not chase forever with a blow that cannot land.
            _outOfReach += dt;
            if (_outOfReach > 2.2f && Me.AttackReady)
            {
                _outOfReach = 0f;
                Me.ChooseMove();
            }

            _think -= dt;
            if (_think <= 0f)
            {
                _think = Random.Range(.12f, .22f);
                if (Data.preferredDistance > 0f && Me.SeesPlayer) KeepDistance(distance);
                else CloseIn(distance);
            }
            if (Me.SeesPlayer && (Data.preferredDistance > 0f || distance < Me.Move.attackRange * 1.4f)) Me.Face(Me.Context.Player.position, 420f);
        }

        private void CloseIn(float distance)
        {
            Vector3 target = Me.SeesPlayer ? Me.Context.Player.position : Me.LastKnown;
            if (Me.SeesPlayer && distance < Me.Move.minimumRange + .4f)
            {
                // Too close to leap or charge: back off for a run-up.
                Vector3 away = Me.transform.position - target;
                away.y = 0f;
                if (away.sqrMagnitude < .01f) away = -Me.transform.forward;
                if (Me.MoveTo(Me.transform.position + away.normalized * 3f, Data.chaseSpeed * .7f)) return;
            }
            if (distance < Me.Move.attackRange * .75f && Me.SeesPlayer) { Me.Stop(); return; }
            // Spread out on approach instead of forming a single file.
            Vector3 side = Vector3.Cross(Vector3.up, (target - Me.transform.position).normalized);
            float bend = Mathf.Clamp((Vector3.Distance(Me.transform.position, target) - 4f) * .35f, 0f, 4f) * _flank;
            float speed = Data.chaseSpeed * Me.Fervor;
            // No ground beside the prey: straight at it.
            if (!Me.MoveTo(target + side * bend, speed)) Me.MoveTo(target, speed);
        }

        private void KeepDistance(float distance)
        {
            Vector3 toMe = Me.transform.position - Me.Context.Player.position;
            toMe.y = 0f;
            toMe.Normalize();
            if (Time.time > _strafeUntil)
            {
                _strafe = Random.value < .5f ? -1f : 1f;
                _strafeUntil = Time.time + Random.Range(1.2f, 2.8f);
            }
            float want = Data.preferredDistance;
            Vector3 side = Vector3.Cross(Vector3.up, toMe) * _strafe;
            float radial = distance < want * .7f ? 5f : distance > want * 1.25f ? -5f : 0f;
            bool moving = Me.MoveTo(Me.transform.position + toMe * radial + side * 3.5f, Data.chaseSpeed * Me.Fervor * (radial > 0f ? 1f : .7f));
            if (moving) return;
            _strafeUntil = 0f; // blocked: pick another side next time
            if (radial < 0f) Me.MoveTo(Me.Context.Player.position, Data.chaseSpeed * Me.Fervor * .7f); // a narrow bridge has no sides
        }
    }
}
