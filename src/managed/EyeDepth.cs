// Optional direct depth from the same Unity render pass as the submitted color.
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GUVR
{
    sealed class EyeDepth
    {
        public bool recentered;
#if UNITY4
        public static void Enable() { }
        public void Begin(int slot, bool reticle, bool laser) { }
        public void BeforeRender(Camera c) { }
        public void Render(Camera c, RenderTexture target, IntPtr color, int eye, float[] f, Matrix4x4 projection, float scale) { Bare.Render(c); }
#else
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct Id { public ulong generation, pair; }
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct Eye
        {
            public int size, version;
            public Id id;
            public int eye, width, height, reversed;
            public float nearZ, farZ, metresPerUnit, left, right, up, down;
            public IntPtr color, resource;
        }
        [DllImport("guvr_core", CallingConvention = CallingConvention.Cdecl)] static extern void guvr_depth_enable();
        [DllImport("guvr_core", CallingConvention = CallingConvention.Cdecl)] static extern int guvr_depth_ticket(int slot, out Id id, int recentered);
        [DllImport("guvr_core", CallingConvention = CallingConvention.Cdecl)] static extern void guvr_depth_eye(int slot, ref Eye e);

#if IL2CPP
        // Require actual managed methods. Missing metadata must not be treated as a false reversed-Z flag.
        static readonly Fn buffer = new Fn("RenderTexture", "GetNativeDepthBufferPtr", 0, "-"),
            reversed = new Fn("SystemInfo", "get_usesReversedZBuffer", 0, "-"),
            commands = new Fn("Camera", "get_commandBufferCount", 0, "-"),
            view = new Fn("Camera", "get_worldToCameraMatrix", 0, "-");
        static bool Available() { return buffer.Managed && reversed.Managed && commands.Managed && view.Managed; }
        static IntPtr Pointer(RenderTexture t) { return buffer.P(t); }
        static bool Reversed() { return reversed.B(); }
        static int Commands(Camera c) { return commands.I(c); }
        static Matrix4x4 View(Camera c) { return view.S<Matrix4x4>(c); }
#else
        static readonly MethodInfo buffer = typeof(RenderTexture).GetMethod("GetNativeDepthBufferPtr", Type.EmptyTypes);
        static readonly PropertyInfo reversed = typeof(SystemInfo).GetProperty("usesReversedZBuffer"),
            commands = typeof(Camera).GetProperty("commandBufferCount");
        static bool Available() { return buffer != null && buffer.ReturnType == typeof(IntPtr) && reversed != null && commands != null; }
        static IntPtr Pointer(RenderTexture t) { return (IntPtr)buffer.Invoke(t, null); }
        static bool Reversed() { return (bool)reversed.GetValue(null, null); }
        static int Commands(Camera c) { return (int)commands.GetValue(c, null); }
        static Matrix4x4 View(Camera c) { return c.worldToCameraMatrix; }
#endif
        static readonly PropertyInfo hdr = typeof(Camera).GetProperty("allowHDR") ?? typeof(Camera).GetProperty("hdr");
        static bool enabled;
        static void Disable(Exception e) { enabled = false; Native.guvr_log("eye depth unavailable: " + e.Message); }

        public static void Enable()
        {
            if (!Entry.Dx11 || !Cfg.B("SubmitDepth", false)) return;
            try
            {
                if (hdr == null || !Available() || Marshal.SizeOf(typeof(Eye)) != (IntPtr.Size == 8 ? 84 : 76)) return;
                guvr_depth_enable();
                enabled = true;
            }
            catch (Exception e) { Disable(e); }
        }

        Eye data;
        Camera current;
        RenderTexture texture;
        Matrix4x4 expected, expectedView;
        int token;
        bool active, witnessed;
        public void Begin(int slot, bool reticle, bool laser)
        {
            active = false;
            if (!enabled || reticle || laser) return;
            try
            {
                token = slot;
                active = guvr_depth_ticket(slot, out data.id, recentered ? 1 : 0) != 0 && !Quality.OwnPipeline;
                recentered = false;
            }
            catch (Exception e) { Disable(e); }
        }

        static bool Direct(Camera c)
        {
            if (c.orthographic || c.actualRenderingPath != RenderingPath.Forward || Commands(c) != 0 ||
                (bool)hdr.GetValue(c, null)) return false;
            // An image effect can redirect the camera through a temporary color/depth pair.
            const BindingFlags methods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (MonoBehaviour b in c.GetComponents<MonoBehaviour>())
            {
                if (b == null || !b.enabled) continue;
                for (Type t = Ty.Of(b); t != null && t.FullName != "UnityEngine.MonoBehaviour"; t = t.BaseType)
                    if (t.GetMethod("OnRenderImage", methods) != null) return false;
            }
            return true;
        }

        bool Matches(Camera c)
        {
            Rect r = c.rect;
            if (c.targetTexture != texture || r.x != 0 || r.y != 0 || r.width != 1 || r.height != 1 ||
                c.nearClipPlane != data.nearZ || c.farClipPlane != data.farZ || !Direct(c)) return false;
            Matrix4x4 p = c.projectionMatrix, v = View(c);
            for (int n = 0; n < 16; ++n)
                if (p[n] != expected[n] || !(Mathf.Abs(v[n] - expectedView[n]) < .001f)) return false;
            return true;
        }

        public void BeforeRender(Camera c)
        {
            if (!active || current == null || c != current) return;
            try { witnessed = Matches(c); }
            catch (Exception e) { active = false; Disable(e); }
        }

        public void Render(Camera c, RenderTexture target, IntPtr color, int eye, float[] f, Matrix4x4 projection, float scale)
        {
            if (!active) { Bare.Render(c); return; }
            try
            {
                int o = 14 + 4 * eye;
                data.size = Marshal.SizeOf(typeof(Eye)); data.version = 1;
                data.eye = eye; data.color = color; data.width = target.width; data.height = target.height;
                data.nearZ = c.nearClipPlane; data.farZ = c.farClipPlane; data.metresPerUnit = 1 / scale;
                data.left = f[o]; data.right = f[o + 1]; data.up = f[o + 2]; data.down = f[o + 3];
                texture = target; expected = projection;
                expectedView = Matrix4x4.TRS(c.transform.position, c.transform.rotation, new Vector3(1, 1, -1)).inverse;
                witnessed = false; current = c;
            }
            catch (Exception e) { active = false; Disable(e); }
            try { Bare.Render(c); }
            finally { current = null; }
            if (!active || !witnessed) return;
            try
            {
                if (!Matches(c) || !target.IsCreated() || target.antiAliasing != 1 || target.depth <= 0 ||
                    target.GetNativeTexturePtr() != color) return;
                data.reversed = Reversed() ? 1 : 0;
                data.resource = Pointer(target);
                if (data.resource != IntPtr.Zero && data.resource != color) guvr_depth_eye(token, ref data);
            }
            catch (Exception e) { active = false; Disable(e); }
        }
#endif
    }
}
