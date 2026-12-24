using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    // Part of the option "Fix Clipping Objects". GPU Instancer draws plants, stones and houses without objects, and the graphics card leaves out what the flat camera does not see.
    // The edge of the view it takes from the camera (keep.cpp hands it the headset's). What is covered it takes from the depth of the flat picture, and that is wrong for the headset: switched off.
    static class Instanced
    {
        static readonly Dictionary<int, bool> were = new Dictionary<int, bool>(); static readonly List<UnityEngine.Object> ours = new List<UnityEngine.Object>(); static Type type; static FieldInfo occ; static int tries; static float next; static bool said;
        public static void Look()
        {
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + (tries < 20 ? 1 : 5); if (type == null) { if (tries++ > 60) return; type = Rig.FindType("GPUInstancer.GPUInstancerPrototype"); if (type == null) return; occ = type.GetField("isOcclusionCulling"); }
            if (occ == null) return; int n = 0;
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(type)) { if (o == null) continue; int id = o.GetInstanceID(); if (!were.ContainsKey(id)) { were[id] = (bool)occ.GetValue(o); ours.Add(o); }
                if (!(bool)occ.GetValue(o)) continue; occ.SetValue(o, false); n++; }
            if (n > 0 && !said) { said = true; Native.guvr_log("GPU Instancer: " + n + " kinds of things are no longer left out when covered"); }
        }
        public static void Back() { foreach (UnityEngine.Object o in ours) if (o != null) occ.SetValue(o, were[o.GetInstanceID()]); ours.Clear(); were.Clear(); said = false; next = 0; }
    }
}
