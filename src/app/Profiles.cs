using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GUVR.App
{
    // Where the profiles lie: games\<name of the game>\<exe name>.ini. The exe name stays the file name (the mod in the game knows nothing else, see guvr_profile in core.cpp), the folder is for people:
    // "Squad22.ini" says little, "Meridian - Squad 22" is found at once. The folder is only looked through, never taken for granted: whoever renames one does no harm.
    static class Profiles
    {
        public static string Dir { get { return Path.Combine(Engine.Root, "games"); } }

        // A game's title as a folder name. Windows forbids some characters, dots and blanks at the end and a few names of old devices.
        public static string Safe(string title, string key)
        {
            string r = Clean(title); if (r == "") r = Clean(key); return r == "" ? "Game" : r;
        }
        static string Clean(string s)
        {
            StringBuilder b = new StringBuilder(); foreach (char c in (s ?? "").Normalize(NormalizationForm.FormC))
            {
                if (c == ':' || c == '/' || c == '\\' || c == '|') { while (b.Length > 0 && b[b.Length - 1] == ' ') b.Length--; b.Append(b.Length > 0 ? " - " : ""); }
                else if (c == '"') b.Append('\''); else if (c == '™' || c == '®' || c == '©') { } else if (c < ' ' || c == 127 || c == '\u200b' || c == '\ufeff' || "<>?*".IndexOf(c) >= 0) b.Append(' '); else b.Append(c);
            }
            string t = string.Join(" ", b.ToString().Split(new[] { ' ', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries)); if (t.Length > 80) { int n = 80; if (char.IsHighSurrogate(t[n - 1])) n--; t = t.Substring(0, n); }
            t = t.TrimEnd('.', ' ', '-').TrimStart(' ', '-'); string dev = t.Split('.')[0].TrimEnd().ToUpperInvariant(); if (dev == "CON" || dev == "PRN" || dev == "AUX" || dev == "NUL" || dev.Length == 4 && (dev.StartsWith("COM") || dev.StartsWith("LPT")) && char.IsDigit(dev[3])) t = "_" + t; return t;
        }

        static string[] Folders() { try { return Directory.GetDirectories(Dir); } catch (IOException) { return new string[0]; } }
        // the newest file of that name in one of the folders, else one that still lies loose (from before v1.30, or put there by hand). guvr_profile follows the same order.
        static string Find(string key)
        {
            string best = null; DateTime at = DateTime.MinValue; foreach (string d in Folders()) { string f = Path.Combine(d, key + ".ini"); if (File.Exists(f) && (best == null || File.GetLastWriteTimeUtc(f) > at)) { best = f; at = File.GetLastWriteTimeUtc(f); } }
            if (best == null) { string f = Path.Combine(Dir, key + ".ini"); if (File.Exists(f)) best = f; } return best;
        }
        static string Home(string title, string key) { return Path.Combine(Dir, Safe(title, key), key + ".ini"); }
        public static string Of(string key) { return Find(key) ?? Home(null, key); }
        public static Ini For(string key) { return new Ini(Of(key)); }

        // every profile once
        public static List<FileInfo> All()
        {
            Dictionary<string, FileInfo> l = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase); foreach (string d in Folders().Concat(new[] { Dir })) try { foreach (FileInfo f in new DirectoryInfo(d).GetFiles("*.ini")) { string k = Path.GetFileNameWithoutExtension(f.Name); FileInfo o; if (k.Trim() == "") continue; /* a file without a name is no profile */ if (!l.TryGetValue(k, out o) || d != Dir && f.LastWriteTimeUtc > o.LastWriteTimeUtc) l[k] = f; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return l.Values.ToList();
        }
        // Brings loose profiles into their folders, also one whose title has only now become known. A folder the player named stays as it is.
        public static void Tidy() { try { foreach (string f in Directory.GetFiles(Dir, "*.ini")) Place(Path.GetFileNameWithoutExtension(f), null); } catch (Exception e) { Engine.Log("profiles: " + e.Message); } }
        public static void Place(string key, string oldTitle)
        {
            string at = Find(key); if (at == null || key.Trim() == "") return; string was = Path.GetDirectoryName(at), to = Home(new Ini(at).Get("GameTitle"), key), dir = Path.GetDirectoryName(to); if (Same(was, dir)) return;
            if (!Same(was, Dir) && !Same(was, Path.GetDirectoryName(Home(null, key))) && (oldTitle == null || !Same(was, Path.GetDirectoryName(Home(oldTitle, key))))) return;
            try { if (File.Exists(to)) return; Directory.CreateDirectory(dir); File.Move(at, to); Engine.Log("profile: " + at.Substring(Dir.Length + 1) + " -> " + to.Substring(Dir.Length + 1)); Drop(was); } catch (Exception e) { Engine.Log("profile " + key + ": " + e.Message); }   // stays where it is and is found there as well
        }
        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static void Drop(string folder) { try { if (!Same(folder, Dir) && Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder); } catch (Exception) { } }
        public static void Delete(string key) { for (string f; (f = Find(key)) != null; ) { File.Delete(f); Drop(Path.GetDirectoryName(f)); } }
        // where an imported file belongs: over the one that is there, else into the folder of its game
        public static string Import(string file) { string key = Path.GetFileNameWithoutExtension(file); return Find(key) ?? Home(new Ini(file).Get("GameTitle"), key); }
    }
}
