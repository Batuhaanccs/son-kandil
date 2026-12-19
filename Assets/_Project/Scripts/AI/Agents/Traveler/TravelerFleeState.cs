using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerFleeState : TravelerState
    {
        public TravelerFleeState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Flee";

        private bool _returning;
        public override void Exit() => _returning = false;

        internal void RunToGate()
        {
            _returning = true;
            Tick(0f);
        }

        public override void Tick(float dt)
        {
            if (!Brain.Panicking) { Resume(); return; }
            if (Cross()) return;
            if (_returning && Scene.wicketOutside != null &&
                Vector3.Distance(Position, Scene.wicketOutside.position) > Data.shelterReachDistance &&
                Route.Move(Scene.wicketOutside.position, Data.runSpeed)) return;
            _returning = false;
            if (Escape()) return;
            Brain.Motor.Stop();
            if (Vector3.Distance(Position, Brain.Threat) <= Data.cowerDistance) Go(Brain.Cower);
        }

        internal bool Escape()
        {
            Transform best = null;
            float distance = (Position - Brain.Threat).sqrMagnitude;
            Consider(Scene.wicketOutside, ref best, ref distance);
            if (Scene.fleePoints != null)
                foreach (Transform point in Scene.fleePoints) Consider(point, ref best, ref distance);
            return best != null && Route.Move(best.position, Data.runSpeed);
        }

        private void Consider(Transform point, ref Transform best, ref float distance)
        {
            if (point == null || Vector3.Distance(point.position, Position) <= Data.shelterReachDistance) return;
            float d = (point.position - Brain.Threat).sqrMagnitude;
            if (d <= distance || !Route.CanReach(point.position)) return;
            best = point;
            distance = d;
        }
    }
}
