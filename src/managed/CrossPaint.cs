// The game's flat crosshair, drawn straight into the picture by a script of the game (OnPostRender, OnGUI, OnRenderImage): there is no object to hide. The picture it draws has a crosshair's name.
// While the crosshair is off, the script holds an empty picture in its place. Every field has an empty picture of its own: such scripts hand a picture on to their material only when it differs from the last one.
// With one and the same everywhere the material would keep the crosshair it got before (Valley, after a menu).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class CrossPaint
    {
#if IL2CPP
        public static IEnumerator Scan() { yield break; }
        public static void Apply(bool off) { }
#else
        class Place { public MonoBehaviour b; public FieldInfo f; public int at = -1; public Texture was; public Texture2D none; }
        static readonly Dictionary<Type, FieldInfo[]> types = new Dictionary<Type, FieldInfo[]>(); static readonly List<Place> all = new List<Place>(); static readonly HashSet<string> told = new HashSet<string>(); const string Empty = "Uni2VR empty"; static bool Mine(Texture t) { return t != null && t.name == Empty; }
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // pictures in the fields of a script that draws by itself
        static FieldInfo[] Fields(Type t)
        {
            FieldInfo[] r; if (types.TryGetValue(t, out r)) return r; r = new FieldInfo[0];
            try
            {
                bool draws = false; foreach (string m in new[] { "OnGUI", "OnPostRender", "OnRenderImage", "OnRenderObject", "OnPreRender" }) for (Type u = t; u != null && u != typeof(MonoBehaviour) && !draws; u = u.BaseType) draws = u.GetMethod(m, All | BindingFlags.DeclaredOnly) != null;
                if (draws) { List<FieldInfo> l = new List<FieldInfo>(); for (Type u = t; u != null && u != typeof(MonoBehaviour); u = u.BaseType) foreach (FieldInfo f in u.GetFields(All | BindingFlags.Static | BindingFlags.DeclaredOnly)) { Type k = f.FieldType; if (!f.IsInitOnly && (k == typeof(Texture2D) || k == typeof(Texture)) || k == typeof(Texture2D[]) || k == typeof(Texture[])) l.Add(f); } r = l.ToArray(); }
            }
            catch (Exception) { }
            types[t] = r; return r;
        }
#if DEV
        // developer build, Inspect=cross: who holds a picture with a crosshair's name?
        public static void Tell()
        {
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Texture))) if (Cross(o as Texture)) Native.guvr_log("  cross texture " + o.name + " " + Ty.Of(o).Name);
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Material))) { Material m = o as Material; try { if (m != null && m.HasProperty("_MainTex") && Cross(m.mainTexture)) Native.guvr_log("  cross material " + m.name + " | " + m.shader.name); } catch (Exception) { } }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Renderer))) { Renderer r = o as Renderer; if (r == null) continue; foreach (Material m in Bare.Shared(r)) if (m != null && m.HasProperty("_MainTex") && Cross(m.mainTexture)) Native.guvr_log("  cross renderer " + r.name + " " + r.enabled); }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(MonoBehaviour)))
            {
                MonoBehaviour b = o as MonoBehaviour; if (b == null) continue; for (Type u = Ty.Of(b); u != null && u != typeof(MonoBehaviour); u = u.BaseType) foreach (FieldInfo f in u.GetFields(All | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    object v; try { v = f.IsLiteral ? null : f.GetValue(b); } catch (Exception) { continue; } if (v == null) continue; string hit = null; UnityEngine.Object x = v as UnityEngine.Object; try { if (x != null && Rig.Crossish(x.name)) hit = x.name; } catch (Exception) { } Material m = v as Material; if (hit == null && m != null && m.HasProperty("_MainTex") && Cross(m.mainTexture)) hit = "material " + m.name;
                    IEnumerable l = v as IEnumerable; if (hit == null && l != null && !(v is string)) { int n = 0; foreach (object e in l) { if (++n > 40) break; UnityEngine.Object y = e as UnityEngine.Object; if (y != null && Rig.Crossish(y.name)) { hit = "list with " + y.name; break; } } }
                    if (hit == null && Rig.Crossish(f.Name)) hit = "field name, " + f.FieldType.Name + " = " + v; if (hit == null) continue; string ms = ""; foreach (string q in new[] { "OnGUI", "OnPostRender", "OnRenderImage", "OnRenderObject", "OnPreRender", "Update", "LateUpdate" }) if (Ty.Of(b).GetMethod(q, All) != null) ms += " " + q; Native.guvr_log("  cross field " + Ty.Of(b).Name + "." + f.Name + (f.IsStatic ? " static" : "") + " on " + b.name + (b.enabled && b.gameObject.activeInHierarchy ? "" : " (off)") + ": " + hit + " |" + ms);
                }
            }
        }
#endif
        static bool Cross(Texture t) { return t != null && Rig.Crossish(t.name); }
        public static IEnumerator Scan()
        {
            if (!Fixes.On(Fix.DrawnCross)) yield break; 
            foreach (UnityEngine.Object o in Slow.Find(typeof(MonoBehaviour), false, 1))
            {
                yield return null; MonoBehaviour b = o as MonoBehaviour; if (b == null) continue; FieldInfo[] fs = Fields(Ty.Of(b)); if (fs.Length == 0) continue;
                foreach (FieldInfo f in fs)
                {
                    object v = f.GetValue(b); Texture[] many = v as Texture[]; if (many == null) { if (Cross(v as Texture)) Add(b, f, -1, v as Texture); }
                    else for (int i = 0; i < many.Length; i++) if (Cross(many[i])) Add(b, f, i, many[i]);
                }
            }
        }
        static void Add(MonoBehaviour b, FieldInfo f, int at, Texture t)
        {
            foreach (Place p in all) if ((p.b == b || f.IsStatic) && p.f == f && p.at == at) return; string s = Ty.Of(b).Name + "." + f.Name; if (!Fixes.May(Fix.DrawnCross, s)) return;
            if (told.Add(s)) Native.guvr_log("flat crosshair of the game, drawn by a script: " + s + " (" + t.name + ")"); Place n = new Place(); n.b = b; n.f = f; n.at = at; all.Add(n);
        }
        // every frame: games change the picture with the thing the player looks at
        public static void Apply(bool off)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Place p = all[i]; if (p.b == null && !p.f.IsStatic) { if (p.none != null) UnityEngine.Object.Destroy(p.none); all.RemoveAt(i); continue; } object v = p.f.GetValue(p.b); Texture[] many = v as Texture[]; if (p.at >= 0 && (many == null || p.at >= many.Length)) continue; Texture now = p.at < 0 ? v as Texture : many[p.at], to;
                if (off) { if (!Cross(now)) continue; p.was = now; if (p.none == null) { Texture2D n = p.none = new Texture2D(1, 1, TextureFormat.ARGB32, false); n.name = Empty; n.hideFlags = HideFlags.HideAndDontSave; n.SetPixel(0, 0, Color.clear); n.Apply(); } to = p.none; }
                else { if (!Mine(now) || p.was == null) continue; to = p.was; }
                if (p.at < 0) p.f.SetValue(p.b, to); else many[p.at] = to;
            }
        }
#endif
    }
}
