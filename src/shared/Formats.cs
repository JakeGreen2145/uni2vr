using System;
using System.Collections.Generic;
using System.Globalization;

// How profiles of earlier versions become profiles of this one. The website reads the two lists below as well (tools/build_data.py there), so both always do the same.
// When a version removes, renames or rescales an option: raise Now by one and add its steps. Never give an old name a new meaning, never use a removed name again: take a new name and a "rename" step.
// Only a new default needs no step: existing profiles keep the value they were made with.
namespace GUVR
{
    static class Formats
    {
        public const string Key = "ProfileFormat";   // noted in every profile and in settings.ini. Without it: 1
        public const int Now = 3;
        // format|value|key|old|new    a value that is no longer offered
        // format|rename|old key|new key[|factor]    another name, a number times the factor when the unit changed
        // format|drop|key
        public static readonly string[] Steps = {
            "2|value|AntiAliasing|ssaa|smaa",
            "2|value|AntiAliasing|taa|calm", "2|value|AntiAliasing|msaa2|calm", "2|value|AntiAliasing|msaa4|calm", "2|value|AntiAliasing|msaa8|calm",
            "3|drop|AutoCenter", "3|drop|ComboRecenter", "3|drop|ComboRecenter2" };
        // The problems stand in a profile as text: earlier text|id. Ids stay for ever.
        public static readonly string[] Problems = { "No UI|NoUi", "UI only on one eye|UiOneEye", "UI not transparent|UiNotTransparent" };

        static int Find(List<string> l, string key) { for (int i = l.Count - 1; i >= 0; i--) if (l[i].TrimStart().StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) return i; return -1; }
        static string Value(string line) { return line.Substring(line.IndexOf('=') + 1).Trim(); }
        static bool Number(string s, out double d) { return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d); }
        static bool Same(string a, string b) { double x, y; return a.Equals(b, StringComparison.OrdinalIgnoreCase) || (Number(a, out x) && Number(b, out y) && Math.Abs(x - y) < 1e-4); }
        public static int Of(List<string> l) { int i = Find(l, Key), n; return i >= 0 && int.TryParse(Value(l[i]), out n) && n > 0 ? n : 1; }
        // false: nothing to do. A profile of a later version stays as it is.
        public static bool Upgrade(List<string> l) { return Upgrade(l, Steps, Now); }
        public static bool Upgrade(List<string> l, string[] steps, int now)
        {
            int from = Of(l); if (from >= now) return false;
            for (int n = from + 1; n <= now; n++) foreach (string s in steps)
            {
                string[] p = s.Split('|'); if (p[0] != n.ToString(CultureInfo.InvariantCulture)) continue; int i = Find(l, p[2]); if (i < 0) continue; string v = Value(l[i]);
                if (p[1] == "value") { if (Same(v, p[3])) l[i] = p[2] + "=" + p[4]; continue; }
                for (int j; (j = Find(l, p[2])) >= 0; ) l.RemoveAt(j);
                if (p[1] != "rename" || Find(l, p[3]) >= 0) continue; double d;   // the new name is there already: it counts
                if (p.Length > 4 && Number(v, out d)) v = Math.Round(d * double.Parse(p[4], CultureInfo.InvariantCulture), 4).ToString(CultureInfo.InvariantCulture); l.Add(p[3] + "=" + v);
            }
            for (int j; (j = Find(l, Key)) >= 0; ) l.RemoveAt(j); l.Add(Key + "=" + now); return true;
        }
    }
}
