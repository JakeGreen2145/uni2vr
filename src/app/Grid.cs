// The profile list: favorite star, game, what does not work in VR yet (diagnosis), last change. A click on a column head sorts by it.
// Favorites and diagnoses live in library.ini, so marking a game does not count as a change of its profile.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GUVR.App
{
    class Entry { public string Key, Title, File; public bool Fav, Running; public List<string> Issues = new List<string>(); public int Runs; public DateTime Changed; }

    static class Library
    {
        static Ini Ini { get { return new Ini(Path.Combine(Engine.Root, "library.ini")); } }
        public static bool Fav(string k) { return Ini.Get(k + ".Favorite") == "1"; }
        public static List<string> Issues(string k) { return (Ini.Get(k + ".Issues") ?? "").Split(',').Select(x => x.Trim()).Where(x => x != "" && x != Diagnosis.Old).ToList(); }
        public static int Runs(string k) { Ini f = Ini; return Diagnosis.Step(f.Get(k + ".Runs"), f.Get(k + ".Issues")); }
        public static void Save(Entry x) { Ini f = Ini; f.Set(x.Key + ".Runs", x.Runs == 0 ? null : x.Runs.ToString()); f.Set(x.Key + ".Issues", x.Issues.Count == 0 ? null : string.Join(",", x.Issues)); f.Set(x.Key + ".RatedVersion", x.Runs == 0 ? null : Options.Version); f.Save(); }   // a rating belongs to the version it was given with
        public static Color Tint(int runs) { return Color.FromArgb(unchecked((int)Diagnosis.Colors[runs - 1])); }
        public static string Name(string id) { string s = Diagnosis.Known.FirstOrDefault(x => x.StartsWith(id + "|")); return s == null ? id : Lang.T(s.Split('|')[1]); }
        // favorite and rating go along when a profile gets the name of the game on this PC
        public static void Move(string from, string to) { Ini f = Ini; bool any = false; foreach (string w in new[] { "Favorite", "Runs", "Issues", "RatedVersion", "Playable" }) { string v = f.Get(from + "." + w); if (v == null) continue; if (f.Get(to + "." + w) == null) f.Set(to + "." + w, v); f.Set(from + "." + w, null); any = true; } if (any) f.Save(); }
        public static void Set(string k, string what, string v) { Ini f = Ini; f.Set(k + "." + what, v); f.Save(); }
    }

    class Grid : Control
    {
        public readonly List<Entry> Rows = new List<Entry>(); public string AllGames = "All Games (Default)"; public string[] Heads = { "", "Game", "Diagnosis", "Modified" };
        string tipNow, tipShown; public event Action Picked, Started; public event Action<string[]> Dropped;
        int sort = 3, hover = -1, hoverCol = -1, sizing = -1; bool desc = true, favs; float scroll, k = 1, playW = 96, timeW = 128, sizeFrom, sizeAt; Entry chosen; bool bar; float barAt;
        public Grid() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); AllowDrop = true; string s = Ini.Global.Get("ProfileSort") ?? "3d"; int n; if (int.TryParse(s.Substring(0, 1), out n)) sort = n; desc = s.Length < 2 || s[1] == 'd'; favs = sort == 0 || s.EndsWith("*"); if (sort == 0) { sort = 3; desc = true; } string[] w = (Ini.Global.Get("ProfileCols") ?? "").Split(','); float a, b; if (w.Length == 2 && float.TryParse(w[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out a) && float.TryParse(w[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out b)) { playW = a; timeW = b; } }
        float HeadH { get { return 28 * k; } } float RowH { get { return 30 * k; } } float StarW { get { return 34 * k; } } float PlayW { get { return playW * k; } } float TimeW { get { return timeW * k; } }
        float Room { get { return Math.Max(0, (Shown().Count) * RowH - (Height - HeadH)); } }
        public string Selected { get { return chosen == null ? null : chosen.Key; } }

        // the default row first, then the profiles in the chosen order
        List<Entry> Shown()
        {
            IEnumerable<Entry> p = Rows.Where(r => r.Key != null);
            if (filter != "") p = p.Where(r => r.Title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 || (r.File ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
            Func<Entry, IComparable> by = sort == 1 ? (Func<Entry, IComparable>)(r => r.Title.ToLowerInvariant()) : sort == 2 ? (Func<Entry, IComparable>)(r => r.Runs == 0 && r.Issues.Count == 0 ? -1000 : r.Runs * 100 - r.Issues.Count) : r => r.Changed;
            p = desc ? p.OrderByDescending(by).ThenBy(r => r.Title) : p.OrderBy(by).ThenBy(r => r.Title); if (favs) p = p.OrderByDescending(r => r.Fav); /* keeps the order within both groups */ return Rows.Where(r => r.Key == null).Concat(p).ToList();
        }
        // only the profiles whose name or ini file contains this text; the default row always stays
        string filter = "";
        public void Filter(string s) { filter = (s ?? "").Trim(); scroll = 0; if (chosen != null) Visible_(chosen); Invalidate(); }
        public void Pick(string key) { chosen = Rows.FirstOrDefault(r => r.Key == key) ?? Rows.FirstOrDefault(r => r.Key == null); Visible_(chosen); Invalidate(); }
        void Visible_(Entry e) { int n = Shown().IndexOf(e); if (n < 0) return; float y = n * RowH, room = Height - HeadH; if (y < scroll) scroll = y; else if (y + RowH > scroll + room) scroll = y + RowH - room; }

        // columns: star, game, diagnosis, changed
        RectangleF Col(int c, float y, float h) { float w = Width - 10 * k; return c == 0 ? new RectangleF(0, y, StarW, h) : c == 1 ? new RectangleF(StarW, y, w - StarW - PlayW - TimeW, h) : c == 2 ? new RectangleF(w - PlayW - TimeW, y, PlayW, h) : new RectangleF(w - TimeW, y, TimeW, h); }
        RectangleF PlayBox(float y) { RectangleF c = Col(2, y, RowH); float w = Math.Min(c.Width - 16 * k, 96 * k); return new RectangleF(c.X + 8 * k, y + 5 * k, w, RowH - 10 * k); }
        // the edges between the columns can be dragged: 1 = game | diagnosis, 2 = diagnosis | changed
        int EdgeAt(int x, int y) { if (y >= HeadH) return -1; for (int c = 2; c <= 3; c++) if (Math.Abs(x - Col(c, 0, 1).X) <= 5 * k) return c - 1; return -1; }

        protected override void OnPaint(PaintEventArgs e)
        {
            k = Theme.Scale(this); Graphics g = e.Graphics; g.Clear(Theme.Surface); Font small = new Font(Font.FontFamily, Font.Size * .85f), bold = new Font(Font.FontFamily, Font.Size * .85f, FontStyle.Bold), star = new Font(Font.FontFamily, Font.Size * 1.45f);
            tipNow = null; List<Entry> list = Shown(); g.SetClip(new RectangleF(0, HeadH, Width, Height - HeadH));
            for (int n = 0; n < list.Count; n++)
            {
                Entry r = list[n]; float y = HeadH + n * RowH - scroll; if (y + RowH < HeadH || y > Height) continue; bool sel = r == chosen, hov = n == hover;
                if (sel || hov) Theme.Fill(g, new RectangleF(4 * k, y + 2 * k, Width - 18 * k, RowH - 4 * k), sel ? Theme.Mix(Theme.Surface, Theme.Accent, Theme.Light ? .14f : .22f) : Theme.Hover, 5 * k);
                if (sel) Theme.Fill(g, new RectangleF(4 * k, y + 8 * k, 3 * k, RowH - 16 * k), Theme.Accent, 1.5f * k);
                if (r.Key == null) { Theme.Text(g, r.Title, Font, Col(1, y, RowH), Theme.Dim, Theme.Left); continue; }
                Theme.Text(g, r.Fav ? "★" : "☆", star, Col(0, y, RowH), r.Fav ? Color.FromArgb(232, 178, 40) : hov && hoverCol == 0 ? Theme.Fg : Theme.Dim, Theme.Center);
                RectangleF c1 = Col(1, y, RowH); Size tw = TextRenderer.MeasureText(g, r.Title, Font); float tx = Math.Min(tw.Width, c1.Width * .7f);
                Theme.Text(g, r.Title, Font, new RectangleF(c1.X, y, tx + 4, RowH), r.Running ? Theme.Accent2 : Theme.Fg, Theme.Left); if (hov) tipNow = r.Title + "  (" + r.File + ")"; Theme.Text(g, "(" + r.File + ")" + (r.Running ? "  · " + Lang.T("running") : ""), small, new RectangleF(c1.X + tx + 8 * k, y, c1.Width - tx - 10 * k, RowH), Theme.Dim, Theme.Left);
                RectangleF pb = PlayBox(y); bool ph = hov && hoverCol == 2; int bad = r.Issues.Count; Color tint = r.Runs > 0 ? Library.Tint(r.Runs) : Theme.Line; Theme.Fill(g, pb, r.Runs > 0 ? Theme.Mix(Theme.Raised, tint, ph ? .7f : .5f) : ph ? Theme.Hover : bad > 0 ? Theme.Mix(Theme.Raised, Theme.Warn, .3f) : Theme.Raised, 4 * k); if (ph && bad > 0) tipNow = (r.Runs > 0 ? Lang.T(Diagnosis.Runs[r.Runs - 1]) + "\n" : "") + string.Join("\n", r.Issues.Select(Library.Name));
                Theme.Stroke(g, pb, r.Runs > 0 ? tint : ph ? Theme.Accent : Theme.Line, 4 * k); Theme.Text(g, r.Runs > 0 ? Lang.T(Diagnosis.Runs[r.Runs - 1]) + (bad > 0 ? "  (" + bad + ")" : "") : bad == 0 ? "–" : bad == 1 ? Lang.T("1 problem") : Lang.F("{0} problems", bad), small, pb, r.Runs + bad > 0 ? Theme.Fg : Theme.Dim, Theme.Center);
                Theme.Text(g, r.Changed.ToString("g"), small, Col(3, y, RowH), Theme.Dim, Theme.Left);
            }
            if (hover == -2 && hoverCol == 0) tipNow = Lang.T("Favorites on top"); if (tipNow != tipShown) { tipShown = tipNow; Theme.Tip.SetToolTip(this, tipNow); }
            g.ResetClip(); using (Brush b = new SolidBrush(Theme.Surface)) g.FillRectangle(b, 0, 0, Width, HeadH); using (Pen p = new Pen(Theme.Line)) g.DrawLine(p, 8 * k, HeadH - 1, Width - 8 * k, HeadH - 1);
            for (int c = 0; c < 4; c++) { RectangleF h = Col(c, 0, HeadH); string t = c == 0 ? favs ? "★" : "☆" : Lang.T(Heads[c]); if (c == sort) t += desc ? "  ▾" : "  ▴"; bool hh = hover == -2 && hoverCol == c; Theme.Text(g, t, c == 0 ? star : bold, c == 2 ? new RectangleF(h.X + 12 * k, 0, h.Width, HeadH) : h, c == 0 && favs ? Color.FromArgb(232, 178, 40) : c == sort || hh ? Theme.Fg : Theme.Dim, c == 0 ? Theme.Center : Theme.Left); }
            if (Room > 0) { float all = Height - HeadH, h = Math.Max(24 * k, all * all / (all + Room)), y = HeadH + scroll / Room * (all - h); Theme.Fill(g, new RectangleF(Width - 9 * k, y, 5 * k, h), bar ? Theme.Accent : Theme.Track, 2.5f * k); }
            small.Dispose(); bold.Dispose(); star.Dispose();
        }

        int RowAt(int y) { if (y < HeadH) return -2; int n = (int)((y - HeadH + scroll) / RowH); return n < Shown().Count ? n : -1; }
        int ColAt(int x) { for (int c = 0; c < 4; c++) { RectangleF r = Col(c, 0, 1); if (x >= r.X && x < r.Right) return c; } return -1; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (sizing > 0) { float d = (sizeFrom - e.X) / k; if (sizing == 1) playW = Math.Max(60, Math.Min(400, sizeAt + d)); else timeW = Math.Max(70, Math.Min(400, sizeAt + d)); Invalidate(); return; }
            if (EdgeAt(e.X, e.Y) > 0) { Cursor = Cursors.VSplit; return; }
            if (bar) { float all = Height - HeadH, h = Math.Max(24 * k, all * all / (all + Room)); scroll = Math.Max(0, Math.Min(Room, (e.Y - HeadH - barAt) / Math.Max(1, all - h) * Room)); Invalidate(); return; }
            int r = RowAt(e.Y), c = ColAt(e.X); if (r != hover || c != hoverCol) { hover = r; hoverCol = c; Invalidate(); }
            List<Entry> l = Shown(); bool hand = r == -2 || (r >= 0 && l[r].Key != null && (c == 0 || c == 2 && PlayBox(HeadH + r * RowH - scroll).Contains(e.Location))); Cursor = hand ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = hoverCol = -1; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Focus(); if (e.Button != MouseButtons.Left) return;
            if (e.X > Width - 12 * k && Room > 0 && e.Y > HeadH) { float all = Height - HeadH, h = Math.Max(24 * k, all * all / (all + Room)), y = HeadH + scroll / Room * (all - h); barAt = e.Y >= y && e.Y <= y + h ? e.Y - y : h / 2; bar = true; return; }
            int edge = EdgeAt(e.X, e.Y); if (edge > 0) { sizing = edge; sizeFrom = e.X; sizeAt = edge == 1 ? playW : timeW; return; }
            int r = RowAt(e.Y), c = ColAt(e.X); if (r == -2) { if (c < 0) return; if (c == 0) favs = !favs; else if (sort == c) desc = !desc; else { sort = c; desc = c != 1; } Ini f = Ini.Global; f.Set("ProfileSort", sort + (desc ? "d" : "a") + (favs ? "*" : "")); f.Save(); Invalidate(); return; }
            if (r < 0) return; Entry x = Shown()[r];
            if (x.Key != null && c == 0) { x.Fav = !x.Fav; Library.Set(x.Key, "Favorite", x.Fav ? "1" : null); Invalidate(); return; }
            float y0 = HeadH + r * RowH - scroll; if (x.Key != null && c == 2 && PlayBox(y0).Contains(e.Location)) { if (chosen != x) { chosen = x; Picked?.Invoke(); } Diagnose(x, PlayBox(y0)); return; }
            if (chosen != x) { chosen = x; Invalidate(); Picked?.Invoke(); }
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); bar = false; if (sizing > 0) { sizing = -1; Ini f = Ini.Global; f.Set("ProfileCols", playW.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + timeW.ToString(System.Globalization.CultureInfo.InvariantCulture)); f.Save(); } }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); int r = RowAt(e.Y), c = ColAt(e.X); if (r >= 0 && c != 0 && c != 2 && Shown()[r].Key != null) Started?.Invoke(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); scroll = Math.Max(0, Math.Min(Room, scroll - e.Delta * RowH * 3 / 120)); Invalidate(); }
        protected override bool IsInputKey(Keys key) { return key == Keys.Up || key == Keys.Down || base.IsInputKey(key); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e); List<Entry> l = Shown(); int n = l.IndexOf(chosen); if (e.KeyCode == Keys.Enter && chosen != null && chosen.Key != null) { Started?.Invoke(); return; }
            if (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down) return; n = Math.Max(0, Math.Min(l.Count - 1, n + (e.KeyCode == Keys.Up ? -1 : 1))); if (n < l.Count && l[n] != chosen) { chosen = l[n]; Visible_(chosen); Invalidate(); Picked?.Invoke(); }
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); scroll = Math.Max(0, Math.Min(Room, scroll)); }
        // profiles dropped from the Explorer are imported
        protected override void OnDragEnter(DragEventArgs e) { base.OnDragEnter(e); string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; e.Effect = f != null && Inis(f).Length > 0 ? DragDropEffects.Copy : DragDropEffects.None; }
        protected override void OnDragDrop(DragEventArgs e) { base.OnDragDrop(e); string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) Dropped?.Invoke(Inis(f)); }
        // files, or the folder of a game with its profile in it
        static string[] Inis(string[] f) { try { return f.SelectMany(x => Directory.Exists(x) ? Directory.GetFiles(x, "*.ini") : new[] { x }).Where(x => x.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)).ToArray(); } catch (Exception) { return new string[0]; } }

        // what does not work: a small box with one tick per known problem, it stays open until the player clicks elsewhere or on its button again
        string shutFor; int shutAt;   // the click on the button closes the box first and only then arrives here
        void Diagnose(Entry x, RectangleF at)
        {
            if (shutFor == x.Key && Environment.TickCount - shutAt < 250) { shutFor = null; return; }
            Ticks d = new Ticks(x) { Font = Font }; d.Fit(); ToolStripControlHost host = new ToolStripControlHost(d) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = d.Size };
            ToolStripDropDown pop = new ToolStripDropDown { Padding = Padding.Empty, Margin = Padding.Empty, BackColor = Theme.Surface, DropShadowEnabled = true }; pop.Items.Add(host);
            d.Changed += () => { Library.Save(x); Entry shown = Rows.FirstOrDefault(r => r.Key == x.Key); if (shown != null) { shown.Runs = x.Runs; shown.Issues = x.Issues; } Invalidate(); }; pop.Closed += (s, e) => { shutFor = x.Key; shutAt = Environment.TickCount; BeginInvoke((Action)pop.Dispose); };
            pop.Show(this, new Point((int)at.X, (int)at.Bottom + 2), ToolStripDropDownDirection.BelowRight);
        }
        class Ticks : Control
        {
            readonly Entry x; int over = -1; public event Action Changed;
            public Ticks(Entry e) { x = e; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); Cursor = Cursors.Hand; }
            float K { get { return Theme.Scale(this); } } readonly List<RectangleF> at = new List<RectangleF>(), step = new List<RectangleF>();   // one place for every line of Known, one for each of the five steps
            static string Id(int n) { return Diagnosis.Known[n].Split('|')[0]; } static bool Head(int n) { return Diagnosis.Known[n][0] == '#'; } static string Label(int n) { return Lang.T(Diagnosis.Known[n].Split('|')[1]); }
            public void Fit()
            {
                float k = K, row = 27 * k, head = 30 * k, first = 74 * k; float[] y = { first, first }, wide = { 0, 0 }; int col = 0; at.Clear(); step.Clear();
                for (int n = 0; n < Diagnosis.Known.Length; n++) { if (Head(n)) col = Id(n) == "#2" ? 1 : 0; wide[col] = Math.Max(wide[col], TextRenderer.MeasureText(Label(n), Font).Width + 56 * k); }
                // all five as wide as the longest name needs
                float gap = 6 * k, one = 0; foreach (string s in Diagnosis.Runs) one = Math.Max(one, TextRenderer.MeasureText(Lang.T(s), Font).Width + 20 * k); float need = 5 * one + 4 * gap + 24 * k; if (need > wide[0] + wide[1]) wide[1] = need - wide[0]; one = (wide[0] + wide[1] - 24 * k - 4 * gap) / 5;
                for (int n = 0; n < 5; n++) step.Add(new RectangleF(12 * k + n * (one + gap), 34 * k, one, 30 * k));
                for (int n = 0; n < Diagnosis.Known.Length; n++)
                {
                    if (Head(n)) col = Id(n) == "#2" ? 1 : 0; float h = Head(n) ? head : row; at.Add(new RectangleF(col == 0 ? 0 : wide[0], y[col], wide[col], h)); y[col] += h;
                }
                Size = new Size((int)(wide[0] + wide[1]), (int)(Math.Max(y[0], y[1]) + 10 * k));
            }
            // -1: nothing, 100 and up: the five steps
            int At(Point p) { int m = step.FindIndex(r => r.Contains(p)); if (m >= 0) return 100 + m; int n = at.FindIndex(r => r.Contains(p)); return n >= 0 && !Head(n) ? n : -1; }
            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int v = At(e.Location); if (v != over) { over = v; Invalidate(); } }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = -1; Invalidate(); }
            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int n = At(e.Location); if (n < 0) return; if (n >= 100) x.Runs = x.Runs == n - 99 ? 0 : n - 99; else if (!x.Issues.Remove(Id(n))) x.Issues.Add(Id(n)); Changed?.Invoke(); Invalidate(); }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics; float k = K; g.Clear(Theme.Surface); using (Pen p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); Theme.Text(g, Lang.T(Diagnosis.Question), Font, new RectangleF(12 * k, 4 * k, Width - 16 * k, 26 * k), Theme.Dim, Theme.Left);
                for (int n = 0; n < step.Count; n++) { bool on = x.Runs == n + 1, hot = over == 100 + n; Color c = Library.Tint(n + 1); Theme.Fill(g, step[n], on ? c : hot ? Theme.Mix(Theme.Raised, c, .35f) : Theme.Raised, 5 * k); Theme.Stroke(g, step[n], on || hot ? c : Theme.Line, 5 * k); Theme.Text(g, Lang.T(Diagnosis.Runs[n]), Font, step[n], on ? Color.White : Theme.Fg, Theme.Center); }
                using (Font small = new Font(Font.FontFamily, Font.Size * .88f, FontStyle.Bold)) for (int n = 0; n < at.Count; n++)
                {
                    RectangleF p0 = at[n]; float y = p0.Y, Row = p0.Height; if (Head(n)) { Theme.Text(g, Label(n), small, new RectangleF(p0.X + 12 * k, y + 5 * k, p0.Width - 16 * k, Row - 5 * k), Theme.Accent2, Theme.Left); continue; }
                    bool on = x.Issues.Contains(Id(n)); if (n == over) Theme.Fill(g, new RectangleF(p0.X + 4 * k, y + k, p0.Width - 8 * k, Row - 2 * k), Theme.Hover, 5 * k);
                    RectangleF b = new RectangleF(p0.X + 14 * k, y + (Row - 16 * k) / 2, 16 * k, 16 * k); Theme.Fill(g, b, on ? Theme.Accent : Theme.Raised, 4 * k); Theme.Stroke(g, b, on || n == over ? Theme.Accent : Theme.Dim, 4 * k);
                    if (on) { var old = g.SmoothingMode; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (Pen p = new Pen(Color.White, 2 * k)) g.DrawLines(p, new[] { new PointF(b.X + 3.5f * k, b.Y + 8 * k), new PointF(b.X + 7 * k, b.Y + 11.5f * k), new PointF(b.X + 12.5f * k, b.Y + 5 * k) }); g.SmoothingMode = old; }
                    Theme.Text(g, Label(n), Font, new RectangleF(p0.X + 38 * k, y, p0.Width - 42 * k, Row), Theme.Fg, Theme.Left);
                }
            }
        }
    }
}
