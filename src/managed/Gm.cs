using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
namespace GUVR
{
    // Developer version: how much time and how much memory of the game each part of a picture takes.
    static class Gm { static readonly Dictionary<string, long> d = new Dictionary<string, long>(); static string at = "the game"; static long was; static readonly Dictionary<string, double> ms = new Dictionary<string, double>(); static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); static float next; static int n;
#if IL2CPP && DEV
        [DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr il2cpp_gc_get_used_size();
        public static void Mark(string s) { long u = il2cpp_gc_get_used_size().ToInt64(); long v; if (u > was) { d.TryGetValue(at, out v); d[at] = v + u - was; } double q; ms.TryGetValue(at, out q); ms[at] = q + w.Elapsed.TotalMilliseconds; w.Reset(); w.Start(); was = u; at = s; if (s == "the game") { n++; if (Time.unscaledTime > next) { next = Time.unscaledTime + 5; string t = "GC per picture, KB:"; foreach (KeyValuePair<string, double> k in ms) if (k.Value / n > .02) t += " <" + k.Key + " " + (k.Value / n).ToString("F2") + " ms>"; ms.Clear(); foreach (KeyValuePair<string, long> k in d) if (k.Value / 1024 / n > 0) t += " [" + k.Key + " " + k.Value / 1024 / n + "]"; Native.guvr_log(t); d.Clear(); n = 0; } } Native.guvr_mark(s); }
#else
        public static void Mark(string s) { Native.guvr_mark(s); }
#endif
    }
}
