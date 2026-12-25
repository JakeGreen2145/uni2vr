// Names of everything that can be assigned in the menu: the buttons of the Touch controllers themselves, the gamepad buttons the game gets, keys and mouse.
using System;
using System.Collections.Generic;

namespace GUVR
{
    delegate void Putter(string key, string value);
    static class Bind
    {
        // ---- no gamepad button and no key belongs to two rows: whoever takes one gives its own in return ----
        // Rows of one mapping: 0 gamepad buttons (Map...), 1 keyboard (Key...). None and Move Mouse may be there as often as wanted.
        static int Count(int set) { return set == 0 ? PCount : PCount + Sticks.Length; }
        static string RowKey(int set, int i) { return set == 0 ? mapKeys[i] : KeyName(i); }
        static string RowDef(int set, int i) { return set == 0 ? PadDefault(i) : KeyDefault(i); }
        static string RowNow(int set, int i) { string v = Cfg.S(RowKey(set, i), ""); return v == "" ? RowDef(set, i) : v; }
        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static bool Free(string v) { return Same(v, "none") || Same(v, "MouseDir"); }
        static int Holder(int set, string v, int not) { if (!Free(v)) for (int i = 0; i < Count(set); i++) if (i != not && Same(RowNow(set, i), v)) return i; return -1; }
        static bool Row(string key, out int set, out int row) { for (set = 0; set < 2; set++) for (row = 0; row < Count(set); row++) if (RowKey(set, row) == key) return true; row = -1; return false; }
        static string NameOf(string[] list, string v) { foreach (string s in list) if (Same(s.Substring(0, s.IndexOf('|')), v)) return s.Substring(s.IndexOf('|') + 1); return v; }
        // The arrows go through all values one by one. The row being changed keeps in mind what it had at first, and every step gives the last partner its own back: only the final choice is swapped.
        static string lastKey, lastSet, lastOwn, lastPartner, lastTook; static bool busy;
        // value null: back to the default. Returns "row|value" of the row that got the other one, null when nobody had it. False from Mine: no row of a mapping.
        public static bool Mine(string key) { int s, r; return Row(key, out s, out r); }
        public static string Assign(string key, string value, Putter put)
        {
            int set, row; if (!Row(key, out set, out row)) { put(key, value); return null; }
            busy = true; try
            {
                string own = RowNow(set, row); int p, ps;
                if (lastKey == key && Same(lastSet, own)) { own = lastOwn; if (lastPartner != null && Row(lastPartner, out ps, out p) && Same(RowNow(ps, p), Give(own))) put(lastPartner, lastTook); }
                put(key, value); string v = RowNow(set, row); int h = Holder(set, v, row); lastKey = key; lastSet = v; lastOwn = own; lastPartner = null; if (h < 0) return null;
                lastTook = v; lastPartner = RowKey(set, h); string give = Give(own); put(lastPartner, give);
                return (h < PCount ? Shown[h] : SticksShown[h - PCount]) + "|" + NameOf(set == 0 ? Pad : KeysAxis, give);
            }
            finally { busy = false; }
        }
        static string Give(string own) { return Free(own) ? "none" : own; }
        // Profiles from before this rule: the row somebody has set keeps the button, the other one gets what that row had by default, or else the next one nobody uses.
        public static bool Settle(Putter put)
        {
            if (busy) return false; int set = Cfg.B("KeyMap", false) ? 1 : Cfg.B("Remap", false) ? 0 : -1; if (set < 0) return false; bool any = false; busy = true;
            try
            {
                for (int i = 0; i < Count(set); i++)
                {
                    int o; string v = RowNow(set, i); while ((o = Holder(set, v, i)) >= 0)
                    {
                        bool mine = !Same(v, RowDef(set, i)); int keep = mine ? i : o, lose = mine ? o : i; string get = "none", a = RowDef(set, keep), b = RowDef(set, lose); lastKey = null;
                        if (!Free(a) && !Taken(set, a)) get = a; else if (!Free(b) && !Taken(set, b)) get = b; else for (int n = 0; n < Count(set); n++) { string d = RowDef(set, n); if (!Free(d) && !Taken(set, d)) { get = d; break; } }
                        put(RowKey(set, lose), get); any = true; if (lose == i) break;
                    }
                }
            }
            finally { busy = false; }
            return any;
        }
        static bool Taken(int set, string v) { return Holder(set, v, -1) >= 0; }

        // physical buttons, always in this order
        public const int PA = 0, PB = 1, PX = 2, PY = 3, PLG = 4, PRG = 5, PLT = 6, PRT = 7, PL3 = 8, PR3 = 9, PMenu = 10, PUp = 11, PCount = 15;
        public static readonly string[] Ids = { "A", "B", "X", "Y", "LGrip", "RGrip", "LT", "RT", "L3", "R3", "Menu", "DUp", "DDown", "DLeft", "DRight" };
        public static readonly string[] Shown = { "A", "B", "X", "Y", "Left Grip", "Right Grip", "Left Trigger (LT)", "Right Trigger (RT)", "Left Stick (L3)", "Right Stick (R3)", "Menu Button (short)", "D-Pad Up", "D-Pad Down", "D-Pad Left", "D-Pad Right" };
        public static readonly string[] Pad = { "none|None", "A|A", "B|B", "X|X", "Y|Y", "LB|LB", "RB|RB", "LT|LT", "RT|RT", "L3|L3", "R3|R3", "Start|Start", "Back|Back", "DUp|D-Pad Up", "DDown|D-Pad Down", "DLeft|D-Pad Left", "DRight|D-Pad Right" };
        static readonly string[] padDef = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "L3", "R3", "Start", "DUp", "DDown", "DLeft", "DRight" };
        static readonly string[] mapKeys = Prefix("Map", Ids);
        static string[] Prefix(string p, string[] l) { string[] r = new string[l.Length]; for (int i = 0; i < r.Length; i++) r[i] = p + l[i]; return r; }
        // as in UEVR: the right controller gets A and X, the left one B and Y
        public static string PadDefault(int i) { if (i == PB || i == PX) { bool swap = Cfg.B("SwapXB", true); return (i == PB) == swap ? "X" : "B"; } return padDef[i]; }
        public static string PadFor(int i) { string d = PadDefault(i); return Cfg.B("Remap", false) ? Cfg.S(mapKeys[i], d) : d; }
        public static int Bit(string s)
        {
            switch (s) { case "A": return 0x1000; case "B": return 0x2000; case "X": return 0x4000; case "Y": return 0x8000; case "LB": return 0x100; case "RB": return 0x200; case "L3": return 0x40; case "R3": return 0x80; case "Start": return 0x10; case "Back": return 0x20; case "DUp": return 1; case "DDown": return 2; case "DLeft": return 4; case "DRight": return 8; }
            return 0;
        }

        // ---- keyboard and mouse ----
        public const int MouseDir = -8, WheelUp = -6, WheelDown = -7;   // -1..-5 mouse buttons, above 0 virtual keys
        public static readonly string[] Sticks = { "LSUp", "LSDown", "LSLeft", "LSRight", "RSUp", "RSDown", "RSLeft", "RSRight" };
        public static readonly string[] SticksShown = { "Left Stick Up", "Left Stick Down", "Left Stick Left", "Left Stick Right", "Right Stick Up", "Right Stick Down", "Right Stick Left", "Right Stick Right" };
        static readonly string[] keyDef = { "Space", "Tab", "R", "F", "LShift", "E", "MouseR", "MouseL", "LCtrl", "Q", "Esc", "1", "2", "WheelUp", "WheelDown" }, stickDef = { "W", "S", "A", "D", "MouseDir", "MouseDir", "MouseDir", "MouseDir" };
        static readonly string[] btnKeys = Prefix("Key", Ids), stickKeys = Prefix("Key", Sticks);
        public static string KeyDefault(int i) { return i < PCount ? keyDef[i] : stickDef[i - PCount]; }
        public static string KeyName(int i) { return i < PCount ? btnKeys[i] : stickKeys[i - PCount]; }
        public static int KeyFor(int i) { int c; return codes.TryGetValue(Cfg.S(KeyName(i), KeyDefault(i)), out c) ? c : 0; }
        static readonly Dictionary<string, int> codes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public static readonly string[] Keys = MakeKeys(false), KeysAxis = MakeKeys(true);
        static void Put(List<string> l, string ids, string names, params int[] vk) { string[] a = ids.Split(' '), b = names.Split('_'); for (int i = 0; i < a.Length; i++) { l.Add(a[i] + "|" + b[i]); codes[a[i]] = vk[i]; } }
        static string[] MakeKeys(bool axis)
        {
            List<string> l = new List<string>(); Put(l, "none", "None", 0); if (axis) Put(l, "MouseDir", "Move Mouse", MouseDir);
            Put(l, "MouseL MouseR MouseM MouseBack MouseFwd WheelUp WheelDown", "Left Mouse_Right Mouse_Middle Mouse_Mouse Back_Mouse Forward_Wheel Up_Wheel Down", -1, -2, -3, -4, -5, WheelUp, WheelDown);
            Put(l, "Space Enter Esc Tab Backspace LShift RShift LCtrl RCtrl LAlt RAlt Caps", "Space_Enter_Esc_Tab_Backspace_Left Shift_Right Shift_Left Ctrl_Right Ctrl_Left Alt_Right Alt_Caps Lock", 32, 13, 27, 9, 8, 160, 161, 162, 163, 164, 165, 20);
            for (int c = 'A'; c <= 'Z'; c++) Put(l, ((char)c).ToString(), ((char)c).ToString(), c); for (int c = '0'; c <= '9'; c++) Put(l, ((char)c).ToString(), ((char)c).ToString(), c);
            Put(l, "Minus Plus Caret Semicolon Quote Grave Comma Period Slash", "-_+_^_;_'_`_,_._/", 189, 187, 220, 186, 222, 192, 188, 190, 191);
            Put(l, "Insert Delete Home End PgUp PgDn Up Down Left Right", "Insert_Delete_Home_End_Page Up_Page Down_Up Arrow_Down Arrow_Left Arrow_Right Arrow", 45, 46, 36, 35, 33, 34, 38, 40, 37, 39); for (int i = 1; i < 13; i++) Put(l, "F" + i, "F" + i, 111 + i);
            Put(l, "Print Scroll Pause", "Print Screen_Scroll Lock_Pause", 44, 145, 19); for (int i = 0; i < 10; i++) Put(l, "Num" + i, "Num " + i, 96 + i); Put(l, "NumDot NumDiv NumMul NumSub NumAdd NumEnter", "Num ,_Num /_Num *_Num -_Num +_Num Enter", 110, 111, 106, 109, 107, 269);
            return l.ToArray();
        }

        // ---- options switched by a button or two buttons together ----
        public static readonly string[] Combo = { "none|–", "LGrip|Left Grip", "RGrip|Right Grip", "LT|LT", "RT|RT", "A|A", "B|B", "X|X", "Y|Y", "L3|L3", "R3|R3", "RSUp|Right Stick Up", "RSDown|Right Stick Down", "RSLeft|Right Stick Left", "RSRight|Right Stick Right", "LSUp|Left Stick Up", "LSDown|Left Stick Down", "LSLeft|Left Stick Left", "LSRight|Left Stick Right" };
        // place in the controller values, sign for sticks
        public static int ComboAt(string s, out float sign)
        {
            sign = 1; switch (s)
            {
                case "LGrip": return 16; case "RGrip": return 40; case "LT": return 15; case "RT": return 39; case "A": return 44; case "B": return 45; case "X": return 20; case "Y": return 21; case "L3": return 19; case "R3": return 43;
                case "LSUp": return 18; case "LSDown": sign = -1; return 18; case "LSRight": return 17; case "LSLeft": sign = -1; return 17; case "RSUp": return 42; case "RSDown": sign = -1; return 42; case "RSRight": return 41; case "RSLeft": sign = -1; return 41;
            }
            return -1;
        }
        // settings key, values it goes through, name; no values: an action
        public static readonly string[] Switch = { "BodyView|0,1|First Person View", "HudVisible|1,0|Show HUD", "ReticleShow|always,never|Crosshair", "ShowFps|0,1|Show FPS", "Recenter||Re-Center", "LockHorizon|1,0|Lock Horizon" };
    }
}
