// The game runs VR of its own: it has VR support, or another VR mod left its files there and switched Unity's VR on. Both then talk to the headset from one program. SteamVR keeps one state per
// program: our OpenXR connection resets it under the feet of the game's OpenVR, and the game crashes in vrclient.dll. So the game lets go of the headset first, and only then we connect.
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GUVR
{
    static class GameVr
    {
#if UNITY4 || UNITY43
        public static bool Gone() { return true; }   // Unity 4 has no VR of its own
#else
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public, Inst = BindingFlags.Instance | BindingFlags.Public;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
        static bool SteamIn { get { return GetModuleHandleW(IntPtr.Size == 8 ? "vrclient_x64.dll" : "vrclient.dll") != IntPtr.Zero; } }
        static int step, since; static Type xr; static bool again;

        // asked before every try to connect; true: nobody else in this program holds the headset
        public static bool Gone()
        {
            if (step == 2) return true; int now = Environment.TickCount;
            try
            {
                if (step == 0)
                {
                    xr = Rig.FindType("UnityEngine.XR.XRSettings") ?? Rig.FindType("UnityEngine.VR.VRSettings"); string name = Device(); bool old = name != "" && (Enabled() || SteamIn), plug = Plugin(false);
                    if (!old && !plug || !Fixes.May(Fix.GameVrOff, "the game runs VR of its own (" + (old ? name : "XR plugin") + "), it is switched off first")) { step = 2; return true; }
                    if (plug) Plugin(true); if (old) { PropertyInfo e = xr.GetProperty("enabled", Stat); if (e != null && e.CanWrite) e.SetValue(null, false, null); Unload(""); } step = 1; since = now; return false;
                }
                // Unity lets go at the start of the next picture, SteamVR's part leaves the program with it
                int t = now - since; string left = Device(); if (left != "" && t > 1500 && !again) { again = true; Unload("None"); }
                if (t < 1000 || (left != "" || SteamIn) && t < 6000) return false;
                Native.guvr_log("VR of the game: " + (left == "" ? "off" : "still there (" + left + ")") + (SteamIn ? ", vrclient still loaded" : "") + " after " + t + " ms"); step = 2;
            }
            catch (Exception e) { Native.guvr_log("VR of the game: " + (e.InnerException ?? e).Message); step = 2; }
            return true;
        }
        static bool Enabled() { PropertyInfo p = xr == null ? null : xr.GetProperty("enabled", Stat); return p != null && (bool)p.GetValue(null, null); }
        static string Device()
        {
            if (xr == null) return ""; PropertyInfo p = xr.GetProperty("loadedDeviceName", Stat) ?? xr.GetProperty("loadedDevice", Stat); object v = p == null ? null : p.GetValue(null, null); string s = v == null ? "" : v.ToString();
            return s.ToLowerInvariant() == "none" ? "" : s;
        }
        static void Unload(string name)
        {
            MethodInfo m = xr.GetMethod("LoadDeviceByName", Stat, null, new[] { typeof(string) }, null); if (m != null) { m.Invoke(null, new object[] { name }); return; }
            PropertyInfo p = xr.GetProperty("loadedDevice", Stat); if (p != null && p.CanWrite) p.SetValue(null, Ty.Enum(p.PropertyType, 0), null);   // before Unity 5.4
        }
        // the newer way: XR plugins with a manager (Unity 2019.3 and later)
        static bool Plugin(bool stop)
        {
            Type t = Rig.FindType("UnityEngine.XR.Management.XRGeneralSettings"); PropertyInfo ip = t == null ? null : t.GetProperty("Instance", Stat); object g = ip == null ? null : ip.GetValue(null, null); if (g == null || g.Equals(null)) return false;
            PropertyInfo mp = Ty.Of(g).GetProperty("Manager", Inst); object m = mp == null ? null : mp.GetValue(g, null); if (m == null || m.Equals(null)) return false;
            PropertyInfo ap = Ty.Of(m).GetProperty("activeLoader", Inst); object a = ap == null ? null : ap.GetValue(m, null); if (a == null || a.Equals(null)) return false;
            if (stop) foreach (string n in new[] { "StopSubsystems", "DeinitializeLoader" }) { MethodInfo x = Ty.Of(m).GetMethod(n, Inst, null, new Type[0], null); if (x != null) x.Invoke(m, null); } return true;
        }
#endif
    }
}
