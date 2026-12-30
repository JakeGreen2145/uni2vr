using System;

namespace GUVR
{
    internal struct HandInputGate
    {
        enum State { NeverTracked, Tracking, Interrupted }
        State state;

        // Pose validity is independent of actions. Invalid samples cannot re-arm the hand,
        // even when the runtime zeroes the whole sample after losing XR focus.
        public bool Filter(float[] sample, int hand, out bool lost)
        {
            bool valid = sample[hand] > .5f;
            lost = !valid && state == State.Tracking;
            if (lost) state = State.Interrupted;
            if (state != State.Interrupted)
            {
                if (valid) state = State.Tracking;
                return false;
            }

            if (valid && Neutral(sample, hand)) state = State.Tracking;
            Array.Clear(sample, hand + 15, 9);
            return true;
        }

        static bool Neutral(float[] sample, int hand)
        {
            for (int i = 15; i < 19; i++)
                if (!(Math.Abs(sample[hand + i]) <= .1f)) return false;
            for (int i = 19; i < 23; i++)
                if (!(Math.Abs(sample[hand + i]) < .5f)) return false;
            return true; // Touch is passive and need not be released.
        }
    }
}
