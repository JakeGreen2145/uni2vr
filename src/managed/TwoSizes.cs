// An image effect of the game keeps a texture of the size of its picture and makes a new one when the size changes. The same camera draws the eyes and the game's flat picture, so it throws the texture away
// and makes it again two times in every frame; each time the game waits for its render thread, and sooner or later both wait for each other for ever (ReCore, atmospheric scattering).
// Such an effect keeps one texture for the eyes and one for the flat picture. Only effects that were seen doing it in twenty frames in a row are touched.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class TwoSizes
    {
#if IL2CPP
        public static void Before(List<Camera> cams) { }
        public static void After() { }
#else
        class Held
        {
            public MonoBehaviour b; public FieldInfo f; public FieldInfo[] nums; public object[] flat, eyes; public bool[] differ; public RenderTexture was; public int w, h, seen, bad; public bool on; public object other;   // other: the texture that is not in use now
        }
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static readonly List<Held> all = new List<Held>(); static readonly HashSet<string> not = new HashSet<string>(); static readonly HashSet<int> known = new HashSet<int>(); static float next; static bool open;

        static void Look(List<Camera> cams)
        {
            foreach (Camera c in cams) if (c != null) foreach (MonoBehaviour b in c.GetComponents<MonoBehaviour>())
            {
                if (b == null || !known.Add(b.GetInstanceID())) continue; Type t = Ty.Of(b); if (t.GetMethod("OnRenderImage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) == null) continue; List<FieldInfo> pics = new List<FieldInfo>(), nums = new List<FieldInfo>();
                for (Type u = t; u != null && u != typeof(MonoBehaviour); u = u.BaseType) foreach (FieldInfo f in u.GetFields(All)) { if (f.IsInitOnly) continue; if (f.FieldType == typeof(RenderTexture)) pics.Add(f); else if (f.FieldType == typeof(int) || f.FieldType == typeof(float) || f.FieldType == typeof(Vector2)) nums.Add(f); }
                foreach (FieldInfo f in pics) { if (not.Contains(t.Name + "." + f.Name)) continue; Held h = new Held(); h.b = b; h.f = f; h.nums = nums.ToArray(); all.Add(h); }
            }
        }
        static object[] Read(Held h) { object[] r = new object[h.nums.Length]; for (int i = 0; i < r.Length; i++) r[i] = h.nums[i].GetValue(h.b); return r; }
        static void Write(Held h, object[] v) { for (int i = 0; i < v.Length; i++) if (h.differ[i]) h.nums[i].SetValue(h.b, v[i]); }
        static bool Gone(object o) { UnityEngine.Object u = o as UnityEngine.Object; return u == null && !ReferenceEquals(o, null); }

        // right before the eyes are drawn
        public static void Before(List<Camera> cams)
        {
            if (!Fixes.On(Fix.TwoSizes)) return; if (Time.unscaledTime > next) { next = Time.unscaledTime + 2; Look(cams); } open = true;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Held h = all[i]; if (h.b == null) { UnityEngine.Object o = h.other as UnityEngine.Object; if (o != null) UnityEngine.Object.Destroy(o); all.RemoveAt(i); continue; }
                if (h.on) { object now = h.f.GetValue(h.b); object[] n = Read(h); h.f.SetValue(h.b, Gone(h.other) ? null : h.other); h.other = now; Write(h, h.eyes); h.flat = n; }
                h.was = h.f.GetValue(h.b) as RenderTexture; if (h.was != null) { h.w = h.was.width; h.h = h.was.height; } if (!h.on) { object[] n = Read(h); if (h.seen == 0) { h.flat = n; h.differ = null; } else for (int k = 0; k < n.Length; k++) if (!Equals(n[k], h.flat[k])) h.differ[k] = false; }
            }
        }
        // and right after them, before the game draws its flat picture
        public static void After()
        {
            if (!open) return; open = false;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Held h = all[i]; if (h.b == null) continue; RenderTexture now = h.f.GetValue(h.b) as RenderTexture; bool made = Gone(h.was) && now != null && (now.width != h.w || now.height != h.h);
                if (h.on)
                {
                    h.bad = made ? h.bad + 1 : 0; object[] n = Read(h); if (h.bad > 20) { Native.guvr_log("the texture of " + Name(h) + " is made anew all the same, left alone"); not.Add(Name(h)); UnityEngine.Object o = h.other as UnityEngine.Object; if (o != null) UnityEngine.Object.Destroy(o); all.RemoveAt(i); continue; }
                    h.eyes = n; h.f.SetValue(h.b, Gone(h.other) ? null : h.other); h.other = now; Write(h, h.flat); continue;
                }
                if (!made) { h.seen = 0; continue; } object[] e = Read(h); if (h.seen == 0) { h.eyes = e; h.differ = new bool[e.Length]; for (int k = 0; k < e.Length; k++) h.differ[k] = !Equals(e[k], h.flat[k]); } else for (int k = 0; k < e.Length; k++) if (!Equals(e[k], h.eyes[k])) h.differ[k] = false;
                if (++h.seen < 20) continue; if (!Fixes.May(Fix.TwoSizes, Name(h) + " was made anew for every picture (" + h.w + "x" + h.h + " and " + now.width + "x" + now.height + "), one for each size now")) { not.Add(Name(h)); all.RemoveAt(i); continue; }
                h.on = true; h.eyes = e; h.other = now; h.f.SetValue(h.b, null); Write(h, h.flat);
            }
        }
        static string Name(Held h) { return Ty.Of(h.b).Name + "." + h.f.Name; }
#endif
    }
}
