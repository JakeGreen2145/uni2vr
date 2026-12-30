using System;
using GUVR;

static class TrackingTest
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static void Sample(float[] v, int hand, bool valid, float trigger, float x, float click)
    {
        v[hand] = valid ? 1 : 0;
        v[hand + 1] = 2;
        v[hand + 15] = trigger;
        v[hand + 17] = x;
        v[hand + 19] = click;
        v[hand + 23] = 1;
    }

    static void Filter(ref HandInputGate gate, float[] v, int hand, bool blocked, bool lost)
    {
        bool interrupted;
        float[] before = (float[])v.Clone();
        Check(gate.Filter(v, hand, out interrupted) == blocked, "Unexpected gate state");
        Check(interrupted == lost, "Unexpected loss edge");
        for (int i = 0; i < v.Length; i++)
        {
            float expected = blocked && i >= hand + 15 && i <= hand + 23 ? 0 : before[i];
            Check(v[i] == expected, "Unexpected value at index " + i);
        }
    }

    public static void Main()
    {
        var v = new float[48];
        var left = new HandInputGate();
        var right = new HandInputGate();

        Sample(v, 0, true, .8f, -.8f, 1);
        Sample(v, 24, false, .9f, .9f, 1);
        Filter(ref left, v, 0, false, false);
        Filter(ref right, v, 24, false, false); // Never tracked, with live actions.
        Sample(v, 24, true, .9f, .9f, 1);
        Filter(ref right, v, 24, false, false); // A first valid sample may be held.

        Sample(v, 24, false, .9f, .9f, 1);
        Filter(ref right, v, 24, true, true);   // Invalid pose can carry live actions.
        Filter(ref left, v, 0, false, false);
        Array.Clear(v, 24, 24);
        Filter(ref right, v, 24, true, false); // Invalid zeros cannot re-arm.
        Sample(v, 24, true, .9f, .9f, 1);
        Filter(ref right, v, 24, true, false);
        Sample(v, 24, true, 0, -.8f, 0);
        Filter(ref right, v, 24, true, false);
        Sample(v, 24, true, 0, 0, 0);
        v[46] = 1;
        Filter(ref right, v, 24, true, false); // A held menu button still blocks.
        Sample(v, 24, true, .02f, -.04f, 0);
        Filter(ref right, v, 24, true, false); // Consume the fresh neutral sample.
        Sample(v, 24, true, .9f, .9f, 1);
        Filter(ref right, v, 24, false, false);

        Array.Clear(v, 0, v.Length);
        Filter(ref left, v, 0, true, true);    // XR focus loss zeroes both hands.
        Filter(ref right, v, 24, true, true);
        Sample(v, 0, true, .8f, -.8f, 1);
        Sample(v, 24, true, 0, 0, 0);
        Filter(ref left, v, 0, true, false);
        Filter(ref right, v, 24, true, false);
        Sample(v, 24, true, .9f, .9f, 1);
        Filter(ref right, v, 24, false, false); // Each hand re-arms independently.
        Sample(v, 0, true, .8f, -.8f, 1);
        Filter(ref left, v, 0, true, false);
        Sample(v, 0, true, 0, 0, 0);
        Filter(ref left, v, 0, true, false);
        Sample(v, 0, true, .8f, -.8f, 1);
        Filter(ref left, v, 0, false, false);
        Console.WriteLine("Tracking gate tests passed.");
    }
}
