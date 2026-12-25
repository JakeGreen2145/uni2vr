// A streaming program can plug in a virtual gamepad that repeats the VR controllers (Virtual Desktop: "Gamepad Emulation"). For the game that is a second player on the same buttons,
// and for Uni2VR it looks like a real gamepad that is used all the time: the controllers would let go after every press. No Unity in here, so it can be tried without a game.
using System;

namespace GUVR
{
    class PadCopy
    {
        const float Near = .4f, Alone = 1.5f;   // seconds: the copy comes with the hand, a real one plays on without it
        float handAt = -99, padFrom, backFrom = -99; bool was, judged; int follows, backs;
        public bool Copy;          // this gamepad only repeats the controllers
        public bool ThisPress;     // at least what is held right now came from the hand (or it is too early to say)
        // hand: anything on the VR controllers is pressed or pushed; pad: the same on the gamepad. True: Copy has changed.
        public bool Step(bool hand, bool pad, float now)
        {
            bool old = Copy; if (hand) handAt = now; bool near = now - handAt < Near;
            if (!pad) { was = judged = ThisPress = false; return false; }
            if (!was) { was = true; judged = false; padFrom = now; ThisPress = true; }
            if (!judged) { if (near) { judged = true; if (++follows >= 3) Copy = true; } else if (now - padFrom > .12f) { judged = true; follows = 0; ThisPress = false; } }
            if (now - Math.Max(padFrom, handAt) > Alone) { ThisPress = Copy = false; follows = backs = 0; }   // held for long while the hands rest: a real one after all
            return Copy != old;
        }
        // The player went back to the controllers. Again and again within a short time: whatever that gamepad is, nobody plays with it.
        public bool Back(float now) { backs = now - backFrom < 5 ? backs + 1 : 1; backFrom = now; if (backs < 4 || Copy) return false; Copy = true; return true; }
    }
}
