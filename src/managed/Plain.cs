// Small helpers a stripped game may lack in its own C#, written without the missing pieces (Golden Light has no Vector3.ToString(format), no Bounds.Contains, no GetComponentInParent(Type)).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace GUVR
{
    static class Plain
    {
        public static string Txt(this float v, string f) { return v.ToString(f); }
        public static string Txt(this Vector2 v, string f) { return "(" + v.x.ToString(f) + ", " + v.y.ToString(f) + ")"; }
        public static string Txt(this Vector3 v, string f) { return "(" + v.x.ToString(f) + ", " + v.y.ToString(f) + ", " + v.z.ToString(f) + ")"; }
        public static string Txt(this Rect r, string f) { return "(x:" + r.x.ToString(f) + ", y:" + r.y.ToString(f) + ", width:" + r.width.ToString(f) + ", height:" + r.height.ToString(f) + ")"; }
        public static string Txt(this Matrix4x4 m, string f) { string s = ""; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) s += m[r, c].ToString(f) + (c < 3 ? " " : "\n"); return s; }

        public static bool Holds(Bounds b, Vector3 p) { Vector3 d = p - b.center, e = b.extents; return Mathf.Abs(d.x) <= e.x && Mathf.Abs(d.y) <= e.y && Mathf.Abs(d.z) <= e.z; }

        // like Unity's own, but for the living ones only
        public static Component Above(Component c, Type k) { for (Transform t = c.transform; t != null; t = t.parent) { Component f = t.GetComponent(k); if (f != null && t.gameObject.activeInHierarchy) return f; } return null; }
        public static List<Component> Below(Component c, Type k) { List<Component> l = new List<Component>(); Add(c.transform, k, l); return l; }
        static void Add(Transform t, Type k, List<Component> l) { if (!t.gameObject.activeInHierarchy) return; Component f = t.GetComponent(k); if (f != null) l.Add(f); for (int i = 0; i < t.childCount; i++) Add(t.GetChild(i), k, l); }

        public static float Number(object o) { return o is float ? (float)o : o is int ? (int)o : o is bool ? (bool)o ? 1 : 0 : (float)Convert.ToDouble(o); }

        // a game that never sets its own picture size may have dropped the function
        static bool noSize;
        public static void Size(int w, int h) { if (!noSize) try { Size0(w, h); } catch (MissingMethodException) { noSize = true; Native.guvr_log("the game has no Screen.SetResolution in its C#, its picture size stays"); } }
        [MethodImpl(MethodImplOptions.NoInlining)] static void Size0(int w, int h) { Screen.SetResolution(w, h, false); }
    }
}
