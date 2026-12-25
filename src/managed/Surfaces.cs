// Where does the beam meet something that can be SEEN? Games put colliders around their things that are larger than the thing itself, and invisible walls and boxes everywhere. The dot on
// such a border hangs in the air, is seen double and does not tell what is pointed at. Only the distance of the dot is decided here: what the game gets as its mouse does not depend on it
// beyond that. In doubt a collider counts as visible, then everything is as it was.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    static class Surfaces
    {
        class Own { public Renderer[] r; public float till; } static readonly Dictionary<int, Own> own = new Dictionary<int, Own>();
        static readonly List<Bounds> seen = new List<Bounds>(); static float next; static bool useless, told;

        // The distance at which this collider's thing is really met, or something beyond all measure when the beam goes past everything that can be seen of it.
        public static float At(Collider c, bool near, Vector3 o, Vector3 d, float hit, float unit)
        {
            string kind = Ty.Of(c).Name; if (kind == "TerrainCollider") return hit; bool round = kind == "BoxCollider" || kind == "SphereCollider" || kind == "CapsuleCollider";
            {
                bool any = false; float best = float.MaxValue; foreach (Renderer r in Of(c))
                {
                    if (r == null || !r.enabled) continue; any = true; if (!round) return hit; /* a mesh: its surface is what is seen */ Bounds b = r.bounds; float t = Enter(b.min, b.max, o, d); if (t >= 0 && t < best) best = t;
                }
                if (near && !any) return hit; /* something beside it is drawn (Rig.Visible) */ if (best < float.MaxValue) return Mathf.Max(hit, best);
            }
            if (Holds(o + d * hit, unit)) return hit; if (!told) { told = true; Fixes.May(Fix.VisibleSurface, "the dot goes on through " + c.name + ", nothing can be seen there"); } return float.MaxValue;
        }
        static Renderer[] Of(Collider c)
        {
            Own w; int id = c.GetInstanceID(); if (own.TryGetValue(id, out w) && Time.unscaledTime < w.till) return w.r; if (own.Count > 500) own.Clear();
            w = new Own(); w.r = c.GetComponentsInChildren<Renderer>(); w.till = Time.unscaledTime + 5; own[id] = w; return w.r;
        }
        // where the beam goes into a box, 0 from inside, -1 past it
        public static float Enter(Vector3 lo, Vector3 hi, Vector3 o, Vector3 d)
        {
            float a = 0, b = float.MaxValue; for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(d[k]) < 1e-7f) { if (o[k] < lo[k] || o[k] > hi[k]) return -1; continue; }
                float s = (lo[k] - o[k]) / d[k], t = (hi[k] - o[k]) / d[k]; if (s > t) { float x = s; s = t; t = x; } if (s > a) a = s; if (t < b) b = t; if (a > b) return -1;
            }
            return a;
        }
        // Is anything drawn at this place, whatever it belongs to? Many games keep their colliders apart from what is seen.
        static bool Holds(Vector3 p, float unit)
        {
            if (Time.unscaledTime > next) Collect(unit); if (useless) return true; float m = .05f * unit;
            for (int i = 0; i < seen.Count; i++) { Vector3 a = seen[i].min, z = seen[i].max; if (p.x >= a.x - m && p.x <= z.x + m && p.y >= a.y - m && p.y <= z.y + m && p.z >= a.z - m && p.z <= z.z + m) return true; } return false;
        }
        static readonly string[] cards = { "GPUInstancer.GPUInstancerManager", "AwesomeTechnologies.VegetationSystem", "AwesomeTechnologies.VegetationSystem.VegetationSystemPro" };
        static void Collect(float unit)
        {
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); seen.Clear(); useless = false;
            foreach (string n in cards) { Type t = Rig.FindType(n); if (t != null && UnityEngine.Object.FindObjectsOfType(t).Length > 0) useless = true; }   // things drawn by the graphics card alone: nobody can say here what is to be seen
            if (!useless) foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || !r.enabled) continue; string k = Ty.Of(r).Name; if (k != "MeshRenderer" && k != "SkinnedMeshRenderer" && k != "SpriteRenderer" && k != "BillboardRenderer") continue;
                Bounds b = r.bounds; if ((b.max - b.min).magnitude > 400 * unit) { string s = r.name.ToLowerInvariant(); if (s.Contains("sky") || s.Contains("dome") || s.Contains("cloud") || s.Contains("star")) continue; } seen.Add(b);
            }
            float ms = (float)w.Elapsed.TotalMilliseconds; next = Time.unscaledTime + Mathf.Clamp(ms * 3, 5, 120); if (ms > 30) { useless = true; next = Time.unscaledTime + 600; Native.guvr_log("too much to be seen to look for it (" + ms.Txt("0") + " ms): the dot stays on the colliders"); }
        }
        public static void Forget() { own.Clear(); seen.Clear(); next = 0; told = false; }
    }
}
