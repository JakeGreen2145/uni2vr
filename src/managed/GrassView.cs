using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    // "Advanced Terrain Grass" draws its grass on the graphics card, and only what the game's flat camera sees. With hand aim that camera looks where the hand points: the grass in front of the player vanished.
    // While it asks, it gets the view of the headset (keep.cpp). Nothing is hooked in games without it.
    static class GrassView
    {
        const string Name = "AdvancedTerrainGrass.GrassManager"; public static bool On; static int tries; static float next; static Type type; static FieldInfo depth; static bool told;
        public static void Look()
        {
            if (Time.unscaledTime < next || tries > 40 || !Fixes.On(Fix.GrassView)) return; next = Time.unscaledTime + (On ? 5 : 2);
            if (!On)
            {
                tries++; type = Rig.FindType(Name); if (type == null) return; tries = 99;
#if IL2CPP
                IntPtr[] code = Il.Code(Name); IntPtr cam = IntPtr.Zero, group = cam;
#else
                Type g = Rig.FindType("UnityEngine.CullingGroup"); IntPtr[] code = new IntPtr[0]; IntPtr cam = typeof(Camera).TypeHandle.Value, group = g == null ? IntPtr.Zero : g.TypeHandle.Value;
#endif
                int got = Native.guvr_grass_init(cam, group, code, code.Length); On = (got & 3) == 3; Native.guvr_log("fix GrassView: grass of its own kind, hooks " + got); if (On) { tries = 0; depth = type.GetField("HiZBuffer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); }
            }
            // what the flat picture covers is not covered for the headset
            if (depth != null) foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type)) if (o != null && depth.GetValue(o) != null) { depth.SetValue(o, null); if (!told) { told = true; Native.guvr_log("grass is no longer left out where the flat picture covers it"); } }
        }
    }
}
