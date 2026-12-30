using System;

namespace GUVR
{
    internal struct HandInputGate
    {
        enum State { NeverTracked, Tracking, Interrupted }
        State state;

        // Pose validity is independent of actions. Invalid samples cannot re-arm the hand,
        // even when the runtime zeroes the whole sample after losing XR focus.
        public bool Filter(float[] sample, int hand, int physicalHand, out bool lost)
        {
            // guvr_input swaps poses and actions for left-handed play, except the Menu slots.
            int offset = hand * 24, menu = physicalHand * 24 + 22;
            bool valid = sample[offset] > .5f;
            lost = !valid && state == State.Tracking;
            if (lost) state = State.Interrupted;
            if (state != State.Interrupted)
            {
                if (valid) state = State.Tracking;
                return false;
            }

            if (valid && Neutral(sample, offset, menu)) state = State.Tracking;
            Array.Clear(sample, offset + 15, 7);
            sample[menu] = sample[offset + 23] = 0;
            return true;
        }

        static bool Neutral(float[] sample, int hand, int menu)
        {
            for (int i = 15; i < 19; i++)
                if (!(Math.Abs(sample[hand + i]) <= .1f)) return false;
            for (int i = 19; i < 22; i++)
                if (!(Math.Abs(sample[hand + i]) < .5f)) return false;
            return Math.Abs(sample[menu]) < .5f; // Touch is passive and need not be released.
        }
    }
}
