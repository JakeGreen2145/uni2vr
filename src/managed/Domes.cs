// Sky, clouds and stars that a game builds as a sphere or plane around its own camera (Tenkoku and other sky add-ons, hand made sky domes). The game carries it along with its camera, so on a monitor nobody gets
// closer to it. In VR the eyes stand beside that camera and see how small the sphere is: it lies over the player like a bell. While an eye is drawn it is centred on that eye, then it is as far away as it looks.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    static class Domes
    {
        class Dome { public Transform t; public Vector3 off, from; public bool on, told; public int bad; public Vector3 lp; }
        static readonly List<Dome> all = new List<Dome>(); static readonly HashSet<string> seen = new HashSet<string>(); static readonly string[] words = { "sky", "cloud", "stars", "starfield", "atmos", "dome", "galaxy", "nebula", "aurora", "horizon", "moon" };

        static bool Sky(Renderer r)
        {
            string n = r.name; if (r.transform.parent != null) n += " " + r.transform.parent.name; bool back = false, solid = false;
            foreach (Material m in Bare.Shared(r)) { if (m == null) return false; if (m.renderQueue >= 2450 && m.renderQueue < 2500) return false; if (m.renderQueue < 1500) back = true; else if (m.renderQueue < 2500) solid = true; if (m.shader != null) n += " " + m.shader.name; }
            if (back) return true; n = n.ToLower(); if (solid) return n.Contains("skydome") || n.Contains("skysphere") || n.Contains("skybox"); /* rocks and sails of a ship called "Cloud Catcher" are no clouds (Yonder) */ foreach (string w in words) if (n.Contains(w)) return true; return false;
        }
        // Now and then: what surrounds the game's camera?
        public static IEnumerator Scan()
        {
            if (!Fixes.On(Fix.SkyDomes) || Rig.I == null || Rig.I.Main == null) { all.Clear(); yield break; } Camera c = Rig.I.Main; Vector3 p = c.transform.position; all.RemoveAll(delegate(Dome d) { return d.t == null; }); bool debug = Cfg.B("Debug", false);
            foreach (Object o in Slow.Find(typeof(MeshRenderer), false, .8f))
            {
                yield return null; if (c == null) yield break; MeshRenderer r = o as MeshRenderer; if (r == null || !r.enabled || (c.cullingMask & 1 << r.gameObject.layer) == 0) continue; Bounds b = r.bounds; float size = Mathf.Min(b.extents.x, b.extents.z); if (size < 3 || Mathf.Abs(b.center.x - p.x) > size || Mathf.Abs(b.center.z - p.z) > size) continue;
                Transform t = r.transform; if (debug && seen.Add(r.name)) { string s = ""; foreach (Material m in Bare.Shared(r)) if (m != null) s += " q" + m.renderQueue + " " + (m.shader == null ? "" : m.shader.name); string up = ""; for (Transform u = t.parent; u != null; u = u.parent) up += " < " + u.name; Native.guvr_log("around the camera: " + r.name + up + " layer " + r.gameObject.layer + " pivot " + (t.position - p).Txt("F2") + " extents " + b.extents.Txt("F1") + s); }
                if (t.IsChildOf(c.transform) || !Sky(r) || r.GetComponent<Collider>() != null || all.Exists(delegate(Dome x) { return x.t == t; })) continue;
                Dome d = new Dome(); d.t = t; d.from = p; d.off = t.position - p; all.Add(d);
            }
        }
        // Once per frame, before the eyes, with everything where the game left it. real: the game's camera
        static Vector3 before;
        public static void Look(Vector3 real)
        {
            bool jump = (real - before).sqrMagnitude > 25; before = real;   // loaded, or a big world set back to its middle: everything jumps along
            for (int i = 0; i < all.Count; i++)
            {
                Dome d = all[i]; if (d.t == null) continue; Vector3 o = d.t.position - real, m = o - d.off, w = real - d.from; m.y = w.y = 0; float way = w.magnitude; if (jump) { d.off = o; d.from = real; continue; }
                if (m.magnitude > .1f + way * .02f) { d.off = o; d.from = real; if (way > .05f && ++d.bad > 5) d.on = false; continue; }   // it stands in the world
                if (way < 1 && (d.on || new Vector2(o.x, o.z).magnitude > .01f)) continue;   /* exactly in the camera: no accident. The old distance stays until then: step by step everything would seem to come along */ d.bad = 0; d.off = o; d.from = real; if (d.on || !Fixes.May(Fix.SkyDomes, d.t.name)) continue; d.on = true; if (!d.told) { d.told = true; Native.guvr_log("sky around the game's camera, centred on each eye: " + d.t.name); }
            }
        }
        static bool Below(Transform t) { for (Transform u = t.parent; u != null; u = u.parent) for (int i = 0; i < all.Count; i++) if (all[i].on && all[i].t == u) return true; return false; }
        static bool moved; public static void On(Vector3 by) { Off(); moved = true; for (int i = 0; i < all.Count; i++) { Dome d = all[i]; if (!d.on || d.t == null) continue; d.lp = d.t.localPosition; if (!Below(d.t)) d.t.position += by; } }
        public static void Off() { if (!moved) return; moved = false; for (int i = 0; i < all.Count; i++) { Dome d = all[i]; if (d.on && d.t != null) d.t.localPosition = d.lp; } }
    }
}
