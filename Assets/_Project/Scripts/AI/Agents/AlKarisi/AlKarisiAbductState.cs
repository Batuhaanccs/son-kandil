using SonKandil.AI.Agents.Traveler;
using UnityEngine;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>
    /// Takes a traveler caught outside. Runs to it (giving up and going back to the kandil if it
    /// loses sight of it, the traveler gets inside or the chase drags on), grabs it and drags it
    /// towards the nearest dark hiding spot. Enough damage while dragging makes it drop the traveler
    /// and flee; when the drag time runs out the traveler is gone.
    /// </summary>
    public sealed class AlKarisiAbductState : AlKarisiState
    {
        internal TravelerBrain Target { get; set; }
        public override string Name => "Abduct";
        public bool Dragging => _dragging;

        private bool _dragging;
        private float _remaining, _nextMove, _unseen, _healthAtGrab;

        public AlKarisiAbductState(AlKarisiBrain brain) : base(brain) { }

        public override void Enter()
        {
            Motor.Stuck += OnStuck;
            _dragging = false;
            _remaining = Data.chaseSeconds;
            _nextMove = 0f;
            _unseen = 0f;
            Brain.PlayWalk();
        }

        public override void Exit()
        {
            Motor.Stuck -= OnStuck;
            Release();
            Target = null;
        }

        /// <summary>Lets go of the traveler (it runs for the gate). Safe to call more than once.</summary>
        internal void Release()
        {
            if (_dragging && Target != null) Target.EndCarry();
            _dragging = false;
        }

        /// <summary>Hit by the player: caught while chasing, or hurt enough to drop its prey.</summary>
        internal void Interrupt()
        {
            if (!_dragging) Brain.Machine.ChangeState(Brain.Scream);
            else if (_healthAtGrab - Brain.Health.Current >= Data.releaseDamage) Brain.Machine.ChangeState(Brain.Flee);
        }

        private void OnStuck()
        {
            if (_dragging) Brain.Machine.ChangeState(Brain.Flee);
            else GiveUp();
        }

        /// <summary>No prey after all: back to creeping towards the kandil.</summary>
        private void GiveUp() => Brain.Machine.ChangeState(Brain.Sneak);

        public override void Tick(float dt)
        {
            _remaining -= dt;
            if (Target == null) { GiveUp(); return; }
            if (_dragging)
            {
                if (!Target.IsCarried) { Brain.Machine.ChangeState(Brain.Flee); return; } // died or dawn took it
                if (_remaining > 0f) return;
                _dragging = false; // the traveler is taken, not released
                Target.TryAbduct();
                Brain.Machine.ChangeState(Brain.Flee);
                return;
            }

            if (_remaining <= 0f || !Target.IsAvailablePrey) { GiveUp(); return; }
            if (Motor.IsClimbing) return; // a wall on the way: wait until it is over
            _nextMove -= dt;
            if (_nextMove > 0f) return;
            _nextMove = Data.abductScanInterval;

            _unseen = Brain.Visible(Target, Data.abductRange, false) ? 0f : _unseen + Data.abductScanInterval;
            if (_unseen > Data.loseSightSeconds) { GiveUp(); return; }
            if ((Target.transform.position - Brain.transform.position).sqrMagnitude > Data.grabReach * Data.grabReach)
            {
                if (!Motor.MoveTo(Target.transform.position, Data.fleeSpeed)) GiveUp();
                return;
            }

            // The grace period keeps a chase alive past a corner, but the grab itself needs a clear line.
            if (_unseen > 0f) { Motor.MoveTo(Target.transform.position, Data.fleeSpeed); return; }
            Transform hide = NearestHide();
            if (hide == null || !Target.BeginCarry(Brain.transform)) { GiveUp(); return; }
            _dragging = true;
            _healthAtGrab = Brain.Health.Current;
            _remaining = Data.dragSeconds;
            if (!Motor.MoveTo(hide.position, Data.dragSpeed)) Brain.Machine.ChangeState(Brain.Flee);
        }

        private Transform NearestHide()
        {
            Vector3 from = Brain.transform.position;
            Transform best = null;
            float distance = float.PositiveInfinity;
            Transform[] points = Brain.Context.lurkPoints;
            if (points != null)
                for (int i = 0; i < points.Length; i++)
                {
                    Transform point = points[i];
                    if (point == null) continue;
                    float d = (point.position - from).sqrMagnitude;
                    if (d >= distance) continue;
                    distance = d;
                    best = point;
                }
            return best != null ? best : Brain.Context.NearestEntry(from);
        }
    }
}
