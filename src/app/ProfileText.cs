using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GUVR.App
{
    // The text file of a game says everything, always in English: name, rating and problems as comments, below them every setting with its value.
    // What a profile lacks is filled in from the shipped rules, the settings for all games or the defaults, in this order.
    class ProfileText : Options
    {
        public const string Head = "; ==== Uni2VR ===="; const string From = "; ===== Uni2VR =====", To = "; ===== / Uni2VR ====="; static readonly Dictionary<string, string> done = new Dictionary<string, string>();
        readonly Func<string, string> own; readonly List<KeyValuePair<string, string>> o = new List<KeyValuePair<string, string>>(); bool maps;
        ProfileText(Func<string, string> f) { own = f; }

        static Dictionary<string, string> defaults;
        // the value of a setting without a profile. Auto Inject: the switch in the window counts for all games anyway, a game only says whether it is left out.
        public static string General(string k, Func<string, string> rule, Ini all)
        {
            if (defaults == null) { Func<string, string> was = Cfg.Get; Cfg.Get = x => null; ProfileText s = new ProfileText(null); s.Build(); Cfg.Get = was; defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var p in s.o) defaults[p.Key] = p.Value; defaults["AutoAttach"] = "1"; }
            string d; defaults.TryGetValue(k, out d); return k == "AutoAttach" ? d : rule(k) ?? all.Get(k) ?? d;
        }
        public static bool Same(string a, string b) { float x, y; a = a ?? ""; b = b ?? ""; return a.Equals(b, StringComparison.OrdinalIgnoreCase) || (float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out x) && float.TryParse(b, NumberStyles.Float, CultureInfo.InvariantCulture, out y) && Math.Abs(x - y) < 1e-4f); }
        static Func<string, string> Rule(string key) { return new Ini(Path.Combine(Engine.Root, "rules", key + ".ini")).Get; }

        // Changed for all games: a game whose value was the general one goes along, a game with another value keeps it. Collected here, a slider changes many times per second.
        static readonly Dictionary<string, string> moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static void Before(string k) { if (k != "AutoAttach" && !moved.ContainsKey(k)) moved[k] = General(k, x => null, Ini.Global); }
        public static void Spread(string running)
        {
            if (moved.Count == 0) return; Ini all = Ini.Global; var m = moved.Where(p => !Same(p.Value, General(p.Key, x => null, all))).ToList(); moved.Clear(); if (m.Count == 0) return;
            foreach (FileInfo f in Profiles.All())
            {
                string key = Path.GetFileNameWithoutExtension(f.Name); try
                {
                    Ini own = new Ini(f.FullName); Func<string, string> rule = Rule(key); DateTime at = f.LastWriteTimeUtc; bool any = false;
                    foreach (var p in m) if (rule(p.Key) == null && own.Get(p.Key) != null && Same(own.Get(p.Key), p.Value)) { own.Set(p.Key, General(p.Key, rule, all)); any = true; }
                    if (any) { own.Save(); if (key != running) File.SetLastWriteTimeUtc(f.FullName, at); }   // the running game reads its file again when the time changes
                }
                catch (IOException e) { Engine.Log("profile " + key + ": " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profile " + key + ": " + e.Message); }
            }
            done.Clear();
        }

        public static void All(string except) { foreach (FileInfo f in Profiles.All()) { string k = Path.GetFileNameWithoutExtension(f.Name); if (k != except && k != "") One(k); } }
        // never while the game runs: it writes the same file
        public static void One(string key)
        {
            Func<string, string> was = Cfg.Get; try
            {
                string file = Profiles.Of(key); if (!File.Exists(file)) return; DateTime at = File.GetLastWriteTimeUtc(file); Ini lib = new Ini(Path.Combine(Engine.Root, "library.ini")), all = Ini.Global; string old = lib.Get(key + ".Playable");
                string state = at.Ticks + "|" + File.GetLastWriteTimeUtc(Path.Combine(Engine.Root, "settings.ini")).Ticks + "|" + lib.Get(key + ".Runs") + "|" + lib.Get(key + ".Issues") + "|" + lib.Get(key + ".RatedVersion") + "|" + old, seen; if (done.TryGetValue(key, out seen) && seen == state) return;
                List<string> before = File.ReadAllLines(file).ToList(), l = Bare(before);
                Ini own = new Ini(file); Func<string, string> rule = Rule(key); Cfg.Get = k => own.Get(k) ?? General(k, rule, all); int runs = Library.Runs(key), p;
                List<string> t = new List<string> { Head, "; " + (own.Get("GameTitle") ?? key), "; Runs: " + (runs > 0 ? Diagnosis.Runs[runs - 1] + " (" + runs + "/5)" : int.TryParse(old, out p) ? "~" + p + " %" : "Not rated") };
                List<string> bad = Library.Issues(key); if (bad.Count > 0) t.Add("; Problems: " + string.Join(", ", bad.Select(x => { string n = Diagnosis.Known.FirstOrDefault(y => y.StartsWith(x + "|")); return n == null ? x : n.Substring(x.Length + 1); })));
                ProfileText s = new ProfileText(own.Get); s.Build(); List<KeyValuePair<string, string>> v = new List<KeyValuePair<string, string>>();
                string unity = own.Get("UnityVersion") ?? Game.UnityOf(own.Get("GameExe")); if (unity != null) own.Set("UnityVersion", unity);   // profiles from before the versions were noted
                foreach (string k in new[] { "GameTitle", "GameExe", "SteamAppId", "StoreApp", "UnityVersion", "Uni2VRVersion", "RatedVersion", Formats.Key }) { string x = k == "RatedVersion" ? runs > 0 ? lib.Get(key + ".RatedVersion") : null : own.Get(k); if (x != null) v.Add(new KeyValuePair<string, string>(k, x)); }
                v.Add(new KeyValuePair<string, string>("AutoAttach", Cfg.Get("AutoAttach")));
                v.AddRange(s.o); HashSet<string> had = new HashSet<string>(v.Select(x => x.Key), StringComparer.OrdinalIgnoreCase) { "RatedVersion" };
                t.AddRange(l.Where(x => x.TrimStart().StartsWith(";"))); t.AddRange(v.Select(x => x.Key + "=" + x.Value)); t.AddRange(l.Where(x => !x.TrimStart().StartsWith(";") && x.Trim() != "" && !had.Contains(x.Split('=')[0].Trim())));
                if (!t.SequenceEqual(before)) { string tmp = file + ".tmp"; File.WriteAllLines(tmp, t); File.SetLastWriteTimeUtc(tmp, at); if (File.GetLastWriteTimeUtc(file) != at) { File.Delete(tmp); return; } File.Replace(tmp, file, null); File.SetLastWriteTimeUtc(file, at); /* the list sorts by it, and the newest of two profiles counts */ }
                done[key] = state;
            }
            catch (IOException e) { Engine.Log("profile text " + key + ": " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profile text " + key + ": " + e.Message); }
            finally { Cfg.Get = was; }
        }
        // without the head Uni2VR wrote before, also the long one of early 1.32. Comments of the player stay.
        // Which versions belong together: noted right before the injection, so the game does not write the file at the same time. A game that only runs flat says nothing about Uni2VR.
        public static void Versions(Game g)
        {
            try { Ini f = Ini.For(g.Key); string u = g.Unity == "?" ? f.Get("UnityVersion") : g.Unity; if (f.Get("UnityVersion") == u && f.Get("Uni2VRVersion") == Version && !f.Old) return; f.Set("UnityVersion", u); f.Set("Uni2VRVersion", Version); f.Save(); One(g.Key); }
            catch (IOException e) { Engine.Log("profile " + g.Key + ": " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profile " + g.Key + ": " + e.Message); }
        }
        static List<string> Bare(List<string> lines)
        {
            List<string> l = lines.ToList(); int a = l.IndexOf(From), b = l.IndexOf(To); if (a >= 0 && b > a) l.RemoveRange(a, b - a + 1);
            a = l.IndexOf(Head); if (a >= 0) { int n = 1; while (a + n < l.Count && n < 4 && (n == 1 ? l[a + n].StartsWith(";") : l[a + n].StartsWith(n == 2 ? "; Runs:" : "; Problems:"))) n++; l.RemoveRange(a, n); }
            return l;
        }

        // Settings hidden in the menu at the moment are written as well. Only the long lists of buttons, keys and hotkeys stay out until they are used.
        void Value(string key, string def)
        {
            if (o.Any(x => x.Key == key)) return; string v = own == null ? def : Cfg.S(key, def); if (maps && own != null && own(key) == null && (cond == null || !cond() || v == "" || v == "none")) return; o.Add(new KeyValuePair<string, string>(key, v));
        }
        protected override void Defaults(string label, string help, int set) { }
        protected override void Add(string t) { } protected override void Section(string t) { maps = false; }
        protected override void Note(string s) { } protected override void Full() { } protected override void Button(string label, string help) { } protected override void Stats() { }
        protected override void Choice(string label, string key, string def, string help, params string[] list) { Value(key, def); if (key == "Switcher") maps = true; }
        protected override void Slider(string label, string key, float def, float min, float max, float step, float mul, string unit, string help) { Value(key, def.ToString(CultureInfo.InvariantCulture)); }
        protected override void Pair(string label, string k1, string d1, string k2, string d2, string help, string[] o1, string[] o2) { Value(k1, d1); Value(k2, d2); }
        protected override void Effect(string label, string key, string help) { Value("KeepEffects", ""); }
    }
}
