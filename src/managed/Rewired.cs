// Rewired looks for real devices. Games that switched its XInput part off never see our gamepad, which exists in the XInput hooks alone. Its own public settings switch that part on.
// Changing them resets Rewired: everything a game has remembered of it (its players) is dead afterwards, mouse and keys included. So first only a new device is announced, and the settings are touched only where XInput is really off.
using System;
using System.Reflection;
using UnityEngine;

namespace GUVR
{
    static class Rewired
    {
        static Type input; static int tries, step; static bool off, reset, listed; static float next = 3, since;
        static object Get(object o, string n) { PropertyInfo p = o == null ? null : Ty.Of(o).GetProperty(n); return p == null ? null : p.GetValue(o, null); }
        static object Static(string n) { PropertyInfo p = input.GetProperty(n, BindingFlags.Static | BindingFlags.Public); return p == null ? null : p.GetValue(null, null); }

        public static void Frame()
        {
            if (off || Time.unscaledTime < next) return; next = Time.unscaledTime + 1; try { Look(); } catch (Exception e) { off = true; Native.guvr_log("Rewired: " + (e.InnerException ?? e).Message); }
        }
        // InControl looks for gamepads at its start and when Windows reports a new device. With VR switched on in the middle of a game it has long looked and never asks again: no stick, no button arrives. (Its menus may still ask Unity for a button or two, so what counts is XInput: wants is -1.)
        static Type control; static bool InControl()
        {
            if (control == null && (control = Rig.FindType("InControl.InputManager")) == null) return false; if (since == 0) since = Time.unscaledTime; if (Time.unscaledTime - since < 3) return true; since = Time.unscaledTime;
            if (Native.guvr_pad_known() == 1 && Native.guvr_pad_wants() == -1) { off = true; if (step > 0) Native.guvr_log("InControl: gamepad found"); return true; }
            if (++step > 2) { off = true; Native.guvr_log("InControl: does not ask for the gamepad"); return true; } Native.guvr_log("InControl: no gamepad seen, new device announced to " + Native.guvr_pad_arrive() + " windows"); return true;
        }
        static void Taken() { Native.guvr_log(Native.guvr_pad_raw_start("RewiredMesssageWindow") == 1 ? "Rewired: gamepad taken, its reports begin" : "Rewired: gamepad taken, but nothing describes its reports"); }
        static void Look()
        {
            if (input == null && (input = Rig.FindType("Rewired.ReInput")) == null) { if (InControl()) return; if (++tries > 10) off = true; return; }
            bool seen = Native.guvr_pad_known() == 1;   // Unity itself or the overlay of a shop reads the gamepad as well: that says nothing about Rewired, only its own count does (REVEIL)
            object ready = Static("isReady"); if (ready == null || !(bool)ready) return; if (since == 0) since = Time.unscaledTime; if (Time.unscaledTime - since < (step == 0 ? 2 : 4)) return; since = Time.unscaledTime;
            object c = Static("configuration"), n = Get(Static("controllers"), "joystickCount"), x = Get(c, "useXInput"), src = Get(c, "windowsStandalonePrimaryInputSource"); if (c == null || x == null || seen && !(n is int && (int)n == 0)) { off = true; if (step > 0) Native.guvr_log("Rewired: gamepad found"); if (listed && n is int && (int)n > 0) Taken(); return; }
            Native.guvr_log("Rewired: no gamepad seen, joysticks " + n + ", XInput " + x + ", source " + src + ", native input " + (Equals(Get(c, "disableNativeInput"), true) ? "off" : "on") + ", Unity input " + Static("usingUnityInput"));
            if (n is int && (int)n > 0) { off = true; if (listed) Taken(); return; }   // a real one is there, or ours from the list
            PropertyInfo use = Ty.Of(c).GetProperty("useXInput"), from = Ty.Of(c).GetProperty("windowsStandalonePrimaryInputSource"); step++;
            if (step == 1) Native.guvr_log("Rewired: new device announced to " + Native.guvr_pad_arrive() + " windows");
            else if (step == 2 && (bool)x && src != null && src.ToString() == "RawInput" && Fixes.May(Fix.RawPad, "the gamepad is added to the list of raw input devices")) { if (listed = Native.guvr_pad_raw() == 1) Native.guvr_log("Rewired: gamepad listed, announced to " + Native.guvr_pad_arrive() + " windows"); }
            else if (seen && step >= 2) off = true;   /* the game may live well with what Unity gives it: its settings stay as they are */
            else if (step == 2 && !(bool)x) { use.SetValue(c, true, null); reset = true; Native.guvr_log("Rewired: XInput switched on"); }
            else if (step == 3 && reset && from != null && src != null && src.ToString() != "XInput") { from.SetValue(c, Ty.Parse(from.PropertyType, "XInput"), null); Native.guvr_log("Rewired: XInput is the source now"); }
            else off = true;
        }
    }
}
