// "Show HUD" off. Most of a HUD lies on the panel, and that is simply not shown. The rest hangs in the world: on a 3D camera of the game, on the player, or as marks that turn to the camera wherever it looks
// (crosshairs in the distance, names, arrows at a target). Those are left out while the eyes are drawn; signs and screens that belong to the world do none of this and stay.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    static class HudHide
    {
        class Part { public Canvas c; public Renderer r; public Transform t; public bool on, sure, out_; public int hits; public Vector3 pos, local, size; public Quaternion turn; public bool known; }
        static List<Part> all = new List<Part>(); static float next; static int told = -1; static bool active; public static bool Active { get { return active; } }

        public static void Look(bool want, Camera cam, Vector3 at, Quaternion rot, float unit)
        {
            active = want; if (!want) { if (all.Count > 0) all.Clear(); next = 0; told = -1; return; } if (cam == null) return;
            if (Time.unscaledTime > next)
            {
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); Transform ct = cam.transform; Dictionary<Transform, Part> old = new Dictionary<Transform, Part>(); foreach (Part p in all) if (p.t != null) old[p.t] = p; List<Part> fresh = new List<Part>();
                foreach (Canvas c in UnityEngine.Object.FindObjectsOfType<Canvas>()) if (c.isRootCanvas && c.enabled && c.renderMode == RenderMode.WorldSpace) Add(c.transform, c, null, ct, old, fresh);
                foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>()) { if (!r.enabled) continue; if (Ty.Of(r).Name != "SpriteRenderer" && !Bare.HasText(r)) continue; Add(r.transform, null, r, ct, old, fresh); if (fresh.Count > 400) break; }
                all = fresh; next = Time.unscaledTime + Mathf.Clamp((float)w.Elapsed.TotalMilliseconds * .3f, 1, 15);
            }
            Vector3 fwd = rot * Vector3.forward; int n = 0;
            foreach (Part p in all)
            {
                if (p.t == null) continue; if (p.on) n++; if (p.sure) continue; Vector3 pos = p.t.position, d = pos - at, local = Quaternion.Inverse(rot) * d; Quaternion q = p.t.rotation; if (!p.known) { p.known = true; Keep(p, pos, local, q); continue; }
                float self = Turn(p.turn, q), way = (pos - p.pos).magnitude, far = d.magnitude; if (self < 4 && way < Mathf.Max(.5f * unit, .03f * far)) continue;
                Vector3 f = q * Vector3.forward; bool faces = self > 3 && (Mathf.Abs(Vector3.Dot(f, fwd)) > .998f || Mathf.Abs(Vector3.Dot(f, d.normalized)) > .998f), carried = way > .02f * far && (local - p.local).magnitude < .03f * far;
                // flat pictures that turn to the player are often things or creatures of the world: only a letter or something fixed to the view counts
                bool hit = carried || faces && (p.c != null || p.t.gameObject.layer == 5 || Bare.HasText(p.r)); if (hit) { p.hits = Mathf.Min(p.hits + 1, 6); if (p.hits >= 3) p.on = true; } else if (--p.hits < 0) { p.hits = 0; p.on = false; } Keep(p, pos, local, q);
            }
            if (n != told && (told < 0 || Cfg.B("Debug", false))) { told = n; string s = ""; foreach (Part p in all) if (p.on && p.t != null && s.Length < 200) s += " " + p.t.name; Native.guvr_log("HUD off: " + n + " of " + all.Count + " signs in the world belong to it" + s); }
        }
        static float Turn(Quaternion a, Quaternion b) { return Mathf.Max(Vector3.Angle(a * Vector3.forward, b * Vector3.forward), Vector3.Angle(a * Vector3.up, b * Vector3.up)); }
        static void Keep(Part p, Vector3 pos, Vector3 local, Quaternion q) { p.pos = pos; p.local = local; p.turn = q; }
        static void Add(Transform t, Canvas c, Renderer r, Transform cam, Dictionary<Transform, Part> old, List<Part> to)
        {
            Part p; if (!old.TryGetValue(t, out p)) { p = new Part(); p.t = t; p.c = c; p.r = r; if (t.IsChildOf(cam)) p.on = p.sure = true; } to.Add(p);
        }
        // a canvas switched off and on again would be built anew in every picture, one of no size costs nothing
        public static void On()
        {
            if (!active) return; foreach (Part p in all) { if (!p.on || p.t == null) continue; if (p.c != null) { p.size = p.t.localScale; p.t.localScale = p.size * 1e-6f; p.out_ = true; } else if (p.r != null && p.r.enabled) { p.r.enabled = false; p.out_ = true; } }
        }
        public static void Off() { foreach (Part p in all) if (p.out_) { p.out_ = false; if (p.t == null) continue; if (p.c != null) p.t.localScale = p.size; else if (p.r != null) p.r.enabled = true; } }
    }
}
