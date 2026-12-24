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
        // A fog that fills the whole picture knows no transparency: on the panel it leaves a board in the colour of the sky where the HUD should float (Schedule I). Is the panel painted shut for a second, it is drawn
        // without the fog; only when that opens it, it stays that way. A loading picture or a film fills it as well: then nothing changes, and it is tried again later.
        static readonly List<object> extras = new List<object>(), off = new List<object>(); static int shut; static float shutFor, notBefore;
        public static void Watch(float dt)
        {
            if (shut == 2 || broken || !Quality.Urp || Time.unscaledTime < notBefore || !Fixes.On(Fix.PanelFeatures)) return; if (shut == 0 && Cfg.B("HudNoFog", false) && Extras()) { shut = 2; return; } /* known from an earlier session */
            int full = Native.guvr_panel_full(); if (full < 0) { if (shut == 0) shutFor = 0; return; } shutFor += dt;
            if (shut == 0) { if (full == 0) shutFor = 0; if (shutFor < 1) return; shutFor = 0; if (Extras()) shut = 1; else notBefore = Time.unscaledTime + 3; return; }
            if (shutFor < .7f) return; if (full == 0) { shut = 2; Cfg.Save("HudNoFog", "1"); string s = ""; foreach (object f in extras) s += " " + Ty.Of(f).Name; Fixes.May(Fix.PanelFeatures, "the panel was painted shut, it is drawn without" + s); return; }
            if (shutFor > 1.5f) { shut = 0; shutFor = 0; notBefore = Time.unscaledTime + 3; }
        }
        // the fog of the pipeline, or all its extras when none is called that; true: one of them works right now
        static bool Extras()
        {
            Quality.Features(extras); List<object> fog = new List<object>(); foreach (object f in extras) { string n = Ty.Of(f).Name.ToLower(); if (n.Contains("fog") || n.Contains("haze") || n.Contains("mist")) fog.Add(f); }
            if (fog.Count > 0) { extras.Clear(); extras.AddRange(fog); } foreach (object f in extras) if (Quality.Active(f)) return true; return false;
        }
        public static void ExtrasOff() { off.Clear(); if (shut == 0) return; try { foreach (object f in extras) if (Quality.Active(f)) { Quality.Active(f, false); off.Add(f); } } catch (Exception) { broken = true; ExtrasOn(); shut = 0; } }
        public static void ExtrasOn() { foreach (object f in off) try { Quality.Active(f, true); } catch (Exception) { } off.Clear(); }
        static int Kind(Camera c) { Component d = Data(c, false); return d == null ? 0 : Convert.ToInt32(kind.GetValue(d, none)); }
        public static void Off()
        {
            for (int i = old.Count - 1; i >= 0; i--) { Old o = old[i]; if (o.c == null) continue; try { if (i > 0 && list != null) List("Remove", o.c); if (Convert.ToInt32(kind.GetValue(o.d, none)) != o.kind) kind.SetValue(o.d, Ty.Enum(kind.PropertyType, o.kind), none); } catch (Exception) { broken = true; } if (o.c.enabled != o.on) o.c.enabled = o.on; }
            old.Clear(); list = null;
        }
    }
}
