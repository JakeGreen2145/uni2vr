// Unity's High Definition Render Pipeline ignores what a camera itself says about its background. That stands in an extra component (HDAdditionalCameraData); a camera without one gets the whole sky,
// fog, exposure and film effects. The panel would be an opaque picture of the sky. So our UI camera gets that component: plain ground, no effects. Other games never come in here.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Hdrp
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; static bool asked; static Type data; static FieldInfo mode, back; static Camera dressed;
        static readonly string[] off = { "Postprocess", "CustomPostProcess", "AfterPostprocess", "ExposureControl", "Tonemapping", "ColorGrading", "Bloom", "FilmGrain", "Dithering", "Vignette", "AtmosphericScattering", "Volumetrics", "VolumetricClouds", "SkyReflection", "ReflectionProbe", "PlanarProbe", "ShadowMaps", "ContactShadows", "SSR", "SSAO", "SSGI", "Water", "Decals", "MotionVectors", "CustomPass", "Refraction", "Distortion", "RayTracing" };
        public static bool Used { get { if (!asked) { asked = true; data = Rig.FindType("UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData"); if (data != null) { mode = data.GetField("clearColorMode", All); back = data.GetField("backgroundColorHDR", All); if (mode == null || back == null) data = null; } } return data != null && Quality.Hd; } }
        static void Set(Component c, string f, object v) { FieldInfo i = data.GetField(f, All); if (i != null) i.SetValue(c, v); }
        // our own camera
        public static void Ground(Camera c, Color ground)
        {
            Component d = c.GetComponent(data); if (d == null) { d = c.gameObject.AddComponent(data); if (d == null) return; }
            if (dressed != c) { dressed = c; try { Plain(d); Rig.Log("HDRP: the UI is drawn without sky and effects"); } catch (Exception e) { Rig.Log("HDRP, effects of the UI camera: " + e); } }
            mode.SetValue(d, Ty.Enum(mode.FieldType, 1)); back.SetValue(d, ground);
        }
        static void Plain(Component d)
        {
            Set(d, "clearDepth", true); Set(d, "customRenderingSettings", true); FieldInfo set = data.GetField("m_RenderingPathCustomFrameSettings", All), over = data.GetField("renderingPathCustomFrameSettingsOverrideMask", All); Type field = Rig.FindType("UnityEngine.Rendering.HighDefinition.FrameSettingsField"); if (set == null || over == null || field == null) return;
            object s = set.GetValue(d), o = over.GetValue(d); foreach (string n in Enum.GetNames(field)) if (Array.IndexOf(off, n) >= 0) { int bit = Convert.ToInt32(Ty.Parse(field, n)); if (bit < 0 || bit > 127) continue; Bit(s, "bitDatas", bit, false); Bit(o, "mask", bit, true); }
            set.SetValue(d, s); over.SetValue(d, o);
        }
        static void Bit(object box, string name, int bit, bool on)
        {
            FieldInfo f = Ty.Of(box).GetField(name, All); object b = f.GetValue(box); FieldInfo h = Ty.Of(b).GetField(bit < 64 ? "data1" : "data2", All); ulong v = Convert.ToUInt64(h.GetValue(b)), m = 1ul << (bit & 63); h.SetValue(b, on ? v | m : v & ~m); f.SetValue(box, b);
        }
        // Some games write their film effect themselves and hand it over once per frame in Update: the first picture uses it up and the second eye stays without (In Sound Mind: the swirl over the drug puddles). So these scripts get their Update again before the second eye.
        // Only scripts that are an effect by name; whatever merely controls effects (fades, settings) would run twice as fast.
        class Fx { public MonoBehaviour b; public MethodInfo m; } static readonly List<Fx> fx = new List<Fx>(); static readonly List<string> told = new List<string>();
        public static void Scan()
        {
            fx.Clear(); if (!Quality.Hd || !Cfg.B("EffectsTwice", true)) return; foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
            {
                if (b == null) continue; Type t = Ty.Of(b); if (t == null) continue; string n = t.Name; if (!n.EndsWith("PostProcess") && !n.EndsWith("PostEffect") || (t.Namespace ?? "").StartsWith("Unity")) continue;
                MethodInfo m = t.GetMethod("Update", All, null, Type.EmptyTypes, null); if (m == null) continue; Fx f = new Fx(); f.b = b; f.m = m; fx.Add(f); if (!told.Contains(n)) { told.Add(n); Rig.Log("effect made by the game, handed over for each eye: " + n); }
            }
        }
        public static void Again()
        {
            for (int i = fx.Count - 1; i >= 0; i--) { Fx f = fx[i]; if (f.b == null) { fx.RemoveAt(i); continue; } if (!f.b.enabled || !f.b.gameObject.activeInHierarchy) continue; try { f.m.Invoke(f.b, null); } catch (Exception e) { Rig.Log("effect " + e.Message); fx.RemoveAt(i); } }
        }
        // a menu camera of the game: only while the panel is drawn
        public static object[] Clear(Camera c, Color ground) { Component d = c.GetComponent(data); if (d == null) return null; object[] was = { d, mode.GetValue(d), back.GetValue(d) }; mode.SetValue(d, Ty.Enum(mode.FieldType, 1)); back.SetValue(d, ground); return was; }
        public static void Back(object[] was) { if (was == null) return; mode.SetValue(was[0], was[1]); back.SetValue(was[0], was[2]); }
    }
}
