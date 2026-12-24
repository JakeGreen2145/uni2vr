// Some games dissolve figures that stand close to the camera, so they do not block a view over the shoulder. In VR somebody right in front of the player is then only eyes and what they carry.
// Which value of a material does that is every game's own choice. This writes down the figures close by, once each, so the log shows it.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Figures
    {
        static readonly HashSet<int> seen = new HashSet<int>(); static int said; static readonly string[] words = { "fade", "dither", "dissolve", "camera", "proxim", "distance", "opacity", "transparen", "hide", "visib" };
        static object Ask(object o, string name, params object[] a)
        {
            foreach (MethodInfo m in Ty.Of(o).GetMethods(BindingFlags.Instance | BindingFlags.Public)) { if (m.Name != name) continue; ParameterInfo[] p = m.GetParameters(); if (p.Length != a.Length || a.Length > 0 && p[0].ParameterType.Name != (a[0] is string ? "String" : "Int32")) continue; return m.Invoke(o, a); } return null;
        }
        public static void Look(Vector3 eye, float scale)
        {
            if (said >= 14) return; int at = 0;
            foreach (SkinnedMeshRenderer r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>())
            {
                Bounds b = r.bounds; float far = (b.center - eye).magnitude / scale; if (far > 3.5f || far < .5f || b.size.y < .5f * scale || !seen.Add(r.GetInstanceID())) continue; if (said++ >= 14 || ++at > 3) return;
                string s = "figure close by: " + r.name + " " + far.Txt("F1") + " m, " + (r.enabled ? r.isVisible ? "drawn" : "not in any picture" : "switched off");
                foreach (Material m in Bare.Shared(r))
                {
                    if (m == null || m.shader == null) continue; s += "; " + m.shader.name;
                    try { object n = Ask(m.shader, "GetPropertyCount"); for (int i = 0; n != null && i < Convert.ToInt32(n); i++) { string p = Ask(m.shader, "GetPropertyName", i) as string; if (p == null) break; string l = p.ToLower(); foreach (string w in words) if (l.Contains(w)) { string kind = Ask(m.shader, "GetPropertyType", i) + ""; if (kind == "Float" || kind == "Range" || kind == "2" || kind == "3") s += " " + p + "=" + Convert.ToSingle(Ask(m, "GetFloat", p)).Txt("F2"); break; } } } catch (Exception e) { s += " (" + (e.InnerException ?? e).Message + ")"; }
                }
                Native.guvr_log(s.Length > 900 ? s.Substring(0, 900) : s);
            }
        }
    }
}
