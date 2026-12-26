// Unity functions a game may have stripped from its C# (code stripping). Each one first goes through Unity's C# as usual; is that missing in this game,
// it goes straight to Unity's native function (GUVR.Rescue.dll) from then on. Unity's call sits in a method of its own: a missing piece only fails when
// that method is compiled, and the caller catches it.
#if !UNITY4 && !IL2CPP
extern alias rescue;
using R = rescue::UnityEngine;
#endif
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace GUVR
{
    static class Bare
    {
        const MethodImplOptions Apart = MethodImplOptions.NoInlining;
        static readonly System.Collections.Generic.List<string> told = new System.Collections.Generic.List<string>();
        // true: this piece is missing in the game's C#
        static bool Gone(string what) { Need(); if (!told.Contains(what)) { told.Add(what); Native.guvr_log("the game has no " + what + " in its C#, GUVR calls Unity directly"); } return true; }

#if UNITY4 || IL2CPP
        static void Need() { }
        public static void Render(Camera c) { c.Render(); }
        public static Camera[] AllCameras { get { return Camera.allCameras; } }
        public static void ResetAspect(Camera c) { c.ResetAspect(); }
        public static RenderingPath ActualPath(Camera c) { return c.actualRenderingPath; }
        public static bool Occlusion(Camera c) { return c.useOcclusionCulling; }
        public static void Occlusion(Camera c, bool on) { c.useOcclusionCulling = on; }
        public static void Blit(Texture s, RenderTexture d) { Graphics.Blit(s, d); }
        public static void Blit(Texture s, RenderTexture d, Material m) { Graphics.Blit(s, d, m); }
#if IL2CPP
        public static void Blit(Texture s, RenderTexture d, Vector2 scale, Vector2 offset) { Graphics.Blit(s, d, scale, offset); }
#else   // Unity 4 knows no scale here, and never needs it: its C# is complete
        public static void Blit(Texture s, RenderTexture d, Vector2 scale, Vector2 offset) { Graphics.Blit(s, d); }
#endif
#if IL2CPP   // not in Unity 4
        public static void PluginEvent(IntPtr f, int id) { GL.IssuePluginEvent(f, id); }
#endif
        public static void Vertex(Vector3 v) { GL.Vertex(v); }
        public static bool SrgbWrite { get { return GL.sRGBWrite; } set { GL.sRGBWrite = value; } }
#if !IL2CPP
        public static void GuiDepth(int d) { GUI.depth = d; }
#endif
        public static int VSync { get { return QualitySettings.vSyncCount; } set { QualitySettings.vSyncCount = value; } }
        public static float LodBias { get { return QualitySettings.lodBias; } set { QualitySettings.lodBias = value; } }
        public static int Aniso { get { return (int)QualitySettings.anisotropicFiltering; } set { QualitySettings.anisotropicFiltering = (AnisotropicFiltering)value; } }
        public static float ShadowFar { get { return QualitySettings.shadowDistance; } set { QualitySettings.shadowDistance = value; } }
#if IL2CPP
        public static bool CanMark { get { return true; } }
#else
        public static bool CanMark { get { return false; } }
#endif
        public static int ShadowFit { get { return (int)QualitySettings.shadowProjection; } set { QualitySettings.shadowProjection = (ShadowProjection)value; } }
        public static void Allow(Camera c, bool msaa, bool on) { }
        public static int FrameRate { get { return Application.targetFrameRate; } set { Application.targetFrameRate = value; } }
        static bool noOldKeys; /* games on Unity's new input system alone refuse the old question */ public static bool AnyKeyDown { get { if (noOldKeys) return false; try { return Input.anyKeyDown; } catch (InvalidOperationException) { noOldKeys = true; return false; } } }
        public static bool Visible(Renderer r) { return r.isVisible; }
        public static Material[] Shared(Renderer r) { return r.sharedMaterials; }
        public static string Tag(GameObject g) { return g.tag; }
#if !IL2CPP
        public static byte[] Png(Texture2D t) { return t.EncodeToPNG(); }
#endif
#if !IL2CPP
        public static Matrix4x4 World(Renderer r) { return r.localToWorldMatrix; }
#endif
        public static bool HasText(Component c) { return c.GetComponent<TextMesh>() != null; }
#else
        // The classes in GUVR.Rescue.dll carry Unity's own names. While it is loaded, a game that looks up its types by name can get ours instead of Unity's: PlayMaker did, "GameObject[] cannot be converted to
        // GameObject[]", the waking up scene of Soul Axiom broke off and the player stood still for good. So it is loaded only at the moment something is really missing.
        [System.Runtime.InteropServices.DllImport("guvr_loader", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)] static extern int guvr_rescue();
        public static bool Rescued; public static void Need() { if (Rescued) return; Rescued = true; Native.guvr_log("Unity's native functions loaded: " + guvr_rescue()); }
#if DEV
        public static void TestRescue() { Need(); try { Native.guvr_log("rescue test: frame rate " + Nat.Rate() + " = " + FrameRate + ", detail " + Nat.Lod().Txt("F2") + " = " + LodBias.Txt("F2") + ", cameras " + Nat.All().Length); } catch (Exception e) { Native.guvr_log("rescue test failed: " + e); } }
#endif
        static readonly bool before52 = Before52(); static bool Before52() { string[] v = Application.unityVersion.Split('.'); int a, b; return v.Length > 1 && int.TryParse(v[0], out a) && int.TryParse(v[1], out b) && (a < 5 || a == 5 && b < 2); }
        static bool noRender, noAll, noAspect, noPath, noOcc, noBlit, noBlitM, noEvent, noNative, noVertex, noSrgb, noDepth, noVSync, noLod, noAniso, noShadow, noRate, noKey, noVisible, noShared, noTag, noPng;

        public static void Render(Camera c) { if (!noRender) try { Render0(c); return; } catch (MissingMethodException) { noRender = Gone("Camera.Render"); } Nat.Render(c); }
        [MethodImpl(Apart)] static void Render0(Camera c) { c.Render(); }

        public static Camera[] AllCameras { get { if (!noAll) try { return All0(); } catch (MissingMethodException) { noAll = Gone("Camera.allCameras"); } return Nat.All(); } }
        [MethodImpl(Apart)] static Camera[] All0() { return Camera.allCameras; }

        public static void ResetAspect(Camera c) { if (!noAspect) try { Aspect0(c); return; } catch (MissingMethodException) { noAspect = Gone("Camera.ResetAspect"); } Nat.Aspect(c); }
        [MethodImpl(Apart)] static void Aspect0(Camera c) { c.ResetAspect(); }

        public static RenderingPath ActualPath(Camera c) { if (!noPath) try { return Path0(c); } catch (MissingMethodException) { noPath = Gone("Camera.actualRenderingPath"); } return (RenderingPath)Nat.Path(c); }
        [MethodImpl(Apart)] static RenderingPath Path0(Camera c) { return c.actualRenderingPath; }

        public static bool Occlusion(Camera c) { if (!noOcc) try { return Occ0(c); } catch (MissingMethodException) { noOcc = Gone("Camera.useOcclusionCulling"); } return Nat.Occ(c); }
        public static void Occlusion(Camera c, bool on) { if (!noOcc) try { Occ0(c, on); return; } catch (MissingMethodException) { noOcc = Gone("Camera.useOcclusionCulling"); } Nat.Occ(c, on); }
        [MethodImpl(Apart)] static bool Occ0(Camera c) { return c.useOcclusionCulling; }
        [MethodImpl(Apart)] static void Occ0(Camera c, bool on) { c.useOcclusionCulling = on; }

        public static void Blit(Texture s, RenderTexture d) { if (!noBlit) try { Blit0(s, d); return; } catch (MissingMethodException) { noBlit = Gone("Graphics.Blit"); } Nat.Blit(s, d); }
        [MethodImpl(Apart)] static void Blit0(Texture s, RenderTexture d) { Graphics.Blit(s, d); }
        public static void Blit(Texture s, RenderTexture d, Material m) { if (!noBlitM) try { Blit0(s, d, m); return; } catch (MissingMethodException) { noBlitM = Gone("Graphics.Blit with material"); } Nat.Blit(s, d, m); }
        [MethodImpl(Apart)] static void Blit0(Texture s, RenderTexture d, Material m) { Graphics.Blit(s, d, m); }
        // only for Unity 2019 and later, where Unity's C# has it as well
        public static void Blit(Texture s, RenderTexture d, Vector2 scale, Vector2 offset) 
        {
            if (!askedScale) { askedScale = true; try { blitScale = typeof(Graphics).GetMethod("Blit", new Type[] { typeof(Texture), typeof(RenderTexture), typeof(Vector2), typeof(Vector2) }); } catch (Exception) { } }
            if (blitScale != null) { blitScale.Invoke(null, new object[] { s, d, scale, offset }); return; } Need(); Nat.Blit(s, d, scale.x, scale.y, offset.x, offset.y);
        }
        static bool askedScale; static System.Reflection.MethodInfo blitScale;

        public static void PluginEvent(IntPtr f, int id) { if (!noEvent) try { Event0(f, id); return; } catch (MissingMethodException) { noEvent = true; if (before52) noNative = true; else Gone("GL.IssuePluginEvent"); } if (!noNative) try { Nat.Event(f, id); return; } catch (MissingMethodException) { noNative = true; Native.guvr_log("Unity before 5.2 has no such call at all: the picture goes out with the game's own"); } Native.guvr_queue_event(id); }
        // can the render thread be told something in the middle of a frame? Known once the first picture went out.
        public static bool CanMark { get { return !(noEvent && noNative); } }
        [MethodImpl(Apart)] static void Event0(IntPtr f, int id) { GL.IssuePluginEvent(f, id); }

        public static void Vertex(Vector3 v) { if (!noVertex) try { Vertex0(v); return; } catch (MissingMethodException) { noVertex = Gone("GL.Vertex"); } Nat.Vertex(v.x, v.y, v.z); }
        [MethodImpl(Apart)] static void Vertex0(Vector3 v) { GL.Vertex(v); }

        public static bool SrgbWrite
        {
            get { if (!noSrgb) try { return Srgb0(); } catch (MissingMethodException) { noSrgb = Gone("GL.sRGBWrite"); } return Nat.Srgb(); }
            set { if (!noSrgb) try { Srgb0(value); return; } catch (MissingMethodException) { noSrgb = Gone("GL.sRGBWrite"); } Nat.Srgb(value); }
        }
        [MethodImpl(Apart)] static bool Srgb0() { return GL.sRGBWrite; }
        [MethodImpl(Apart)] static void Srgb0(bool on) { GL.sRGBWrite = on; }

        public static void GuiDepth(int d) { if (!noDepth) try { Depth0(d); return; } catch (MissingMethodException) { noDepth = Gone("GUI.depth"); } Nat.Depth(d); }
        [MethodImpl(Apart)] static void Depth0(int d) { GUI.depth = d; }

        public static int VSync
        {
            get { if (!noVSync) try { return VSync0(); } catch (MissingMethodException) { noVSync = Gone("QualitySettings.vSyncCount"); } return Nat.VSync(); }
            set { if (!noVSync) try { VSync0(value); return; } catch (MissingMethodException) { noVSync = Gone("QualitySettings.vSyncCount"); } Nat.VSync(value); }
        }
        [MethodImpl(Apart)] static int VSync0() { return QualitySettings.vSyncCount; }
        [MethodImpl(Apart)] static void VSync0(int v) { QualitySettings.vSyncCount = v; }

        public static float LodBias
        {
            get { if (!noLod) try { return Lod0(); } catch (MissingMethodException) { noLod = Gone("QualitySettings.lodBias"); } return Nat.Lod(); }
            set { if (!noLod) try { Lod0(value); return; } catch (MissingMethodException) { noLod = Gone("QualitySettings.lodBias"); } Nat.Lod(value); }
        }
        [MethodImpl(Apart)] static float Lod0() { return QualitySettings.lodBias; }
        [MethodImpl(Apart)] static void Lod0(float v) { QualitySettings.lodBias = v; }

        // numbers instead of the enums: a game may lack even those types
        public static int Aniso
        {
            get { if (!noAniso) try { return Aniso0(); } catch (Exception) { noAniso = Gone("QualitySettings.anisotropicFiltering"); } return Nat.Aniso(); }
            set { if (!noAniso) try { Aniso0(value); return; } catch (Exception) { noAniso = Gone("QualitySettings.anisotropicFiltering"); } Nat.Aniso(value); }
        }
        [MethodImpl(Apart)] static int Aniso0() { return (int)QualitySettings.anisotropicFiltering; }
        [MethodImpl(Apart)] static void Aniso0(int v) { QualitySettings.anisotropicFiltering = (AnisotropicFiltering)v; }

        // a game that threw the property away keeps its shadows: -1
        public static float ShadowFar
        {
            get { if (!noFar) try { return Far0(); } catch (Exception) { noFar = true; } return -1; }
            set { if (!noFar) try { Far0(value); } catch (Exception) { noFar = true; } }
        }
        static bool noFar; [MethodImpl(Apart)] static float Far0() { return QualitySettings.shadowDistance; }
        [MethodImpl(Apart)] static void Far0(float v) { QualitySettings.shadowDistance = v; }

        public static int ShadowFit
        {
            get { if (!noShadow) try { return Shadow0(); } catch (Exception) { noShadow = Gone("QualitySettings.shadowProjection"); } return Nat.Shadow(); }
            set { if (!noShadow) try { Shadow0(value); return; } catch (Exception) { noShadow = Gone("QualitySettings.shadowProjection"); } Nat.Shadow(value); }
        }
        [MethodImpl(Apart)] static int Shadow0() { return (int)QualitySettings.shadowProjection; }
        [MethodImpl(Apart)] static void Shadow0(int v) { QualitySettings.shadowProjection = (ShadowProjection)v; }
        // Camera.allowHDR and allowMSAA where the game kept only the reading half: with HDR on, the menu picture has no transparency
        public static void Allow(Camera c, bool msaa, bool on) { try { Need(); if (msaa) Nat.Msaa(c, on); else Nat.Hdr(c, on); } catch (Exception) { Gone(msaa ? "Camera.allowMSAA" : "Camera.allowHDR"); } }

        public static int FrameRate
        {
            get { if (!noRate) try { return Rate0(); } catch (MissingMethodException) { noRate = Gone("Application.targetFrameRate"); } return Nat.Rate(); }
            set { if (!noRate) try { Rate0(value); return; } catch (MissingMethodException) { noRate = Gone("Application.targetFrameRate"); } Nat.Rate(value); }
        }
        [MethodImpl(Apart)] static int Rate0() { return Application.targetFrameRate; }
        [MethodImpl(Apart)] static void Rate0(int v) { Application.targetFrameRate = v; }

        public static bool AnyKeyDown { get { if (!noKey) try { return Key0(); } catch (MissingMethodException) { noKey = Gone("Input.anyKeyDown"); } catch (InvalidOperationException) { return false; } /* new input system alone */ return Nat.Key(); } }
        [MethodImpl(Apart)] static bool Key0() { return Input.anyKeyDown; }

        public static bool Visible(Renderer r) { if (!noVisible) try { return Visible0(r); } catch (MissingMethodException) { noVisible = Gone("Renderer.isVisible"); } return Nat.Visible(r); }
        [MethodImpl(Apart)] static bool Visible0(Renderer r) { return r.isVisible; }

        public static Material[] Shared(Renderer r) { if (!noShared) try { return Shared0(r); } catch (MissingMethodException) { noShared = Gone("Renderer.sharedMaterials"); } return Nat.Shared(r) as Material[] ?? new Material[0]; }
        [MethodImpl(Apart)] static Material[] Shared0(Renderer r) { return r.sharedMaterials; }

        public static string Tag(GameObject g) { if (!noTag) try { return Tag0(g); } catch (MissingMethodException) { noTag = Gone("GameObject.tag"); } return Nat.Tag(g); }
        [MethodImpl(Apart)] static string Tag0(GameObject g) { return g.tag; }

        public static byte[] Png(Texture2D t) { if (!noPng) try { return Png0(t); } catch (MissingMethodException) { noPng = Gone("Texture2D.EncodeToPNG"); } return Nat.Png(t); }
        [MethodImpl(Apart)] static byte[] Png0(Texture2D t) { return t.EncodeToPNG(); }

        // without a function of Unity's to fall back on: the transform's matrix is the same but for statically batched objects
        static bool noWorld, noText;
        public static Matrix4x4 World(Renderer r) { if (!noWorld) try { return World0(r); } catch (MissingMethodException) { noWorld = Gone("Renderer.localToWorldMatrix"); } return r.transform.localToWorldMatrix; }
        [MethodImpl(Apart)] static Matrix4x4 World0(Renderer r) { return r.localToWorldMatrix; }
        // a game that dropped TextMesh has none anywhere
        public static bool HasText(Component c) { if (!noText) try { return Text0(c); } catch (Exception) { noText = true; } return false; }
        [MethodImpl(Apart)] static bool Text0(Component c) { return c.GetComponent<TextMesh>() != null; }
        // Unity's native functions. Kept in a class of their own: it is compiled only when the game lacks something, so GUVR.Rescue.dll is needed only then.
        static class Nat
        {
            [MethodImpl(Apart)] public static void Render(Camera c) { R.Camera.Render(c); }
            [MethodImpl(Apart)] public static Camera[] All() { int n = R.Camera.GetAllCamerasCount(); Camera[] a = new Camera[n]; if (n > 0) R.Camera.GetAllCamerasImpl(a); return a; }
            [MethodImpl(Apart)] public static void Aspect(Camera c) { R.Camera.ResetAspect(c); }
            [MethodImpl(Apart)] public static int Path(Camera c) { return R.Camera.get_actualRenderingPath(c); }
            [MethodImpl(Apart)] public static bool Occ(Camera c) { return R.Camera.get_useOcclusionCulling(c); }
            [MethodImpl(Apart)] public static void Occ(Camera c, bool on) { R.Camera.set_useOcclusionCulling(c, on); }
            [MethodImpl(Apart)] public static void Blit(Texture s, RenderTexture d) { R.Graphics.Blit2(s, d); }
            [MethodImpl(Apart)] public static void Blit(Texture s, RenderTexture d, Material m) { R.Graphics.Internal_BlitMaterial5(s, d, m, -1, true); }
            [MethodImpl(Apart)] public static void Blit(Texture s, RenderTexture d, float sx, float sy, float ox, float oy) { R.Pair a = new R.Pair { x = sx, y = sy }, b = new R.Pair { x = ox, y = oy }; R.Graphics.Blit4_Injected(s, d, ref a, ref b); }
            [MethodImpl(Apart)] public static void Event(IntPtr f, int id) { R.GL.GLIssuePluginEvent(f, id); }
            [MethodImpl(Apart)] public static void Vertex(float x, float y, float z) { R.GL.Vertex3(x, y, z); }
            [MethodImpl(Apart)] public static bool Srgb() { return R.GL.get_sRGBWrite(); }
            [MethodImpl(Apart)] public static void Srgb(bool v) { R.GL.set_sRGBWrite(v); }
            [MethodImpl(Apart)] public static void Depth(int d) { R.GUI.set_depth(d); }
            [MethodImpl(Apart)] public static int VSync() { return R.QualitySettings.get_vSyncCount(); }
            [MethodImpl(Apart)] public static void VSync(int v) { R.QualitySettings.set_vSyncCount(v); }
            [MethodImpl(Apart)] public static float Lod() { return R.QualitySettings.get_lodBias(); }
            [MethodImpl(Apart)] public static void Lod(float v) { R.QualitySettings.set_lodBias(v); }
            [MethodImpl(Apart)] public static void Hdr(Camera c, bool on) { R.Camera.set_allowHDR(c, on); }
            [MethodImpl(Apart)] public static void Msaa(Camera c, bool on) { R.Camera.set_allowMSAA(c, on); }
            [MethodImpl(Apart)] public static int Aniso() { return R.QualitySettings.get_anisotropicFiltering(); }
            [MethodImpl(Apart)] public static void Aniso(int v) { R.QualitySettings.set_anisotropicFiltering(v); }
            [MethodImpl(Apart)] public static int Shadow() { return R.QualitySettings.get_shadowProjection(); }
            [MethodImpl(Apart)] public static void Shadow(int v) { R.QualitySettings.set_shadowProjection(v); }
            [MethodImpl(Apart)] public static int Rate() { return R.Application.get_targetFrameRate(); }
            [MethodImpl(Apart)] public static void Rate(int v) { R.Application.set_targetFrameRate(v); }
            [MethodImpl(Apart)] public static bool Key() { return R.Input.get_anyKeyDown(); }
            [MethodImpl(Apart)] public static bool Visible(Renderer r) { return R.Renderer.get_isVisible(r); }
            [MethodImpl(Apart)] public static object Shared(Renderer r) { return R.Renderer.GetSharedMaterialArray(r); }
            [MethodImpl(Apart)] public static string Tag(GameObject g) { return R.GameObject.get_tag(g); }
            [MethodImpl(Apart)] public static byte[] Png(Texture2D t) { return R.ImageConversion.EncodeToPNG(t); }
        }
#endif
    }
}
