using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GUVR.App
{
    // A profile holds only what differs from the settings for all games, and the diagnosis lies in library.ini. So that the text file of a game says everything, a block of comments stands at its top:
    // how the game runs, what does not work, and every setting that applies. Comments, not values: a later change of the settings for all games still reaches the game.
    class ProfileText : Options
    {
        const string From = "; ===== Uni2VR =====", To = "; ===== / Uni2VR ====="; static readonly Dictionary<string, string> done = new Dictionary<string, string>();
        readonly Ini own; readonly List<string> o = new List<string>(); string tab = "", group = "", head = ""; ProfileText(Ini f) { own = f; }

        public static void All(string except) { foreach (FileInfo f in Profiles.All()) { string k = Path.GetFileNameWithoutExtension(f.Name); if (k != except) One(k); } }
        // never while the game runs: it writes the same file
        public static void One(string key)
        {
            Func<string, string> was = Cfg.Get; try
            {
                string file = Profiles.Of(key); if (!File.Exists(file)) return; DateTime at = File.GetLastWriteTimeUtc(file); Ini lib = new Ini(Path.Combine(Engine.Root, "library.ini")), all = Ini.Global; string old = lib.Get(key + ".Playable");
                string state = at.Ticks + "|" + File.GetLastWriteTimeUtc(Path.Combine(Engine.Root, "settings.ini")).Ticks + "|" + lib.Get(key + ".Runs") + "|" + lib.Get(key + ".Issues") + "|" + old, seen; if (done.TryGetValue(key, out seen) && seen == state) return;
                List<string> l = File.ReadAllLines(file).ToList(), before = l.ToList(); int a = l.IndexOf(From), b = l.IndexOf(To); if (a >= 0 && b > a) l.RemoveRange(a, b - a + 1); while (l.Count > 0 && l[0].Trim() == "") l.RemoveAt(0);
                Ini own = new Ini(file), rule = new Ini(Path.Combine(Engine.Root, "rules", key + ".ini")); Cfg.Get = k => own.Get(k) ?? rule.Get(k) ?? all.Get(k);
                List<string> t = new List<string> { From, "; " + (own.Get("GameTitle") ?? key), ";", "; " + Lang.T("This part is written by Uni2VR, changes in it are lost."), ";" }; int runs = Library.Runs(key); int p;
                t.Add("; " + Lang.T(Diagnosis.Question) + " " + (runs > 0 ? Lang.T(Diagnosis.Runs[runs - 1]) + " (" + runs + "/5)" : Lang.T("Not rated yet"))); if (runs == 0 && int.TryParse(old, out p)) t.Add("; " + Lang.F("Earlier rating: {0} %", p));
                List<string> bad = Library.Issues(key); if (bad.Count > 0) { t.Add("; " + Lang.T("What does not work:")); foreach (string x in bad) { string n = Diagnosis.Known.FirstOrDefault(y => y.StartsWith(x + "|")); t.Add(";   - " + (n == null ? x : Lang.T(n.Substring(x.Length + 1)))); } }
                ProfileText s = new ProfileText(own); s.Build(); t.Add(";"); t.Add("; " + Lang.T("All settings of this game. With *: set in this profile, its line is below. Without: from the settings for all games.")); t.AddRange(s.o); t.Add(To); t.Add(""); t.AddRange(l);
                if (!t.SequenceEqual(before)) { string tmp = file + ".tmp"; File.WriteAllLines(tmp, t); File.SetLastWriteTimeUtc(tmp, at); if (File.GetLastWriteTimeUtc(file) != at) { File.Delete(tmp); return; } File.Replace(tmp, file, null); File.SetLastWriteTimeUtc(file, at); /* the list sorts by it, and the newest of two profiles counts */ }
                done[key] = state;
            }
            catch (IOException e) { Engine.Log("profile text " + key + ": " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profile text " + key + ": " + e.Message); }
            finally { Cfg.Get = was; }
        }

        bool Shown { get { return cond == null || cond(); } }
        void Line(string label, string key, string shown, string raw)
        {
            if (head != tab + "|" + group) { head = tab + "|" + group; o.Add(";"); o.Add("; [" + Lang.T(tab) + (group == "" || group == tab ? "" : " / " + Lang.T(group)) + "]"); }
            o.Add("; " + (own.Get(key) != null ? "* " : "  ") + (raw == null ? Lang.T(label) + ": " + shown : (Lang.T(label) + ": " + shown).PadRight(46) + "  " + key + "=" + raw));
        }
        static string Name(string[] list, string v) { string n = list.FirstOrDefault(x => x.Split('|')[0].Equals(v, StringComparison.OrdinalIgnoreCase)); return n == null ? v == "" ? "–" : v : Lang.T(n.Substring(n.IndexOf('|') + 1)); }
        protected override void Add(string t) { tab = t; group = ""; } protected override void Section(string t) { group = t; }
        protected override void Note(string s) { } protected override void Full() { } protected override void Button(string label, string help) { } protected override void Stats() { }
        protected override void Choice(string label, string key, string def, string help, params string[] list) { if (!Shown) return; string v = Cfg.S(key, def); if (key.StartsWith("Map") && v == def) return; Line(label, key, Name(list, v), v); }
        protected override void Slider(string label, string key, float def, float min, float max, float step, float mul, string unit, string help)
        {
            if (!Shown) return; string v = Cfg.S(key, def.ToString(CultureInfo.InvariantCulture)); float f; bool ok = float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f); Line(label, key, ok ? (f * mul).ToString("0.#", CultureInfo.InvariantCulture) + (unit == "" ? "" : " " + unit) : v, v);
        }
        protected override void Pair(string label, string k1, string d1, string k2, string d2, string help, string[] o1, string[] o2)
        {
            if (!Shown) return; string a = Cfg.S(k1, d1), b = Cfg.S(k2, d2); if (d1 == "none" && a == "none" && b == "none") return; Line(label, k1, Name(o1, a), a); Line(label + " 2", k2, Name(o2, b), b);
        }
        protected override void Effect(string label, string key, string help) { bool on = Cfg.S("KeepEffects", "").Split(',', ' ').Contains(key); Line(label, "KeepEffects", on ? Lang.T("Game") : Lang.T("Off"), null); }
    }
}
