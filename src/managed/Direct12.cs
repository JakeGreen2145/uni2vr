using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GUVR
{
    // Keep the Unity 4/5 compile references. Ty resolves public APIs in the actual player
    // on both Mono and IL2CPP. A stripped API disables this route before borrowing images.
    sealed class Direct12
    {
        [DllImport("guvr_core", CallingConvention = CallingConvention.Cdecl)]
        static extern int guvr_borrow12(int token, out IntPtr left, out IntPtr right);
        [DllImport("guvr_core", CallingConvention = CallingConvention.Cdecl)]
        public static extern void guvr_submit12(int token, int complete);

        readonly MethodInfo external, copy, createFence;
        readonly PropertyInfo passed;
        readonly object[] fenceArgs;
        readonly object rgba;
        readonly Texture2D[] targets = new Texture2D[2];
        readonly IntPtr[] pointers = new IntPtr[2];
        RenderTexture stage;
        object fence;
        int pending, started;
        int width, height;

        static Type Require(string name)
        {
            Type t = Ty.Find("UnityEngine." + name);
            if (t == null) throw new NotSupportedException(name);
            return t;
        }

        public Direct12()
        {
            Type graphics = Require("Graphics"), texture = Require("Texture"), format = Require("TextureFormat");
            Type kind = Require("Rendering.GraphicsFenceType"), flags = Require("Rendering.SynchronisationStageFlags");
            PropertyInfo support = Require("SystemInfo").GetProperty("supportsGraphicsFence");
            PropertyInfo copies = Require("SystemInfo").GetProperty("copyTextureSupport");
            if (support == null || !(bool)support.GetValue(null, null) || copies == null ||
                (Convert.ToInt32(copies.GetValue(null, null)) & Convert.ToInt32(Ty.Parse(copies.PropertyType, "RTToTexture"))) == 0)
                throw new NotSupportedException("Graphics fences or GPU RenderTexture copies unavailable");
            external = Require("Texture2D").GetMethod("CreateExternalTexture",
                new Type[] { typeof(int), typeof(int), format, typeof(bool), typeof(bool), typeof(IntPtr) });
            copy = graphics.GetMethod("CopyTexture", new Type[] { texture, texture });
            createFence = graphics.GetMethod("CreateGraphicsFence", new Type[] { kind, flags });
            passed = Require("Rendering.GraphicsFence").GetProperty("passed");
            if (external == null || copy == null || createFence == null || passed == null)
                throw new NotSupportedException("Unity external texture, copy or fence API stripped");
            fenceArgs = new object[] { Ty.Parse(kind, "AsyncQueueSynchronisation"), Ty.Parse(flags, "AllGPUOperations") };
            rgba = Ty.Parse(format, "RGBA32");
        }

        public void Reset(int w, int h)
        {
            for (int i = 0; i < 2; ++i) {
                if (targets[i] != null) UnityEngine.Object.Destroy(targets[i]);
                targets[i] = null;
            }
            if (stage != null) { stage.Release(); UnityEngine.Object.Destroy(stage); stage = null; }
            width = w;
            height = h;
        }

        public void Copy(int token, RenderTexture[] eyes)
        {
            if (eyes == null || guvr_borrow12(token, out pointers[0], out pointers[1]) == 0) {
                guvr_submit12(token, 0);
                return;
            }
            try {
                if (stage == null) {
                    stage = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
                    stage.hideFlags = HideFlags.HideAndDontSave;
                }
                if (!stage.IsCreated()) stage.Create();
                if (!stage.IsCreated()) throw new InvalidOperationException("D3D12 staging render texture");
                bool srgb = Bare.SrgbWrite;
                try {
                    Bare.SrgbWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                    for (int i = 0; i < 2; ++i) {
                        if (targets[i] == null) {
                            targets[i] = (Texture2D)external.Invoke(null, new object[] { width, height, rgba, false, false, pointers[i] });
                            if (targets[i] == null || targets[i].GetNativeTexturePtr() != pointers[i])
                                throw new InvalidOperationException("D3D12 external texture identity");
                            targets[i].hideFlags = HideFlags.HideAndDontSave;
                        }
                        Bare.Blit(eyes[i], stage, new Vector2(1, -1), new Vector2(0, 1));
                        RenderTexture.active = null;
                        copy.Invoke(null, new object[] { stage, targets[i] });
                    }
                    fence = createFence.Invoke(null, fenceArgs);
                    pending = token;
                    started = Environment.TickCount;
                } finally { Bare.SrgbWrite = srgb; RenderTexture.active = null; }
            } catch (Exception e) { Fail(token, e); }
        }

        // Poll at the next end of frame, never spin on a command the render thread
        // may still be recording. No second prediction until the same ticket ends.
        public bool Finish()
        {
            if (pending == 0) return true;
            int token = pending;
            try {
                if (!(bool)passed.GetValue(fence, null)) {
                    if (unchecked(Environment.TickCount - started) < 2000) return false;
                    throw new TimeoutException("D3D12 Unity fence");
                }
                pending = 0;
                fence = null;
                guvr_submit12(token, 1);
                return true;
            } catch (Exception e) { Fail(token, e); return false; }
        }

        void Fail(int token, Exception e)
        {
            Native.guvr_log("D3D12 handoff failed: " + e);
            pending = 0;
            guvr_submit12(token, -1);
        }
    }
}
