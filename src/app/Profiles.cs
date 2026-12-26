using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GUVR.App
{
    // Where the profiles lie: games\<exe name>.ini, all side by side, the same files as on the website. The mod in the game knows nothing but the exe name, see guvr_profile in core.cpp.
    // From v1.30 to early v1.32 each one had a folder with the name of its game: those are still found and brought back.
    static class Profiles
    {
        public static string Dir { get { return Path.Combine(Engine.Root, "games"); } }

        static string[] Folders() { try { return Directory.GetDirectories(Dir); } catch (IOException) { return new string[0]; } }
        static string Loose(string key) { return Path.Combine(Dir, key + ".ini"); }
        // the newest file of that name, wherever it lies. guvr_profile follows the same order.
        static string Find(string key)
        {
            string best = null; DateTime at = DateTime.MinValue; foreach (string f in new[] { Loose(key) }.Concat(Folders().Select(d => Path.Combine(d, key + ".ini")))) if (File.Exists(f) && (best == null || File.GetLastWriteTimeUtc(f) > at)) { best = f; at = File.GetLastWriteTimeUtc(f); }
            return best;
        }
        public static string Of(string key) { return Find(key) ?? Loose(key); }
        public static Ini For(string key) { return Ini.Settings(Of(key)); }

        // ---- profiles of earlier versions, see Formats.cs ----
        // Everything on disk is brought to the format of this version, before that a copy goes to backup\profiles-<time>. A running game writes its file itself: later then.
        static readonly Dictionary<string, long> right = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase); static string kept;
        public static void Upgrade(string running)
        {
            foreach (string f in new[] { Path.Combine(Engine.Root, "settings.ini") }.Concat(All().Select(x => x.FullName))) try
            {
                if (!File.Exists(f)) continue; DateTime at = File.GetLastWriteTimeUtc(f); long was; if (right.TryGetValue(f, out was) && was == at.Ticks) continue;
                Ini i = Ini.Settings(f); if (!i.Old) { right[f] = at.Ticks; continue; }
                string key = Path.GetFileNameWithoutExtension(f); if (key == running || System.Diagnostics.Process.GetProcessesByName(key).Length > 0) continue;
                Copy(f); string tmp = f + ".tmp"; File.WriteAllLines(tmp, i.Lines); if (File.GetLastWriteTimeUtc(f) != at) { File.Delete(tmp); continue; }
                File.Replace(tmp, f, null); File.SetLastWriteTimeUtc(f, at); right[f] = at.Ticks; Engine.Log("profile: " + key + ".ini now has format " + Formats.Now);
            }
            catch (IOException e) { Engine.Log("profile format " + f + ": " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profile format " + f + ": " + e.Message); }
        }
        // one folder per start of the window, the first copy of a file stays
        static void Copy(string f)
        {
            if (!File.Exists(f)) return; if (kept == null) { kept = Path.Combine(Engine.Root, "backup", "profiles-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss")); Directory.CreateDirectory(Path.Combine(kept, "games")); string l = Path.Combine(Engine.Root, "library.ini"); if (File.Exists(l)) File.Copy(l, Path.Combine(kept, "library.ini"), true); }
            bool own = string.Equals(Path.GetDirectoryName(f), Engine.Root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); string to = Path.Combine(own ? kept : Path.Combine(kept, "games"), Path.GetFileName(f)); if (!File.Exists(to)) File.Copy(f, to);
        }
        public static void Keep(string f) { try { Copy(f); } catch (IOException e) { Engine.Log("backup: " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("backup: " + e.Message); } }

        // every profile once
        public static List<FileInfo> All()
        {
            Dictionary<string, FileInfo> l = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase); foreach (string d in new[] { Dir }.Concat(Folders())) try { foreach (FileInfo f in new DirectoryInfo(d).GetFiles("*.ini")) { string k = Path.GetFileNameWithoutExtension(f.Name); FileInfo o; if (k.Trim() == "") continue; /* a file without a name is no profile */ if (!l.TryGetValue(k, out o) || f.LastWriteTimeUtc > o.LastWriteTimeUtc) l[k] = f; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return l.Values.ToList();
        }
        // Brings profiles out of their folders. Where one lies loose already the newer one counts: a newer one from a folder takes the place, the other is kept as .ini.old. Folders are removed only when nothing else is in them.
        public static void Tidy()
        {
            foreach (string d in Folders()) try
            {
                foreach (string f in Directory.GetFiles(d, "*.ini"))
                {
                    string key = Path.GetFileNameWithoutExtension(f), to = Loose(key); if (key.Trim() == "") continue;
                    if (!File.Exists(to)) File.Move(f, to); else if (File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(to)) File.Replace(f, to, to + ".old"); else continue;
                    Engine.Log("profile: " + f.Substring(Dir.Length + 1) + " -> " + key + ".ini");
                }
                Drop(d);
            }
            catch (IOException e) { Engine.Log("profiles: " + e.Message); } catch (UnauthorizedAccessException e) { Engine.Log("profiles: " + e.Message); }   // stays where it is and is found there as well
        }
        static void Drop(string folder) { try { if (Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder); } catch (Exception) { } }
        public static void Delete(string key) { for (string f; (f = Find(key)) != null; ) { File.Delete(f); string d = Path.GetDirectoryName(f); if (!string.Equals(d, Dir, StringComparison.OrdinalIgnoreCase)) Drop(d); } }
        // Is the file a profile (Mingo wrote no head line, but always the game), and of which version? null: not a profile
        public static string VersionOf(string file)
        {
            try { if (new FileInfo(file).Length > 65536) return null; Ini f = new Ini(file); return f.Get("GameTitle") == null && f.Get("GameExe") == null && !File.ReadAllLines(file).Any(x => x.Trim() == ProfileText.Head) ? null : f.Get("Uni2VRVersion") ?? ""; }
            catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
        }
        // made by a later version than this one: it may hold settings that are not known here
        public static bool Newer(string file, string version) { return Options.Newer(version) || Formats.Of(File.ReadAllLines(file).ToList()) > Formats.Now; }
        // where an imported file belongs: over the one that is there, else beside the others
        public static string Import(string file) { return Of(Path.GetFileNameWithoutExtension(file)); }
    }
}
