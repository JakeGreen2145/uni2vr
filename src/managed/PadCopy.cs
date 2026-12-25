// A gamepad nobody plays with: a streaming program plugs in a virtual one (Virtual Desktop: "Gamepad Emulation"), that repeats the VR controllers or reports the same press all the time.
// For Uni2VR it looks like a real gamepad in use, and the controllers would let go as soon as no button on them is held. No Unity in here, so it can be tried without a game (tools/sim/PadCopyTest.cs).
using System;

namespace GUVR
{
    class PadCopy
    {
        const float Near = .4f, Alone = 1.5f;   // seconds: the copy comes with the hand, a real one plays on without it
        float handAt = -99, padFrom, sameFrom, backFrom = -99, movedAt = -99; bool was, judged, stuck; int follows, backs; double sum = -1; readonly float[] place = new float[14]; readonly float[] placeAt = { -99, -99 };
        public bool Copy;          // this gamepad is left out, for the game too
        public bool ThisPress;     // at least what is held right now came from the hand (or it is too early to say)
        // A controller in a hand is never quite still, one on the table is. While it is held, no gamepad takes over.
        public bool InHand(float now) { return now - movedAt < 5; }
        // i: 0 or 1; p: from at on x y z and the four of the rotation
        public void Moves(int i, bool seen, float[] p, int at, float now)
        {
            int k = i * 7; if (!seen) { placeAt[i] = -99; return; } float dx = p[at] - place[k], dy = p[at + 1] - place[k + 1], dz = p[at + 2] - place[k + 2], dot = 0; for (int j = 3; j < 7; j++) dot += p[at + j] * place[k + j];
            bool fresh = now - placeAt[i] > 1; if (!fresh && (dx * dx + dy * dy + dz * dz > .003f * .003f || Math.Abs(dot) < .99996f /* 1 degree */)) { movedAt = now; fresh = true; } if (fresh) { placeAt[i] = now; for (int j = 0; j < 7; j++) place[k + j] = p[at + j]; }
        }
        // hand: anything on the VR controllers is pressed or pushed; pad: the same on the gamepad; state: any number that changes with it. True: Copy has changed.
        public bool Step(bool hand, bool pad, double state, float now)
        {
            bool old = Copy; if (hand) handAt = now; bool near = now - handAt < Near, held = InHand(now); if (state != sum) { sum = state; sameFrom = now; if (stuck) { stuck = Copy = false; } }
            if (!pad) { was = judged = ThisPress = false; return Copy != old; }
            if (!was) { was = true; judged = false; padFrom = now; ThisPress = true; }
            if (!judged) { if (near) { judged = true; if (++follows >= 3) Copy = true; } else if (now - padFrom > .12f) { judged = true; if (!held) follows = 0; ThisPress = false; } }
            if (now - Math.Max(padFrom, handAt) > Alone) { ThisPress = false; if (!held) { Copy = stuck = false; follows = backs = 0; } else if (!Copy && now - sameFrom > Alone) Copy = stuck = true; }   // held for long while the hands rest: a real one after all. Always exactly the same while the hands move: nobody holds it
            return Copy != old;
        }
        // The player went back to the controllers. Again and again within a short time: whatever that gamepad is, nobody plays with it.
        public bool Back(float now) { backs = now - backFrom < 5 ? backs + 1 : 1; backFrom = now; if (backs < 4 || Copy) return false; Copy = true; return true; }
    }
}
