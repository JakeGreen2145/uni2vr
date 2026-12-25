// Unity stops the animation of a figure as soon as none of its parts is in a picture any more, and with it everything that hangs on it: walking (root motion), shots, reloading.
// The mod hides parts (body, arms) or puts the eyes where the figure is out of sight. So what it hides, and the player's own figure in first person view, is told to go on animating unseen.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Lively
    {
        static readonly Dictionary<int, float> seen = new Dictionary<int, float>();
        static bool Due(int id) { float now = Time.unscaledTime, t; if (seen.TryGetValue(id, out t) && now < t) return false; if (seen.Count > 500) seen.Clear(); seen[id] = now + 2; /* some games set it again */ return true; }
        // the whole figure: everything below and what drives it from above
        public static void Figure(Transform t)
        {
            if (t == null || !Due(t.GetInstanceID()) || !Fixes.On(Fix.KeepAnimated)) return; try { foreach (Animator a in t.GetComponentsInChildren<Animator>()) Set(a); Above(t); foreach (Component a in OldBelow(t)) SetOld(a); } catch (Exception) { }
        }
        // one part of it
        public static void Part(Renderer r) { if (r == null || !Due(r.GetInstanceID()) || !Fixes.On(Fix.KeepAnimated)) return; try { Above(r.transform); } catch (Exception) { } }
        static void Above(Transform t) { for (; t != null; t = t.parent) { Set(t.GetComponent<Animator>()); SetOld(Old(t)); } }
        static void Say(string n) { Fixes.May(Fix.KeepAnimated, n + " goes on moving while it is out of sight"); }
        // Hiding a renderer by switching it off tells the game that nobody sees the figure, and some then stop it. Without materials it is drawn as nothing, but stays switched on and counts as seen: for the game there is no difference.
        static bool noStrip; public struct Bare_ { public Renderer r;
#if IL2CPP
            public GObj m; }
        static bool Strip(Renderer r, out Bare_ b) { b.r = r; b.m = r.TakeMaterials(); return b.m != null; } static void Dress(Bare_ b) { b.r.GiveMaterials(b.m); }
#else
            public Material[] m; }
        static readonly Material[] nothing = new Material[0];
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static bool Strip(Renderer r, out Bare_ b) { b.r = r; b.m = r.sharedMaterials; r.sharedMaterials = nothing; return true; }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void Dress(Bare_ b) { b.r.sharedMaterials = b.m; }
#endif
        static readonly List<Bare_> bare = new List<Bare_>();
        public static bool Undress(Renderer r)
        {
            if (noStrip || !(r is MeshRenderer || r is SkinnedMeshRenderer) || !Fixes.On(Fix.HideBySkin)) return false; foreach (Bare_ x in bare) if (x.r == r) return true; Bare_ b;
            try { if (Strip(r, out b)) { bare.Add(b); return true; } } catch (Exception) { } noStrip = true; Native.guvr_log("materials cannot be taken off in this game, hidden parts are switched off instead"); return false;
        }
        public static void DressAll() { if (bare.Count == 0) return; foreach (Bare_ b in bare) if (b.r != null) Dress(b); bare.Clear(); }
        static readonly Component[] none = new Component[0];
#if IL2CPP
        static bool sought, old;
        static bool Has { get { if (!sought) { sought = true; old = Il.Class("UnityEngine.Animation") != IntPtr.Zero; } return old; } }
        static Component[] OldBelow(Transform t) { return Has ? t.GetComponentsInChildren<Animation>() : none; } static Component Old(Transform t) { return Has ? t.GetComponent<Animation>() : null; }
        static void Set(Animator a) { if (a == null || a.cullingMode <= 0) return; a.cullingMode = 0; Say(a.name); }
        static void SetOld(Component c) { Animation a = c as Animation; if (a == null || a.cullingType <= 0) return; a.cullingType = 0; Say(a.name); }
#else
        // by name: games without old animations do not ship the class, and stripped ones lack the property
        static bool sought; static Type old; static PropertyInfo mode, oldMode;
        static void Seek() { if (sought) return; sought = true; mode = typeof(Animator).GetProperty("cullingMode"); old = Rig.FindType("UnityEngine.Animation"); if (old != null) oldMode = old.GetProperty("cullingType"); }
        static Component[] OldBelow(Transform t) { Seek(); return old == null || oldMode == null ? none : t.GetComponentsInChildren(old); } static Component Old(Transform t) { Seek(); return old == null || oldMode == null ? null : t.GetComponent(old); }
        static void Set(Animator a) { Seek(); Always(a, mode); } static void SetOld(Component a) { Always(a, oldMode); }
        static void Always(Component a, PropertyInfo p) { if (a == null || p == null || !p.CanWrite || Convert.ToInt32(p.GetValue(a, null)) == 0) return; p.SetValue(a, Enum.ToObject(p.PropertyType, 0), null); Say(a.name); }
#endif
    }
}
