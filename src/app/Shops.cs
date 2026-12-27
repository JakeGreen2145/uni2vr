using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GUVR.App
{
    // A profile belongs to a game, not to a shop. Its file is named after the exe, and that name, the path and the ids differ between Steam, Epic, GOG, Game Pass and a plain folder.
    // So a profile from elsewhere is recognized by the names of the game and moved to the exe that lies on this PC.
    static class Shops
    {
        // what is only true on the PC the profile comes from
        static readonly string[] local = { "GameExe", "StoreApp", "SteamAppId", "AutoAttach" };
        public static bool InSteam(string exe) { return Regex.IsMatch(exe ?? "", @"\\steamapps\\common\\", RegexOptions.IgnoreCase); }

        // ---- names ----
        static readonly HashSet<string> dull = new HashSet<string> { "game", "main", "app", "start", "play", "client", "windows", "win64", "win32", "build", "builds", "launcher", "player", "content", "bin", "x64", "x86", "release", "unity", "unityplayer", "newunityproject", "mygame", "project", "template", "test", "demo", "games", "common" };
        static string Plain(string s) { return new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()); }
        // letters and digits only, also without what a browser or a shop hangs on: "AER (1)", "SuperliminalSteam", "Game_x64"
        public static HashSet<string> Names(params string[] from)
        {
            HashSet<string> r = new HashSet<string>(); foreach (string s in from)
            {
                if (string.IsNullOrWhiteSpace(s)) continue; string t = Regex.Replace(s.Trim(), @"\s*\(\d{1,2}\)$", ""), p = Plain(t); Action<string> put = x => { if (x.Length > 2 && !dull.Contains(x)) r.Add(x); }; put(p);
                for (string b = p; ; p = b) { b = Regex.Replace(p, "(steam(version|release|build)?|epic(games)?|egs|gog|xbox|gamepass|winstore|msstore|uwp|win(dows)?(64|32)|x64|x86|shipping)$", ""); if (b == p || b.Length < 4) break; put(b); }
            }
            return r;
        }
        // Unity notes the maker and the name of the game beside its data, the same in every shop
        static string Product(string exe)
        {
            try
            {
                string dir = Path.GetDirectoryName(exe), data = Path.Combine(dir, Path.GetFileNameWithoutExtension(exe) + "_Data"); if (!Directory.Exists(data)) data = Path.Combine(dir, "Data");
                string f = Path.Combine(data, "app.info"); return File.Exists(f) ? File.ReadAllLines(f).Skip(1).FirstOrDefault() : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }
        static HashSet<string> Names(Game g) { return Names(Path.GetFileNameWithoutExtension(g.Exe), g.Name, Product(g.Exe), Path.GetFileName(Path.GetDirectoryName(g.Exe)), g.Key); }
        static HashSet<string> Names(string key, Ini f) { return Names(key, f.Get("GameTitle")); }
        // 0: another game. Two different Steam numbers are two different games, whatever they are called.
        static int Score(HashSet<string> a, string appA, HashSet<string> b, string appB)
        {
            if (!string.IsNullOrEmpty(appA) && !string.IsNullOrEmpty(appB)) return appA == appB ? 10000 : 0; return a.Overlaps(b) ? 100 * a.Intersect(b).Count() + Math.Min(99, a.Intersect(b).Max(x => x.Length)) : 0;
        }

        // ---- profiles ----
        // its game is on this PC, as far as the profile knows
        static bool Bound(Ini f) { string exe = f.Get("GameExe"); return !string.IsNullOrEmpty(exe) && (File.Exists(exe) || !string.IsNullOrEmpty(f.Get("StoreApp")) && Store.Is(exe) && Directory.Exists(Path.GetDirectoryName(exe))); }
        // the profile from elsewhere that is meant for this game, null if there is none
        public static string For(Game g)
        {
            HashSet<string> n = Names(g); string best = null; int most = 0; foreach (FileInfo x in Profiles.All().OrderByDescending(x => x.LastWriteTimeUtc)) try
            {
                string k = Path.GetFileNameWithoutExtension(x.Name); if (k.Equals(g.Key, StringComparison.OrdinalIgnoreCase)) continue; Ini f = new Ini(x.FullName); if (Bound(f)) continue; int s = Score(Names(k, f), f.Get("SteamAppId"), n, g.AppId); if (s > most) { most = s; best = k; }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return best;
        }
        // where an imported file belongs: to the profile of the same game, whatever that one is called here, else under its own name
        public static string Target(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file), bare = Regex.Replace(name, @"\s*\(\d{1,2}\)$", ""); if (bare == "") bare = name; if (File.Exists(Profiles.Of(bare))) return bare; if (File.Exists(Profiles.Of(name))) return name;
            Ini i = new Ini(file); HashSet<string> n = Names(bare, i); string best = null; int most = 0; foreach (FileInfo x in Profiles.All())
            {
                string k = Path.GetFileNameWithoutExtension(x.Name); Ini f = new Ini(x.FullName); if (!Bound(f)) continue; HashSet<string> own = Names(k, f); own.UnionWith(Names(Product(f.Get("GameExe")))); int s = Score(n, i.Get("SteamAppId"), own, f.Get("SteamAppId")); if (s > most) { most = s; best = k; }
            }
            return best ?? bare;
        }
        // The settings of a file under the name of a game here. What belongs to this PC comes from the profile that was there; without one the Steam number stays, as a hint which game is meant.
        public static void Take(string file, string key)
        {
            Ini from = new Ini(file), own = File.Exists(Profiles.Of(key)) ? new Ini(Profiles.Of(key)) : null; List<string> l = from.Lines.ToList(); bool bound = own != null && Bound(own);
            Func<string, string, bool> isKey = (line, k) => line.TrimStart().StartsWith(k + "=", StringComparison.OrdinalIgnoreCase);
            foreach (string k in local) { if (k == "SteamAppId" && !bound) continue; l.RemoveAll(x => isKey(x, k)); string v = own == null ? null : own.Get(k); if (v != null) l.Add(k + "=" + v); }
            if (bound && own.Get("GameTitle") != null) { l.RemoveAll(x => isKey(x, "GameTitle")); l.Add("GameTitle=" + own.Get("GameTitle")); }
            string to = Profiles.Of(key), tmp = to + ".tmp"; if (own != null) Profiles.Keep(to); Directory.CreateDirectory(Path.GetDirectoryName(to)); File.WriteAllLines(tmp, l); if (File.Exists(to)) File.Replace(tmp, to, null); else File.Move(tmp, to); File.SetLastWriteTime(to, DateTime.Now);
        }
        // the profile moves to the game it is meant for
        public static void Move(string key, Game g)
        {
            if (key.Equals(g.Key, StringComparison.OrdinalIgnoreCase)) return; string f = Profiles.Of(key); Take(f, g.Key); Profiles.Keep(f); Profiles.Delete(key); Library.Move(key, g.Key); Engine.Log("profile: " + key + ".ini belongs to " + g.Exe + ", now " + g.Key + ".ini");
        }
        // for others: without the path (it may hold the name of the player) and the Store id of this PC
        public static string[] Share(string file) { return new Ini(file).Lines.Where(x => !Regex.IsMatch(x, @"^\s*(GameExe|StoreApp)=", RegexOptions.IgnoreCase)).ToArray(); }

        // ---- installed games ----
        // the game of a profile, wherever it was installed
        public static Game Find(string key)
        {
            Ini f = Ini.For(key); HashSet<string> n = Names(key, f); string app = f.Get("SteamAppId"); List<Game> all = new List<Game>(); HashSet<string> had = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Func<IEnumerable<Game>> shop in new Func<IEnumerable<Game>>[] { () => Game.OfSteam(app), EpicGames, Gog, Xbox, Itch, Listed, () => Game.Scan(new string[0]) })
            {
                List<Game> l = new List<Game>(); try { foreach (Game g in shop()) if (had.Add(g.Exe)) l.Add(g); } catch (Exception e) { Engine.Log("installed games: " + e.GetType().Name + ", " + e.Message); }
                Game same = l.FirstOrDefault(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase)); if (same != null) return same; all.AddRange(l); if (l.Count == 1 && app != null && l[0].AppId == app) return l[0];
            }
            Game best = null; int most = 0; foreach (Game g in all) { int s = Score(n, app, Names(g), g.AppId); if (s > most) { most = s; best = g; } } return best;
        }
        static IEnumerable<Game> In(string dir, string name, int depth = 3)
        {
            if (string.IsNullOrWhiteSpace(dir)) yield break; dir = dir.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\'); if (dir.Length < 4 || !Directory.Exists(dir)) yield break;
            List<Game> l = Game.FindExes(dir, depth).Select(e => Game.FromExe(e)).Where(g => g != null).ToList(); foreach (Game g in l) { if (l.Count == 1 && !string.IsNullOrWhiteSpace(name)) g.Name = name; yield return g; }
        }
        static IEnumerable<Game> EpicGames() { foreach (string[] x in Epic.Installed()) foreach (Game g in In(x[0], x[1])) yield return g; }
        static IEnumerable<Game> Gog() { foreach (RegistryKey k in Keys(RegistryHive.LocalMachine, @"SOFTWARE\GOG.com\Games")) foreach (Game g in In(k.GetValue("path") as string, k.GetValue("gameName") as string)) yield return g; }
        static IEnumerable<Game> Itch() { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"itch\apps"); return Directory.Exists(d) ? Directory.GetDirectories(d).SelectMany(x => In(x, null)) : new Game[0]; }
        // XboxGames on every drive, or the folder the player chose for it (noted in .GamingRoot)
        static IEnumerable<Game> Xbox()
        {
            foreach (DriveInfo d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Fixed && d.IsReady)
            {
                List<string> roots = new List<string> { "XboxGames" }; string note = Path.Combine(d.Name, ".GamingRoot"); try { if (File.Exists(note)) { byte[] b = File.ReadAllBytes(note); if (b.Length > 8) roots.AddRange(Encoding.Unicode.GetString(b, 8, (b.Length - 8) & ~1).Split('\0').Where(x => x.Trim() != "" && x.IndexOfAny(Path.GetInvalidPathChars()) < 0)); } } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                foreach (string r in roots.Distinct(StringComparer.OrdinalIgnoreCase)) { string p = Path.Combine(d.Name, r.TrimStart('\\')); string[] subs; try { subs = Directory.Exists(p) ? Directory.GetDirectories(p) : new string[0]; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { continue; } foreach (string x in subs) foreach (Game g in In(x, null)) { g.StoreApp = Store.IdOf(Path.GetDirectoryName(g.Exe), g.Exe); yield return g; } }
            }
        }
        // the list of installed programs in Windows: other launchers (EA, Ubisoft, Amazon...) and games with an installer of their own
        static IEnumerable<Game> Listed()
        {
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); foreach (RegistryHive h in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser }) foreach (RegistryKey k in Keys(h, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
            {
                string at = k.GetValue("InstallLocation") as string; if (string.IsNullOrWhiteSpace(at) || at.Trim('"').StartsWith(win, StringComparison.OrdinalIgnoreCase) || InSteam(at)) continue; foreach (Game g in In(at, k.GetValue("DisplayName") as string, 2)) yield return g;
            }
        }
        static IEnumerable<RegistryKey> Keys(RegistryHive hive, string path)
        {
            foreach (RegistryView v in new[] { RegistryView.Registry64, RegistryView.Registry32 }) using (RegistryKey b = RegistryKey.OpenBaseKey(hive, v)) using (RegistryKey r = b.OpenSubKey(path)) if (r != null) foreach (string n in r.GetSubKeyNames()) { RegistryKey k = null; try { k = r.OpenSubKey(n); } catch (System.Security.SecurityException) { } if (k != null) using (k) yield return k; }
        }
        // Windows' short form of a publisher, part of every Store id
        public static string Publisher(string s)
        {
            byte[] h; using (SHA256 a = SHA256.Create()) h = a.ComputeHash(Encoding.Unicode.GetBytes(s)); StringBuilder r = new StringBuilder(); int bits = 0, n = 0;
            for (int i = 0; i < 65; i++) { int bit = i < 64 ? h[i / 8] >> (7 - i % 8) & 1 : 0; bits = bits << 1 | bit; if (++n == 5) { r.Append("0123456789abcdefghjkmnpqrstvwxyz"[bits]); bits = n = 0; } } return r.ToString();
        }
    }
}
