// Every correction Uni2VR makes on its own, without an option for the player. One name each, so a side effect in another game can be traced to one of them.
// The program for players has them all built in as they stand here and reads no switches. Only the developer build (build.cmd with UNI2VR_DEV=1) reads dev.ini, see the end of this file.
// To take a fix out for good: delete its name here, the compiler then points at every place that belongs to it.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GUVR
{
    enum Fix
    {
        // name: what it does (games it was made for or seen in)
        AimLead,             // the game camera follows the hand without lagging behind (Golden Light)
        ArmsOnBody,          // arms that hang on the player's body instead of the camera are hidden too (Rememoried)
        BodyFollowsView,     // first person view: the figure turns with the view
        BodyOfCamera,        // first person view: the figure the camera hangs on is the player, not a companion that walks along (Phoning Home)
        BusyAim,             // the camera keeps following the hand while a gamepad button or the walking stick is held (REVEIL)
        CabinCalm,           // riding in something: the eyes stand firm in the cabin, and a vehicle that moves unevenly is drawn evenly (Morphite, landing pod)
        CenterCursor,        // first person view: a game that aims with a small cursor in the middle of the picture is aimed at with the hand all the time, with a dot (Cornerstone)
        CalmCamera,          // first person view: the game camera only follows while something is aimed at
        CalmTurns,           // third person: the view does not swing along when the game turns its camera
        DrawnCross,          // a flat crosshair a script of the game draws right into the picture is left out (Valley)
        EffectsTwice,        // HDRP: an effect script of the game that is used up by the first picture runs again for the second eye (In Sound Mind, pink puddle)
        EvenCameraScale,     // a camera with uneven scale would shear the weapon
        FaceSprites,         // flat figures and signs turn to the head, not to the middle of the picture
        FilmsOnPanel,        // films laid right onto a camera are shown on the panel instead of over the whole view
        FitInner,            // cameras that draw into a picture inside the world get the size of the eye
        FitWindow,           // picture and window have different sizes: set the resolution again
        FurRests,            // fur drawn by a script goes with the hidden body, a collar with the head (Praey for the Gods)
        FullTrees,           // trees do not turn into flat pictures close by
        HandAimThird,        // third person: the left trigger lets the hand aim
        HandsBack,           // after a real gamepad or mouse the VR pointer comes back as soon as the hand points somewhere (The Inquisitor)
        HdrpLayers,          // HDRP: a camera that keeps the picture before it does not hide the world, and draws only once (REVEIL, looking at things)
        HeadEars,            // hearing follows the head
        HeadParts,           // first person view: eyes, glasses and hats that hang on the head as objects of their own go with it (The Inquisitor, eyeballs)
        GrassView,           // grass drawn by the graphics card (Advanced Terrain Grass) is sorted out by the view of the headset, not by the flat camera the hand turns (Sons of the Forest)
        GameVrOff,           // the game runs VR of its own, or a leftover VR mod switched it on: it lets go of the headset before we connect, else both crash in SteamVR (Eastshade, Obra Dinn, Verlet Swing)
        GiantWeapons,        // weapons built many times too large far in front of the camera become as large as a hand holds them (Slime Rancher)
        HeadSettles,         // the headset was still on the table when VR began: centre again, menus at eye level
        AutoCenter,          // whoever slowly slides or turns away while playing is brought back to the middle, only while the view moves anyway
        HeadlessBones,       // a figure without a bone called head: the bone that carries its eyes, or the last one of the neck (Phoning Home, robot)
        LooseThings,         // things the game draws with a camera of their own, but that stand in the room, are no weapon (Doorways: torches, gates, runes)
        HeldAgain,           // a place where a weapon was once found holds the next weapon at once, arms included (Sunkenland)
        HelperCameras,       // cameras that prepare pictures for the main camera look where the head looks
        HideBySkin,          // hiding the body takes off its materials instead of switching it off, the game does not notice
        HideFlares,          // lens flares drawn by a camera of their own
        HideHead,            // first person view: the figure's own head is not drawn
        HudButtons,          // buttons that also stay on the screen while playing belong to the HUD, no menu (Sunkenland)
        HudCenter,           // marks the game draws in the middle of the picture lie in the middle of the view
        Insets,              // a map or mirror drawn as a small picture lies on the panel
        KeepAnimated,        // a hidden or unseen body goes on animating, so it still walks and shoots (Sable)
        KeepHdCamera,        // HDRP: our camera for menus and HUD is not built anew twice per picture (REVEIL: a halt every two seconds)
        KeyGame,             // games that know only the sticks of a gamepad and read everything else from the keyboard: auto takes the keyboard (Sunkenland)
        KeepDepth,           // the old post processing stack asks for the depth picture only while one of its effects needs it: switching that effect off took it from the game's fog and glass too (Waking)
        LedView,             // the game drives or turns the player by itself: the view goes along instead of staying behind (Those Who Remain, car ride)
        LiftTopView,         // games seen from high above: the view is lifted so nobody has to look down all the time
        MemoryGuard,         // films that never end give their memory back
        MemorySafe,          // less resolution before the video memory is full
        MouseReversed,       // the game's menu turned "invert mouse" on or off: the pointer no longer hangs at the upper or lower end (The Music Machine)
        NoUpscaler,          // URP: FSR sizes its picture by the window, not by the eye, and smears the rest of the view (Death in the Water 2)
        OwnGravity,          // small planets: "up" is where the figure has its head (Outer Wilds)
        PadCopies,           // a virtual gamepad that only repeats the VR controllers is no real one: the controllers keep playing (Virtual Desktop's gamepad emulation)
        PadNoLook,           // input device "Gamepad" in a game that has no look with the gamepad: the mouse aims, the rest stays on the gamepad (Internet Cafe Simulator)
        PadPlays,            // a visible mouse cursor is no menu while the player walks with the gamepad: all buttons go to the game, no keys, no mouse (Too Many Weapons, Tormented Souls)
        PadShares,           // third person with a mouse cursor that never goes away: trigger and grip of the pointing hand reach the gamepad too, not only the mouse (Shadow Puppeteer)
        PadStays,            // input device "Gamepad": after the stick was used, the pointer sends no mouse until it is really used again (Tormented Souls)
        PadPrompts,          // the game shows the prompts of the device in use
        HandMenu,            // a menu camera the game's script draws, with no world behind it, is drawn to the panel too (title of Gone Home)
        PanelNoGrab,         // Unity 4: image effects on a HUD camera that builds on what is there are left out, they fetched the old picture of the window (Magnetic: Cage Closed)
        PanelFeatures,       // URP: fog and the like, made for the world, stay off the panel when they paint it shut (Schedule I)
        PauseByRect,         // the flat cameras rest by an empty picture area instead of being switched off
        PictureWorld,        // a world that arrives as a finished picture is drawn by its own camera again
        PinCanvas,           // signs in the world made of overlay canvases stay in their place
        PinDistance,         // a menu right in front of the game's 3D camera stands at arm's length for the eyes, and the pointer stays on it (Aerodangle)
        RawPad,              // Rewired reading raw input: our gamepad is added to the list of devices, else it never asks XInput (REVEIL)
        SameEyes,            // both eyes with the same shadows and effects
        ShaderRescue,        // materials whose shader does not work here get one that does
        SharedHdr,           // several HDR cameras draw into one picture
        SeatedFigure,        // a figure the game has switched off for a while (sitting, waking up) still counts: the view stays first person (REVEIL)
        SkipCovered,         // a camera hidden behind a menu's background is not drawn
        SilentPad,           // the game's own gamepad device never hears anything: it gets our state directly (Schedule I)
        SkyDomes,            // skies the game carries along with its camera are centred on each eye (All the Delicate Duplicates)
        SkyParallax,         // a sky with a camera of its own moves as little as the sky should
        SmoothedLook,        // the game smooths the mouse: the hand waits for the camera instead of pushing on, no more swinging and crawling (REVEIL)
        SmoothSteps,         // walking in physics steps is evened out
        StackedMenus,        // URP: the menu cameras are drawn in one stack (Boxes: Lost Fragments)
        StickAgain,          // the right stick gets a second try after a film held the camera (In Sound Mind)
        StickSwing,          // aiming with the stick: a camera that swings around the hand is steered more gently (Scanner Sombre)
        StickMoves,          // the stick of the gamepad does not move the figure although the game asks for one: keys take over
        StillGrass,          // grass does not turn with the head
        SureClicks,          // a button that did not feel the mouse click is pressed directly
        TwoSizes,            // an image effect that keeps a texture of the size of its picture gets one for the eyes and one for the flat picture, instead of a new one every time (freeze in ReCore)
        TeleCamera,          // a camera far away with an extreme zoom: the eyes go to where the picture shows the same size (Mosaic, computer screen)
        TwinCameras,         // cameras that copy the main one for a picture follow the eyes (portals)
        UiLast,              // HDRP: the panel is drawn after the eyes, else its camera takes the light of the sky from them (Sunkenland: one eye flashed)
        UiOnce,              // the game's interface is drawn once per frame
        VehicleParts,        // parts of a vehicle are never taken for something in the hand (Outer Wilds, cockpit)
        VisibleSurface,      // the dot at the end of the beam and the reticle lie on what can be seen, not on invisible walls and boxes that are larger than the thing itself
        WalkExact,           // walking with keys goes exactly where the stick points
        WalkPerStep,         // keys between two directions change with the physics steps
        WallPush,            // the view does not slip through a wall when the player leans into it
        WeaponRest,          // the hand holds the weapon at its place of rest, not where the game swings it
        WeaponTurnsWithHand, // the weapon points where the controller points
        WideCulling,         // nothing vanishes at the edge of the view
    }

    static class Fixes
    {
        // A new detection first only reports what it would do. Name it here until its log lines from several games are right, then take it out: from then on it acts.
        static bool Trial(Fix f) { return false; }

#if DEV
        static readonly int[] state = Read(null); static string file, game; static long stamp;   // 0 off, 1 only reports, 2 acts
#endif
        // Does this fix do its work? A fix on trial still searches, but asks May() before it acts.
        public static bool On(Fix f)
        {
#if DEV
            return state[(int)f] > 0;
#else
            return true;
#endif
        }
        static readonly List<string> told = new List<string>();
        // Asked right where a detection strikes. The log names every case once, so two versions can be compared line by line.
        public static bool May(Fix f, string what)
        {
            bool act = !Trial(f);
#if DEV
            if (state[(int)f] == 0) return false; act = state[(int)f] == 2;
#endif
            string s = "fix " + f + (act ? ": " : " would act: ") + what; if (told.Count < 200 && !told.Contains(s)) { told.Add(s); Native.guvr_log(s); } return act;
        }

        [System.Diagnostics.Conditional("DEV")] public static void Look()
        {
#if DEV
            if (file == null) { game = Marshal.PtrToStringUni(Native.guvr_game()); file = System.IO.Path.Combine(Marshal.PtrToStringUni(Native.guvr_root()), "dev.ini"); } long t = Disk.Exists(file) ? Disk.Changed(file) : 1; if (t == stamp) return; stamp = t; string[] l = t == 1 ? null : Disk.Lines(file); int[] n = Read(l, game); string s = ""; for (int i = 0; i < n.Length; i++) { state[i] = n[i]; if (n[i] < 2) s += " " + (Fix)i + (n[i] == 0 ? "=off" : "=watch"); }
            Native.guvr_log("developer build, fixes not in use:" + (s == "" ? " none" : s));
#endif
        }
#if DEV
        // dev.ini in the data folder, read again whenever it changes:  SkyDomes=off   SkyDomes=watch   SkyDomes=on   OuterWilds.SkyDomes=off (one game only)
        static int[] Read(string[] lines, string game = "")
        {
            string[] names = Enum.GetNames(typeof(Fix)); int[] r = new int[names.Length]; for (int i = 0; i < r.Length; i++) r[i] = Trial((Fix)i) ? 1 : 2;
            if (lines != null) foreach (string pre in new[] { "", game + "." }) foreach (string x in lines) for (int i = 0; i < r.Length; i++) { string k = pre + names[i] + "="; if (!x.Trim().StartsWith(k, StringComparison.OrdinalIgnoreCase)) continue; string v = x.Trim().Substring(k.Length).Trim().ToLower(); r[i] = v == "off" || v == "0" ? 0 : v == "watch" ? 1 : 2; }
            return r;
        }
#endif
    }
}
