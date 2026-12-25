// Steers the game's camera with the right stick of the gamepad until it looks where the hand or the head points.
// How fast a game turns at which deflection is different everywhere (dead zone, curve, sensitivity), so it is learned while playing and kept per game.
using System;
using System.Globalization;
using UnityEngine;

namespace GUVR
{
    class Stick
    {
        const int N = 20; readonly float[] speed = new float[N + 1]; readonly string key; float flip = 1, oldErr, goal, wrong, right, last, before, rate, saveAt, idle, still; public float sent; public bool dead, slow; float heldAt, heldFor, stopAt; float full, aliveAt = -9, flipAt = -99, flipFirst = 1; int flips; bool flipLocked; bool resting, changed; public static bool Held; /* the game itself moves the player and turns the camera: nothing to learn from that */ public static bool Judge = true; /* false while the player walks: many cameras swing behind the figure by themselves then */ public float Coast { get { return coast; } } public bool moved; int stops; public bool steep;   // the camera looks almost straight up or down: only there an end means "wrong way"
        public Stick(string key)
        {
            this.key = key; Fresh(); kept = coast = Mathf.Clamp(Cfg.F(key + "Coast", .02f), .01f, .2f); string[] s = Cfg.List(key); if (s.Length != N + 2) return; float v; for (int i = 0; i <= N + 1; i++) { if (!float.TryParse(s[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) { Fresh(); return; } if (i == 0) flip = v < 0 ? -1 : 1; else speed[i - 1] = v; } if (speed[N] > 20 && speed[N - 3] < 5) { Fresh(); return; } /* spoiled by an older version: nothing at almost full deflection */ moved = true;
        }
        void Fresh() { flip = 1; for (int i = 0; i <= N; i++) speed[i] = Mathf.Max(0, (i / (float)N - .2f) / .8f) * 170; }
        public void Forget() { Fresh(); dead = moved = slow = false; still = full = 0; Soft(); Cfg.Set(key, ""); }
        public void Again() { if (dead && !moved) { dead = false; still = 0; } }
        public void Soft() { sent = last = before = rate = goal = heldFor = offSpeed = 0; oldErr = float.NaN; resting = false; }
        // err: degrees still missing, seen: degrees the camera turned since the last frame. Returns the deflection, -1..1
        public float Step(float err, float seen, float dt)
        {
            dt = Mathf.Clamp(dt, .002f, .1f); float v = seen / dt; rate = Mathf.Lerp(rate, v, .5f); if (Held) { heldFor = offSpeed = still = wrong = 0; if (Mathf.Abs(v) > .5f) aliveAt = Time.unscaledTime; } else { AtLeast(v, dt); Learn(v, dt); Coasting(seen, v, dt); } Swinging(err, dt); float g = float.IsNaN(oldErr) ? 0 : Mathf.Clamp(Mathf.DeltaAngle(oldErr, err) / dt + v, -400, 400); oldErr = err; goal = Mathf.Lerp(goal, g, 1 - Mathf.Exp(-dt * (Mathf.Abs(g) < Mathf.Abs(goal) ? 30 : 12))); /* how fast the hand itself turns: the camera goes along instead of running after it */ if (Mathf.Abs(err) < (resting ? .9f : .35f) && Mathf.Abs(goal) < 4) { resting = true; return Put(0); } resting = false;
            float left = err - (ease < 1 ? 0 : rate * coast), turn = left * 9 * ease * Mathf.Clamp(Cfg.F("AimSpeed", .35f) / .35f, .2f, 2.2f) + goal * .8f, want = Mathf.Clamp(Mathf.Abs(turn), 2, 2000), o = 1; if (left * err < 0 && Mathf.Abs(goal) < 4) return Put(0); for (int i = 0; i < N; i++) if (speed[i + 1] >= want) { float a = speed[i], b = speed[i + 1]; o = (i + (b > a ? Mathf.Clamp01((want - a) / (b - a)) : 1)) / N; break; } return Put(Mathf.Max(o, Harder(err, v, dt)) * Mathf.Sign(turn) * flip);
        }
        // A camera without any run-out that takes a full step in every picture (Scanner Sombre): braking for a run-out that never comes throws it to the other side, picture by picture, and the aim trembles by some degrees.
        // Known by the goal changing sides again and again while the hand is still. Then the steps get smaller and nothing is expected to run out.
        float ease = 1, swing; bool saidSwing;
        void Swinging(float err, float dt)
        {
            swing = Mathf.Max(0, swing - dt * 5); if (ease < 1) ease = Mathf.Min(.95f, ease + dt * .01f); if (float.IsNaN(oldErr) || err * oldErr >= 0 || Mathf.Abs(err) < .35f || Mathf.Abs(err) > 6 || Mathf.Abs(goal) > 25 || ++swing < 5) return;
            swing = 0; if (ease <= .1f || !Fixes.May(Fix.StickSwing, key + " swings around the hand")) return; ease = Mathf.Max(.1f, ease * .6f); if (!saidSwing) { saidSwing = true; Native.guvr_log(key + ": the camera swings around the hand, steered more gently"); }
        }
        // A curve spoiled by a camera flight of the game says a touch is enough, and the game's dead zone swallows it: the camera would hang there forever. So when it stands still or creeps far from the goal the stick is
        // pushed slowly harder until it comes along. What it does then is learned as usual, and that sets the curve right again.
        float push, hung; float Harder(float err, float v, float dt)
        {
            if (Mathf.Abs(err) < 5 || Held || Mathf.Sign(err) != Mathf.Sign(pushTo)) { pushTo = err; push = hung = 0; return 0; } if (Mathf.Abs(v) > Mathf.Min(20, Mathf.Abs(err) * .5f)) { hung = 0; return push; }
            if ((hung += dt) > .6f) push = Mathf.Min(.6f, Mathf.Max(push, Mathf.Abs(sent)) + dt * .3f); return push;
        }
        float pushTo;
        // Most games let the camera run out softly after the stick is let go. How long is measured at every release: the way it still turns, for each degree per second it had. Without counting on it the camera
        // runs past the hand and has to come back.
        float coast = .02f, kept = .02f, offSpeed, offWay, offFor;
        void Coasting(float seen, float v, float dt)
        {
            bool off = Mathf.Abs(sent) < .02f; if (offSpeed == 0) { if (off && last != sent && Mathf.Abs(rate) > 40) { offSpeed = rate; offWay = offFor = 0; } return; }
            offWay += seen; offFor += dt; float lost = offSpeed - rate; bool slower = lost * offSpeed > .6f * offSpeed * offSpeed;
            if (off && !slower && offFor < .4f) return; if (slower && offWay * offSpeed > 0) { coast = Mathf.Lerp(coast, Mathf.Clamp(offWay / lost, .01f, .2f), .5f); if (Mathf.Abs(coast - kept) > .2f * kept) { kept = coast; Cfg.Set(key + "Coast", coast.ToString("0.###", CultureInfo.InvariantCulture)); } } offSpeed = 0;
        }
        float Put(float o) { float now = Time.unscaledTime; if (now - putAt > .5f) sendSince = -1; /* nobody aimed in between (a menu): what was before says nothing about now */ putAt = now; if (Mathf.Abs(o) > .3f) { if (sendSince < 0) sendSince = now; sentAt = now; } else if (now - sentAt > .5f) sendSince = -1; before = last; last = sent; sent = o; return o; }
        // the stick is pushed for three seconds and the camera does not answer at all: a menu over a 3D picture, a loading picture, a film
        float sendSince = -1, sentAt = -9, putAt = -9; public bool Ignored { get { float now = Time.unscaledTime; return sendSince >= 0 && now - putAt < .5f && now - sendSince > 3 && now - aliveAt > 3; } } public bool Alive { get { return Time.unscaledTime - aliveAt < 3; } }
        // Faster than the curve says: then every deflection is far too strong, the camera shoots past the hand, back again and so on without end (Sludge Life). While it swings no deflection is ever held long enough
        // to be measured, but one thing is certain: the strongest of the last ones turns at least this fast. Too high a value only aims a little slower and is corrected by the next calm measurement.
        int quick; float quickAt; void AtLeast(float v, float dt)
        {
            float a = Mathf.Max(Mathf.Abs(sent), Mathf.Max(Mathf.Abs(last), Mathf.Abs(before))), s = Mathf.Abs(v), now = Time.unscaledTime; if (a < .1f || s < 20 || s > 600 /* a flight of the game's own camera */ || s * dt > 25 || (v * sent <= 0 && v * last <= 0 && v * before <= 0)) return; int i = Mathf.Clamp(Mathf.RoundToInt(a * N + .48f), 1, N);
            if (s < speed[i] * 1.3f + 10) return; if (now - quickAt > .5f) quick = 0; quickAt = now; if (++quick < (Judge ? 3 : 8)) return; for (int n = i; n <= N; n++) if (speed[n] < s * .95f) speed[n] = s * .95f; changed = moved = true;
        }
        // what the camera does now is the answer to the deflection of the frame before
        void Learn(float v, float dt)
        {
            float o = sent; if (Mathf.Abs(o - heldAt) > .08f) { heldAt = o; heldFor = 0; } else heldFor += dt; /* while the camera still runs up or out its speed says nothing about this deflection */ if (heldFor < .1f) return; if (Mathf.Abs(o) < .03f || Mathf.Abs(o - last) > .08f || Mathf.Abs(o - before) > .12f) { return; } float a = Mathf.Abs(o), s = v * Mathf.Sign(o) * flip; int i = Mathf.Clamp(Mathf.RoundToInt(a * N), 1, N);
            if (a > .6f) { if (Mathf.Abs(v) < .5f) { still += dt; if (still > 2.5f && !moved) dead = true; /* full deflection and the camera sits at its end (looking straight down or up): an inverted direction never shows a wrong movement there */ if (!moved && stops >= 2 && Time.unscaledTime - stopAt > 6) stops = 0; /* waking up on the back: nothing learned yet, held for a while, and already at the end */ if (still > 1f && stops < 2 && steep && right < .5f) { stopAt = Time.unscaledTime; /* elsewhere the game limits the view (a desk, a seat): the direction was right */ stops++; still = 0; flip = -flip; Native.guvr_log(key + ": the camera stands at its end, trying the other direction"); } } else { still = 0; if (s < -3) { if (!Judge || flipLocked) return; wrong += dt; /* a camera that bumps into a wall also moves the wrong way for a moment */ if (wrong > (right > 1 ? 2f : .3f)) { float now = Time.unscaledTime; if (now - flipAt > 6) { flipFirst = flip; flips = 0; } flipAt = now; if (++flips >= 3) { flip = flipFirst; flipLocked = true; wrong = right = 0; Native.guvr_log(key + ": the camera turns by itself, the direction stays as it was"); return; } flip = -flip; wrong = right = 0; changed = true; Native.guvr_log(key + ": this direction is inverted in the game"); } return; } wrong = Mathf.Max(0, wrong - dt); if (s > 5) { moved = true; right += dt; stops = 0; } if (a > .97f && (full += dt) > .9f && speed[N] < 65) slow = true; } } if (s > 5) aliveAt = Time.unscaledTime; if (s < 0 || Mathf.Abs(v) > 900) return;
            /* standing still only counts while the camera answers the stick at all: a loading picture, a film or a lesson hold it, and the curve would sink to nothing. At full deflection it is an end */ if (Mathf.Abs(v) < .5f && (a > .6f || Time.unscaledTime - aliveAt > 1.5f)) return;
            /* near the end of its way the camera creeps: that is no speed of this deflection */ if (s < speed[i] * .3f && (steep || heldFor < .6f)) return; float k = 1 - Mathf.Exp(-dt * 8), old = speed[i]; speed[i] = Mathf.Lerp(old, s, k); if (Mathf.Abs(speed[i] - old) > .02f) changed = true; for (int n = i + 1; n <= N; n++) if (speed[n] < speed[i]) speed[n] = speed[i]; for (int n = i - 1; n >= 0; n--) if (speed[n] > speed[i]) speed[n] = speed[i];
            if (changed && moved && speed[N] > 20 && Time.unscaledTime > saveAt) { saveAt = Time.unscaledTime + 20; changed = false; string t = flip < 0 ? "-1" : "1"; foreach (float x in speed) t += "," + x.ToString("0.#", CultureInfo.InvariantCulture); Cfg.Set(key, t); }
        }
    }
}
