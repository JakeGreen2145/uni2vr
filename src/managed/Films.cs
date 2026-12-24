// Films that Unity lays right onto a camera (VideoPlayer, near or far plane): drawn for each eye they fill the whole view and hang on the head.
// They go to the panel instead, as large as the game's interface, and around it is black like around a monitor.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Films
    {
        static bool searched, said, saidKind; static Type type; static PropertyInfo mode, cam, alpha, tex, playing, loops; static readonly List<Behaviour> all = new List<Behaviour>(); static float next, look; static Behaviour last; static bool free;
        static object Get(PropertyInfo p, object o) { return p == null ? null : p.GetValue(o, null); }
        // the picture to show now, or null
        public static Texture Now(List<Camera> flat, List<Camera> scene)
        {
            float now = Time.realtimeSinceStartup;
            if (!searched) { searched = true; type = Rig.FindType("UnityEngine.Video.VideoPlayer"); if (type != null) { mode = type.GetProperty("renderMode"); cam = type.GetProperty("targetCamera"); alpha = type.GetProperty("targetCameraAlpha"); tex = type.GetProperty("texture"); playing = type.GetProperty("isPlaying"); loops = type.GetProperty("isLooping"); if (mode == null || cam == null || tex == null || playing == null) { Native.guvr_log("films: this game does not let anyone ask its video player"); type = null; } } }
            if (type == null || !Fixes.On(Fix.FilmsOnPanel)) return null;
            if (now > next) { next = now + .5f; all.Clear(); foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type)) { Behaviour b = o as Behaviour; if (b != null) all.Add(b); } }
            foreach (Behaviour b in all)
            {
                if (b == null || !Live.Is(b) || !(bool)Get(playing, b)) continue; int m = Convert.ToInt32(Get(mode, b)); if (!saidKind) { saidKind = true; Native.guvr_log("a film is playing: " + b.name + ", " + (m == 0 ? "behind the scene of a camera" : m == 1 ? "in front of a camera" : m == 2 ? "into a texture" : m == 3 ? "on an object" : "for the game's own use")); }
                if (m > 1) continue; Camera c = Get(cam, b) as Camera; Texture t = Get(tex, b) as Texture; if (c == null || t == null || !c.enabled || !c.gameObject.activeInHierarchy || flat.Contains(c)) continue; object a = Get(alpha, b); if (a != null && Convert.ToSingle(a) < .5f) continue;
                if (b != last || now > look)   // is there a scene to see as well? Then the film is only a part of it and stays where it is
                {
                    look = now + 1; last = b; bool loop = loops != null && (bool)Get(loops, b); free = m == 1 && !loop || !Sees(c); foreach (Camera q in scene) if (q != null && q != c && q.depth > c.depth && Sees(q)) free = false;
                }
                if (!free) continue; if (!said) { said = true; Native.guvr_log("the film " + b.name + " covers the whole view, shown on the panel instead (" + t.width + "x" + t.height + ")"); } return t;
            }
            return null;
        }
        // more than a few single things in the picture of this camera?
        static bool Sees(Camera c)
        {
            int n = 0; Transform t = c.transform; float h = c.orthographic ? 0 : Mathf.Tan(c.fieldOfView * Mathf.Deg2Rad / 2), w = h * c.aspect;
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (!r.enabled || (c.cullingMask & 1 << r.gameObject.layer) == 0) continue; Bounds b = r.bounds; float e = b.extents.magnitude; Vector3 p = Quaternion.Inverse(t.rotation) * (b.center - t.position); if (e < .001f || p.z + e < c.nearClipPlane || p.z - e > c.farClipPlane) continue;
                float x = c.orthographic ? c.orthographicSize * c.aspect : p.z * w, y = c.orthographic ? c.orthographicSize : p.z * h; if (Mathf.Abs(p.x) - e < x && Mathf.Abs(p.y) - e < y && ++n > 3) return true;
            }
            return false;
        }
    }
}
