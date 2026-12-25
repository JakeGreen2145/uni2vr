// "Show HUD" off: when does the panel have to be shown all the same, because a menu lies on it? A visible mouse cursor alone says nothing, many games leave it on while playing. Knows nothing of Unity: tools/sim/HudGateTest.cs.
using System;

namespace GUVR
{
    class HudGate
    {
        public struct In
        {
            public bool world, frozen, menu;    // there is a 3D camera; the game's time stands still; the controls think a menu is open
            public int buttons; public bool chosen;   // clickable on the screen; the game has selected one of them
            public float stick, x, y, z, unit;  // how far the walking stick is moved; where the player stands; one metre
            public bool opener;                 // Start, Back or Esc was pressed
            public int scene;                   // which camera shows the world
            public int painted;                 // cells of the panel (of 576) with something on them, -1 = not measured
        }
        public string Why = "no picture yet";
        public bool Show = true;   // a menu needs the panel
        bool playing, opened, chosen, pressed, still; float rest, push, px, py, pz, askAt = -9, over, under; int had, low = -1, from, scene; float going;

        public bool Step(In i, float dt, float now)
        {
            bool press = i.opener && !pressed, pick = i.chosen && !chosen; pressed = i.opener; chosen = i.chosen;
            if (i.scene != scene) { scene = i.scene; playing = opened = false; askAt = -9; low = -1; going = 0; }
            if (!i.world || i.frozen) { Why = i.world ? "the game is paused" : "no 3D camera"; playing = opened = false; askAt = -9; rest = push = 0; low = -1; return Show = true; }
            bool walks = Walks(i, dt); going = i.stick >= .3f && !i.menu ? going + dt : 0; if (going > 1.5f) { going = 0; walks = true; }   // a menu nobody can tell from the game: whoever holds the stick that long plays
            // a menu nothing else tells of (no cursor, no buttons, the time runs on): Start was pressed, and right after it there is much more on the panel
            if (i.painted >= 0)
            {
                if (low < 0) low = i.painted; if (press && !opened) { askAt = now; from = low; over = 0; }
                if (!opened) { if (now - askAt < 1.5f) { over = i.painted >= from + 24 ? over + dt : 0; if (over > .1f) { opened = true; under = 0; } } else low = i.painted; }
                else { under = i.painted < from + 12 ? under + dt : 0; if (under > .15f || walks) { opened = false; askAt = -9; low = i.painted; } }
            }
            if (!i.menu) playing = false;
            else if (playing) { if (press || pick || i.buttons > had + 1) playing = false; else if (i.buttons < had) had = i.buttons; }
            else if (walks) { playing = true; had = i.buttons; }
            Why = opened ? "opened with Start" : "a menu is open"; return Show = opened || i.menu && !playing;
        }
        // stood still, then the stick was moved, then the player moved: no menu does that, its background moves by itself or not at all
        bool Walks(In i, float dt)
        {
            float x = i.x - px, y = i.y - py, z = i.z - pz, u = Math.Max(i.unit, .01f), d = (float)Math.Sqrt(x * x + y * y + z * z);
            if (i.stick < .3f) { push = 0; still = false; if (d > .03f * u) { rest = 0; px = i.x; py = i.y; pz = i.z; } else rest += dt; return false; }
            if (push == 0) still = rest >= .3f; push += dt; if (!still || push > 2.5f || d < .5f * u) return false; still = false; rest = 0; return true;
        }
    }
}
