// Games may ship .NET and Unity reduced to what they use themselves (code stripping). What GUVR needs beyond that is missing, and the part using it fails only when it runs.
// Compiling every method of GUVR once at the start finds all of it at once: the log names each missing piece and where GUVR uses it.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace GUVR
{
    static class Stripped
    {
        public static readonly Dictionary<string, List<string>> Missing = new Dictionary<string, List<string>>();
        public static void Check()
        {
#if !IL2CPP
            DateTime t0 = DateTime.Now; int n = 0;
            const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            if (!Able()) return; Type[] types = Types(); if (types == null) return;
            foreach (Type t in types)
            {
                if (t == null || t.ContainsGenericParameters || t.Name == "Nat") continue; /* compiling that class would load GUVR.Rescue.dll, see Bare.Need */ List<MethodBase> ms = new List<MethodBase>();
                try { ms.AddRange(t.GetMethods(all)); ms.AddRange(t.GetConstructors(all)); } catch (Exception e) { Note(e, t.Name); continue; }
                foreach (MethodBase m in ms)
                {
                    if (Skip(m)) continue;
                    try { if (Compile(m)) n++; else Note(null, t.Name + "." + m.Name); } catch (DllNotFoundException) { Native.guvr_log("stripping check: no Mono runtime found"); return; } catch (EntryPointNotFoundException) { Native.guvr_log("stripping check: no Mono runtime found"); return; } catch (Exception e) { Note(e, t.Name + "." + m.Name); }
                }
            }
            Native.guvr_log("stripping check: " + n + " methods in " + (int)(DateTime.Now - t0).TotalMilliseconds + " ms" + (Missing.Count == 0 ? ", nothing missing" : ", the game lacks " + Missing.Count + ":"));
            foreach (KeyValuePair<string, List<string>> k in Missing) Native.guvr_log("  " + k.Key + "  <- " + string.Join(", ", k.Value.ToArray()));
#endif
        }
        // each of these may be missing itself: kept apart, so that only that piece fails
        static Type[] Types() { try { return typeof(Stripped).Assembly.GetTypes(); } catch (Exception e) { Native.guvr_log("stripping check: " + e.Message); return null; } }
        static bool Skip(MethodBase m) { try { return m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0 || (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0; } catch (Exception) { return m.IsAbstract; } }
        // Old Mono (Unity up to 2017): Mono itself compiles and answers 0 for a method that lacks something. The newer one ends the whole game there now and then (Golden Light),
        // so it is asked through .NET, which turns the same thing into an exception. A game without that way is not checked: this is only for the log.
        [System.Runtime.InteropServices.DllImport("mono.dll", EntryPoint = "mono_compile_method")] static extern IntPtr CompileOld(IntPtr m);
        static readonly bool old = Type.GetType("System.ValueTuple") == null && Environment.Version.Major < 4;
        static bool Compile(MethodBase m) { if (old) return CompileOld(m.MethodHandle.Value) != IntPtr.Zero; Prepare(m); return true; }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void Prepare(MethodBase m) { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); }
        static bool Able() { if (old) return true; try { Prepare(typeof(Stripped).GetMethod("Check")); return true; } catch (Exception e) { Native.guvr_log("stripping check: not possible in this game, " + e.Message); return false; } }
        static void Note(Exception e, string where)
        {
            if (e == null) e = new Exception("does not compile, something it uses is missing");
            if (e is TargetInvocationException && e.InnerException != null) e = e.InnerException; string what = e.Message; int i = what.IndexOf(": "); if (e is MissingMemberException && i > 0) what = what.Substring(i + 2);
            List<string> l; if (!Missing.TryGetValue(what, out l)) Missing[what] = l = new List<string>(); if (l.Count < 60) l.Add(where);
        }
    }
}
