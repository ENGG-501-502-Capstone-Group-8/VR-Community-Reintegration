using System;

namespace VRCommunityReintegration.Metrics
{
    public enum AssessmentState { Ready, Running, Paused, Turning, Complete }
    public enum Difficulty { Basic, Intermediate, Advanced }

    // Explicit timestamps let the same clock run in the simulator and deterministic checks.
    public sealed class AssessmentClock
    {
        public AssessmentState State { get; private set; }
        private double origin, changed, active, paused, turning;

        public void Start(double now)
        {
            active = paused = turning = 0;
            origin = changed = now;
            State = AssessmentState.Running;
        }

        public bool Change(AssessmentState next, double now)
        {
            if (State == AssessmentState.Ready || State == AssessmentState.Complete ||
                next == AssessmentState.Ready || next == State || now < changed) return false;
            active = Active(now);
            paused = Paused(now);
            turning = Turning(now);
            State = next;
            changed = now;
            return true;
        }

        private double Slice(AssessmentState state, double now) =>
            State == state ? Math.Max(0, now - changed) : 0;
        public double Active(double now) => active + Slice(AssessmentState.Running, now);
        public double Paused(double now) => paused + Slice(AssessmentState.Paused, now);
        public double Turning(double now) => turning + Slice(AssessmentState.Turning, now);
        public double Total(double now) => State == AssessmentState.Ready ? 0 :
            (State == AssessmentState.Complete ? changed : now) - origin;
    }

    public enum TrafficCondition { Unknown, Clear, Moving, Stopped }
    public enum CrossingOutcome { OppositeCurb, Returned, SideEntry }

    [Serializable]
    public struct CrossingAttempt
    {
        public float enteredAt, duration, wait;
        public bool pressed, deviated;
        public TrafficCondition traffic;
        public CrossingOutcome outcome;

        // Draft F3 rubric. Preserve raw observations. No inferred stop when unobserved.
        public float? Score => !pressed ? 0f : traffic == TrafficCondition.Unknown ? (float?)null :
            traffic == TrafficCondition.Moving ? 0.5f : 1f;
    }
}
