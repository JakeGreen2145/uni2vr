## Changes since v1.16

**New**
- Diagnosis column: rate how a game runs in five steps from "Not at all" to "Perfect" (the button takes the color of the step) and tick what does not work, sorted by topic. It replaces the old "Playable" rating.
- The same diagnosis list is in the in-game menu: "Diagnosis" in the title bar. Both always show the same.
- Choose EXE: add a game by picking its program file.
- Start Flat: start a game from the list without VR.
- Hide Player Body: makes the player's character invisible, weapons in the hand stay.
- Pointer Speed: sets how fast the crosshair follows the hand.
- The in-game menu can be operated with the gamepad (L3 + R3 opens and closes it).
- Games from Epic start through the Epic launcher. Some of them stayed black or restarted before.
- Games from the Microsoft Store and Game Pass are recognized (experimental). Sealed-off UWP apps are not supported.
- If a game runs as administrator, Uni2VR offers to restart itself with the same rights.
- Contrast slider: higher makes dark areas darker and black really black, lower makes them brighter. White stays white.
- With Controls set to Gamepad, the game only receives gamepad input. Button prompts no longer switch between gamepad and keyboard.
- The same game can no longer run twice, neither in VR nor flat. Uni2VR says that it is already running.
- Right Stick setting (Left Stick if the left hand is the main hand): "Turn" turns the player, "Game" hands the stick to the game. Snap Angle and Turn Speed only appear with "Turn".
- Smooth turning is the default now.
- The text file of a profile contains every setting with its value, in English. Short comments at its top show the name of the game, the rating and the problems.
- Changing a setting for all games also changes it in the profiles that had the general value. Profiles with a different value keep it.
- More diagnosis items: gamepad not recognized, flickering on one eye, flickering objects in the world, body or arms do not turn with the view, VR cursor not showing or moving.

**Fixed**
- Walking continues after switching the input device or after the game window loses focus.
- "In-Game Crosshair: Off" now also works in third person, between shots and for crosshairs that only appear while aiming.
- Games that strip much of their C# code no longer crash during Uni2VR's start check (Golden Light).
- A game could be attached twice when started from the app. The app then lost the connection to it.
- If a frame gets lost on its way to the render thread, it is requested again instead of being waited for forever.
- Games with Unity's HD render pipeline (for example Sons of the Forest): HUD and menus are transparent instead of showing a sky picture, and they are no longer drawn with exposure and film effects.
- Switching to VR while a game is already running: games with the InControl library now find the gamepad, so walking, aiming and selecting work (Golden Light).
- Menus, HUD, dialogues and prompts that hang below a shrunk object get their full size and can be clicked (Golden Light).
- If a game has its own gamepad cursor and the pointer steers it, a click no longer presses a second button as well.
- The pointer dot sits exactly where the beam points, also in IL2CPP games that lack a Unity function (In Sound Mind).
- Sky and fog cameras are drawn for each eye even when the game keeps changing its lens (All the Delicate Duplicates).
- Film grain and video overlays on a sheet in front of the camera are hidden with "Screen Overlays". In VR their edges were visible (All the Delicate Duplicates).
- Helper surfaces that fill the whole view are no longer mistaken for the weapon in the hand.
- When a game ends shortly after it was started from the app, the status area says "Ready" at once instead of still offering "Attach Now".
- A second click on "Start in VR" no longer opens the game twice. Two running copies both drew into the headset: double images that lagged behind.
- The VR crosshair sits on the hand like a laser. Before, it dragged behind quick movements and bounced at their end, because it followed the game camera.
- The game camera follows the hand more directly and hardly runs past it any more, with mouse and with stick aiming. How long a game's camera runs on is learned per game.
- Skies, clouds and haze that games carry along with the camera no longer hang over the player like a bell (All the Delicate Duplicates).
- The beam finds 3D objects that have no collision shape yet, and an item can be dragged from the inventory into the world (Boxes: Lost Fragments).
- Items the game shows in front of its menu (item view) are visible, also in games with Unity's Universal Render Pipeline (Boxes: Lost Fragments).
- Games made of small objects to operate up close scale themselves so that the objects are within reach.
- Weapons return to the hand after the game has lowered them for a long time, for example while charging (The Signal From Tölva).
- Settings act at once. Hiding the arms could take up to two seconds.
- The calming of camera shake fades in and out instead of switching in steps.
- Small round planets and tilted worlds: the view stays level with the ground under the player, and aiming and walking follow it (Outer Wilds).
- Games that draw their menus with Unity's old GUI system show them again, in their original brightness (Among the Sleep).
- Walking no longer zigzags in games where the analog stick had been given up too early (In Sound Mind).
- The VR pointer no longer jumps back and forth when aiming with the stick (Sludge Life).
- The menu appears at eye level when VR starts, even if you look down or the headset is still lying on the table. It comes along once you put the headset on.
- While you carry an item from the inventory into the world, the item hangs at the end of the beam and the menu moves with your head, so it does not cover the target.
- Distortion effects a game makes itself are visible in both eyes, not only in the left one (In Sound Mind).
- The interior and the displays of a vehicle stay with it and are no longer mistaken for something in the player's hand (Outer Wilds).
- Clicking in menus is reliable: the pointer stays still while the trigger is pulled and released, A clicks the button the pointer is on just like the trigger, and a button that did not receive the click is pressed directly.
- Figures that did not walk with the gamepad: Uni2VR now notices that the stick has no effect. It then announces its gamepad to Unity's new input system once more, and if that does not help it switches to keyboard and mouse by itself.
- The HUD follows the head in real time: it hangs on the headset itself, no matter how slowly the game runs, also in games that show the mouse cursor while playing.
- Button prompts switch less often between gamepad and keyboard with Input Device "Auto".
- Films that the game lays over the camera no longer fill the whole view. They are shown on the panel, like the menus.
- Motion blur is switched off in more games with Unity's HD render pipeline.
- The hand no longer swings or crawls in games that smooth their camera.
- The desktop window shows the picture with the menu on top instead of staying black in some games.

**Changed**
- Each profile has a folder of its own, named after the game. Existing profiles are moved there at the first start. Older versions do not find them there.
- New defaults: HUD height 0 cm (was 10 cm), Freeze Game off.
- The help page has tips for common problems. Voice notes are no longer part of the program.

**Logs**
- If a game stands still for more than 1.5 seconds, the log says where it hangs and when it goes on.
- The last three logs of each game are kept instead of two.
- Account data and one-time passwords from launchers are masked in the logs.
- Log lines no longer go missing while another program reads the log.
