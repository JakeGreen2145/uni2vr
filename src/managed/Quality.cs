// Picture quality a headset needs: the same shadows for both eyes, finer shadow edges, more detail in the distance. Built-in pipeline and URP, everything in memory only.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Quality
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static float lodOurs; static bool told; static float nextLights;
        static readonly Dictionary<string, object> before = new Dictionary<string, object>();   // the game's own values

        public static void Changed() { nextLights = 0; }
        // Unity picks coarse models and drops objects by their size in the picture. The eyes see a wider angle than the flat picture (more so with a long lens), everything is smaller there and would go too early.
        // Never below twice the game's own value; a short zoom of the game changes nothing, the eyes do not zoom either.
        static float lodGame, lodBy = 2, lodWant, lodSince;
        public static void See(float fov, float eye)
        {
            if (fov < 1 || fov > 170 || eye <= 0) return; float w = Mathf.Clamp(eye / Mathf.Tan(fov * .5f * Mathf.Deg2Rad), 2, 5), now = Time.unscaledTime; if (Mathf.Abs(w - lodBy) < lodBy * .1f) { lodWant = 0; return; }
            if (lodWant == 0 || Mathf.Abs(w - lodWant) > lodWant * .1f) { lodWant = w; lodSince = now; return; } if (now - lodSince < 5) return; lodBy = w; lodWant = 0; if (lodOurs != 0) { Bare.LodBias = lodGame * lodBy; lodOurs = Bare.LodBias; } Once("distant models: detail x" + lodBy.Txt("0.0") + " (field of view of the game " + fov.Txt("0") + ")");
        }
        public static void Lod()
        {
            float now = Bare.LodBias; if (now == lodOurs) return; lodGame = now; Bare.LodBias = now * lodBy; lodOurs = Bare.LodBias;
        }
        static int Level { get { return (int)Cfg.F("ShadowQuality", 1); } }   // 0 as in the game, 1 fine, 2 very fine

        public static void Scan()
        {
            try { Builtin(); } catch (Exception e) { Once("shadows: " + e.Message); }
            try { Pipeline(); } catch (Exception e) { Once("render pipeline: " + e.Message); }
            try { Shadows(); } catch (Exception e) { Once("fewer shadows: " + e.Message); }
            if (Bare.Aniso != 2) { Bare.Aniso = 2 /* AnisotropicFiltering.ForceEnable */; Once("textures at flat angles: sharp"); }
        }
        public static void ScanTrees() { try { if (Fixes.On(Fix.FullTrees)) Trees.Scan(); } catch (Exception) { } }   // games without terrain do not ship the class
        static readonly List<string> said = new List<string>(); static void Once(string s) { if (said.Contains(s)) return; said.Add(s); Native.guvr_log(s); }

        // "Shadows": reduced = half as far and one step coarser, off = none. Both eyes draw them anew, so they cost twice. What the game itself sets later on counts as its new value.
        // Unity's own drawing and the Universal pipeline; the HD pipeline keeps its settings elsewhere.
        class Held { public float game, ours; } static readonly Dictionary<string, Held> held = new Dictionary<string, Held>(); static bool cut;
        static bool Hold(string key, float now, float by, bool whole, out float want)
        {
            Held h; if (!held.TryGetValue(key, out h)) { held[key] = h = new Held(); h.game = now; } else if (Mathf.Abs(now - h.ours) > .001f) h.game = now; want = whole ? Mathf.Round(h.game * by) : h.game * by; h.ours = want; return Mathf.Abs(want - now) > .001f;
        }
        static void Shadows()
        {
            string s = Cfg.S("Shadows", "game"); float by = s == "less" ? .5f : s == "off" ? 0 : 1, want; if (by == 1 && !cut) return; if (!cut) held.Clear(); cut = by != 1; Once("shadows: " + s);
            float far = Bare.ShadowFar; if (far >= 0 && Hold("far", far, by, false, out want)) Bare.ShadowFar = want;
            if (res != null && res.CanWrite) { float now = Convert.ToInt32(res.GetValue(null, null)); Held h; if (!held.TryGetValue("fine", out h)) { held["fine"] = h = new Held(); h.game = now; } else if (now != h.ours) h.game = now; h.ours = by == .5f ? Mathf.Max(0, h.game - 1) : h.game; if (h.ours != now) res.SetValue(null, Ty.Enum(res.PropertyType, (int)h.ours), null); }
            object a = Asset(); if (a == null || Ty.Of(a).Name != "UniversalRenderPipelineAsset") return; foreach (string n in new[] { "m_ShadowDistance", "m_MainLightShadowmapResolution", "m_AdditionalLightsShadowmapResolution" })
            {
                FieldInfo f = Field(a, n); if (f == null) continue; bool map = n != "m_ShadowDistance"; if (Hold(Ty.Id(a) + n, Plain.Number(f.GetValue(a)), map && by == 0 ? 1 : by, map, out want)) f.SetValue(a, f.FieldType.IsEnum ? Ty.Enum(f.FieldType, (int)want) : Convert.ChangeType(want, f.FieldType));
            }
        }
        static readonly PropertyInfo res = typeof(QualitySettings).GetProperty("shadowResolution", BindingFlags.Static | BindingFlags.Public), custom = typeof(Light).GetProperty("shadowCustomResolution");
        static void Builtin()
        {
            // "close fit" squeezes the shadow map around the view of each eye: edges crawl, and differently left and right
            if (Bare.ShadowFit != 1) Bare.ShadowFit = 1;   // ShadowProjection.StableFit
            if (Level > 0 && res != null && res.CanWrite && Convert.ToInt32(res.GetValue(null, null)) < 3) { res.SetValue(null, Ty.Enum(res.PropertyType, 3), null); Once("shadow resolution: very high"); }
            if (Time.unscaledTime < nextLights) return; nextLights = Time.unscaledTime + 4;
            foreach (Light l in UnityEngine.Object.FindObjectsOfType<Light>())
            {
                if (l.shadows == LightShadows.None || Level == 0) continue; if (l.shadows == LightShadows.Hard) l.shadows = LightShadows.Soft;
                if (custom == null || !custom.CanWrite || l.type == LightType.Directional) continue; int want = l.type == LightType.Spot ? (Level > 1 ? 4096 : 2048) : Level > 1 ? 2048 : 1024; if ((int)custom.GetValue(l, null) < want) custom.SetValue(l, want, null);
            }
        }

        static bool searched; static PropertyInfo[] assetProps;
        static object Asset()
        {
            if (!searched) { searched = true; Type g = Rig.FindType("UnityEngine.Rendering.GraphicsSettings"); List<PropertyInfo> l = new List<PropertyInfo>(); if (g != null) foreach (string n in new[] { "currentRenderPipeline", "renderPipelineAsset" }) { PropertyInfo p = g.GetProperty(n, BindingFlags.Static | BindingFlags.Public); if (p != null) l.Add(p); } assetProps = l.ToArray(); }
            foreach (PropertyInfo p in assetProps) { object a = p.GetValue(null, null); if (a != null && !a.Equals(null)) return a; } return null;
        }
        // a pipeline the game's makers wrote themselves: it draws what they had in mind and nothing else, our camera for menus stays empty
        public static bool Hd { get { object a = Asset(); return a != null && Ty.Of(a).Name == "HDRenderPipelineAsset"; } }
        static int urp = -1; public static bool Urp { get { if (urp < 0) { object a = Asset(); urp = a != null && Ty.Of(a).Name == "UniversalRenderPipelineAsset" ? 1 : 0; } return urp == 1; } }
        public static bool Homemade { get { object a = Asset(); if (a == null) return false; string n = Ty.Of(a).Name; return !n.Contains("Universal") && !n.Contains("HDRender") && !n.Contains("HighDefinition") && !n.Contains("Lightweight") && !n.Contains("LWRP") && !n.Contains("URP") && !n.Contains("HDRP"); } }
        public static bool OwnPipeline { get { return Asset() != null; } }
        static void Pipeline()
        {
            object a = Asset(); if (a == null || Ty.Of(a).Name != "UniversalRenderPipelineAsset") return;
            if (!told) { told = true; Native.guvr_log("universal render pipeline: main shadows " + Get(a, "m_MainLightShadowmapResolution") + ", other shadows " + Get(a, "m_AdditionalLightsShadowmapResolution") + " (tiers " + Get(a, "m_AdditionalLightsShadowResolutionTierLow") + "/" + Get(a, "m_AdditionalLightsShadowResolutionTierMedium") + "/" + Get(a, "m_AdditionalLightsShadowResolutionTierHigh") + "), soft " + Get(a, "m_SoftShadowsSupported") + ", MSAA " + Get(a, "m_MSAA") + ", scale " + Get(a, "m_RenderScale")); }
            bool on = Level > 0; Put(a, "m_MainLightShadowmapResolution", on ? 4096 : 0, true); Put(a, "m_AdditionalLightsShadowmapResolution", on ? (Level > 1 ? 8192 : 4096) : 0, true); Put(a, "m_AdditionalLightsShadowResolutionTierLow", on ? 1024 : 0, true); Put(a, "m_AdditionalLightsShadowResolutionTierMedium", on ? 2048 : 0, true); Put(a, "m_AdditionalLightsShadowResolutionTierHigh", on ? 4096 : 0, true);
            Put(a, "m_SoftShadowsSupported", on ? 1 : 0, true); Put(a, "m_SoftShadowQuality", on ? 3 : 0, true);
            Put(a, "m_RenderScale", 1, true); if (Fixes.On(Fix.NoUpscaler)) Upscaler(a);
        }
        // FSR (3) and STP (4) work even at full scale and then size their picture by the window, not by the eye: the rest of the view is smeared. At full scale there is nothing to scale up.
        static void Upscaler(object a)
        {
            FieldInfo f = Field(a, "m_UpscalingFilter"); if (f == null || !f.FieldType.IsEnum || (int)Plain.Number(f.GetValue(a)) < 3) return; f.SetValue(a, Ty.Enum(f.FieldType, 0)); Once("render pipeline: the game's upscaler is off, the eyes are drawn at full size");
        }
        // Fog, outlines and other extras of the Universal Render Pipeline sit in its renderers and work on every camera, the one for the panel too
        public static void Features(List<object> to)
        {
            to.Clear(); object a = Asset(); if (a == null || Ty.Of(a).Name != "UniversalRenderPipelineAsset") return; System.Collections.IEnumerable all = Get(a, "m_RendererDataList") as System.Collections.IEnumerable; if (all == null || all is string) return;
            foreach (object d in all) { if (d == null || d.Equals(null)) continue; System.Collections.IEnumerable fs = Get(d, "m_RendererFeatures") as System.Collections.IEnumerable; if (fs == null || fs is string) continue; foreach (object f in fs) if (f != null && !f.Equals(null) && !to.Contains(f)) to.Add(f); }
        }
        public static bool Active(object feature) { object v = Get(feature, "m_Active"); return v is bool && (bool)v; }
        public static void Active(object feature, bool on) { FieldInfo f = Field(feature, "m_Active"); if (f != null) f.SetValue(feature, on); }
        // edge smoothing in hardware the game has chosen, and can use: 1 = none
        public static int Samples(Camera c)
        {
            try { object a = Asset(); if (a != null) { if (Ty.Of(a).Name != "UniversalRenderPipelineAsset") return 1; object v = Get(a, "m_MSAA"); return v is string ? 1 : Convert.ToInt32(v); } } catch (Exception) { return 1; }
            return Bare.ActualPath(c) == RenderingPath.Forward || Bare.ActualPath(c) == RenderingPath.VertexLit ? Mathf.Max(1, QualitySettings.antiAliasing) : 1;
        }
        static object Get(object o, string n) { FieldInfo f = Field(o, n); return f == null ? "-" : f.GetValue(o); }
        static FieldInfo Field(object o, string n) { for (Type t = Ty.Of(o); t != null; t = t.BaseType) { FieldInfo f = t.GetField(n, All | BindingFlags.DeclaredOnly); if (f != null) return f; } return null; }
        // v = 0: what the game had; raise: never below that
        static void Put(object o, string n, int v, bool raise)
        {
            FieldInfo f = Field(o, n); if (f == null) return; object now = f.GetValue(o), old; string k = Ty.Id(o) + n; if (!before.TryGetValue(k, out old)) before[k] = old = now;
            object want = old; if (v != 0) { float a = Plain.Number(old); if (!raise || a < v) want = f.FieldType.IsEnum ? Ty.Enum(f.FieldType, v) : Convert.ChangeType(v, f.FieldType); } if (!want.Equals(now)) f.SetValue(o, want);
        }
    }

    // Unity lights each object with only a few lights at full quality, and many games switch lights off by distance with a script. In VR both show as lights that pop in.
    // Distant terrain trees are flat pictures that turn with the camera: in VR they lean over when the head nods. Real models do not.
    static class Trees
    {
        static readonly List<Terrain> grass = new List<Terrain>(); static readonly List<TerrainData> stood = new List<TerrainData>(); static bool told, looked, toldAfs; static Type afs; static FieldInfo afsTilt;
        // Debug: what kind of trees does the scene have?
        public static void Tell() { foreach (Terrain t in UnityEngine.Object.FindObjectsOfType<Terrain>()) { string s = ""; foreach (TreePrototype p in t.terrainData.treePrototypes) if (p.prefab != null) { s += " [" + p.prefab.name; foreach (Renderer r in p.prefab.GetComponentsInChildren<Renderer>(true)) s += " " + Ty.Of(r).Name + (r.sharedMaterial != null && r.sharedMaterial.shader != null ? ":" + r.sharedMaterial.shader.name : ""); s += "]"; } Native.guvr_log("  terrain " + t.name + " at " + t.transform.position + " trees " + t.terrainData.treeInstances.Length + " to " + t.treeDistance + ", pictures from " + t.treeBillboardDistance + ", models " + t.treeMaximumFullLODCount + ", grass to " + t.detailObjectDistance + s); } }
#if !IL2CPP
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void StillGrass(Terrain t) { stood.Add(t.terrainData); DetailPrototype[] ps = t.terrainData.detailPrototypes; int n = 0; foreach (DetailPrototype p in ps) if (p.renderMode == DetailRenderMode.GrassBillboard) { p.renderMode = DetailRenderMode.Grass; n++; } if (n > 0) { t.terrainData.detailPrototypes = ps; Native.guvr_log("grass no longer turns with the head (" + n + " kinds)"); } }
#endif
        public static void Scan()
        {
            // Advanced Foliage Shader, a common add-on, leans its tree pictures towards the camera on purpose
            if (!looked) { looked = true; afs = Rig.FindType("SetupAfs"); if (afs == null) afs = Rig.FindType("SetupAdvancedFoliageShader"); if (afs != null) afsTilt = afs.GetField("BillboardAdjustToCamera", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); }
            if (afsTilt != null && afsTilt.FieldType == typeof(bool)) foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(afs)) if ((bool)afsTilt.GetValue(o)) { afsTilt.SetValue(o, false); if (!toldAfs) { toldAfs = true; Native.guvr_log("tree pictures no longer lean towards the camera"); } }
            foreach (Terrain t in UnityEngine.Object.FindObjectsOfType<Terrain>())
            {
                float g = t.detailObjectDistance; if (g > 1 && g < 100 && !grass.Contains(t)) { grass.Add(t); t.detailObjectDistance = Mathf.Min(g * 2, 100); Native.guvr_log("grass appears at " + (int)t.detailObjectDistance + " instead of " + (int)g); }
#if !IL2CPP
                // Billboard grass turns to face the camera: in VR every blade swings round with the head. Standing grass keeps its place.
                if (Fixes.On(Fix.StillGrass) && t.terrainData != null && !stood.Contains(t.terrainData)) try { StillGrass(t); } catch (Exception) { stood.Add(t.terrainData); }   /* a game without terrain grass in its C# */
#endif
                float want = Mathf.Min(t.treeDistance, Cfg.F("TreeDistance", 2000)); if (t.treeBillboardDistance >= want - .5f && t.treeMaximumFullLODCount >= 5000) continue;
                if (!told) { told = true; Native.guvr_log("terrain trees: real models up to " + (int)want + " instead of " + (int)t.treeBillboardDistance + " (max " + t.treeMaximumFullLODCount + ")"); } t.treeBillboardDistance = want; t.treeMaximumFullLODCount = 5000;
            }
        }
    }
}
