// Universal Render Pipeline: a camera that is drawn onto a picture another camera has just painted wipes that picture away. Several menu cameras (the game's, one that shows an item in 3D,
// ours for the overlay canvases) therefore go into one stack while the panel is drawn: the first is the base, the others lie on top of it. Afterwards all is as it was.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Urp
    {
        static bool sought, broken, told; static Type data; static PropertyInfo kind, stack; struct Old { public Camera c; public Component d; public int kind; public bool on; }
        static readonly List<Old> old = new List<Old>(); static object list; static readonly object[] none = null;
        static bool Ready { get { if (!sought) { sought = true; if (Quality.Urp) { data = Rig.FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData"); if (data != null) { kind = data.GetProperty("renderType"); stack = data.GetProperty("cameraStack"); } } } return !broken && kind != null && stack != null; } }
        static Component Data(Camera c, bool add) { Component d = c.GetComponent(data); if (d == null && add) d = c.gameObject.AddComponent(data); return d; }
        static void Set(Camera c, int k, bool on) { Component d = Data(c, true); Old o; o.c = c; o.d = d; o.kind = Convert.ToInt32(kind.GetValue(d, none)); o.on = c.enabled; old.Add(o); if (o.kind != k) kind.SetValue(d, Ty.Enum(kind.PropertyType, k), none); if (on && !c.enabled) c.enabled = true; }
        static void List(string what, Camera c) { MethodInfo m = Ty.Of(list).GetMethod(what); m.Invoke(list, new object[] { c }); }
        // cams: from the back to the front. False: nothing was changed, draw them one after the other.
        public static bool On(List<Camera> cams)
        {
            if (cams.Count == 0 || !Ready) return false; if (cams.Count == 1 && Kind(cams[0]) != 1) return false;
            try
            {
                Set(cams[0], 0, false); if (cams.Count > 1) { list = stack.GetValue(old[0].d, none); if (list == null) { Off(); return false; } }
                for (int i = 1; i < cams.Count; i++) { Set(cams[i], 1, true); List("Add", cams[i]); }
                if (!told) { told = true; string s = ""; foreach (Camera c in cams) s += " " + c.name; Native.guvr_log("menu cameras in one stack:" + s); } return true;
            }
            catch (Exception e) { broken = true; Native.guvr_log("menu cameras cannot be stacked: " + (e.InnerException ?? e).Message); Off(); return false; }
        }
        static int Kind(Camera c) { Component d = Data(c, false); return d == null ? 0 : Convert.ToInt32(kind.GetValue(d, none)); }
        public static void Off()
        {
            for (int i = old.Count - 1; i >= 0; i--) { Old o = old[i]; if (o.c == null) continue; try { if (i > 0 && list != null) List("Remove", o.c); if (Convert.ToInt32(kind.GetValue(o.d, none)) != o.kind) kind.SetValue(o.d, Ty.Enum(kind.PropertyType, o.kind), none); } catch (Exception) { broken = true; } if (o.c.enabled != o.on) o.c.enabled = o.on; }
            old.Clear(); list = null;
        }
    }
}
