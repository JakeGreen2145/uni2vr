## Uni2VR Rudolf (1.32) – changes since Mingo (1.16)

**New**
- Uni2VR has its own icon.
- The filter box understands Ctrl + Backspace.
- The star at the top of the profile list keeps the favorites on top, with every sorting.
- A Buy me a coffee button at the top of the window.
- The help has a button for the website: help, community and shared profiles.
- Profiles of earlier versions are brought up to date by themselves, also on import. A backup goes to the backup folder first.
- Import checks the file: it asks before taking a profile made with a newer version and refuses files that are no profile. Afterwards it reminds you that the game has to be installed.
- New setting Aim Beam and Dot: hides beam and dot while pointing at the game's menus.
- Diagnosis: rate how a game runs in five steps and tick what does not work, in the window and in the in-game menu. Poor performance has a point of its own. Replaces the "Playable" rating.
- Add a game by its EXE, or start it flat without VR.
- Epic games start through their launcher. Microsoft Store and Game Pass games are recognized (experimental, no UWP).
- New settings: Hide Player Body, Pointer Speed, Contrast, Fix Clipping Objects (against objects popping in and out), Wide Field of View and View Distance (all off by default), Right Stick (turn, or leave it to the game).
- New settings for a higher frame rate, in the Display group (all off by default): Skip Unseen Edge (up to a third fewer pixels), Occlusion Culling, Shadows (game, reduced, off) and Foveated Rendering (NVIDIA GTX 16 and RTX).
- The help text of the display options says whether they help the CPU or the GPU. Both words are bold and in the colors of the FPS display: orange for the one that slows the game down, otherwise green.
- Supersampling is gone from Anti-Aliasing. Resolution Scale above 100 % does the same. Profiles that used it now use SMAA.
- Show FPS also shows how busy CPU and GPU are. The one that limits the frame rate turns orange. The display stays above HUD, menus and loading screens.
- The help in the window is up to date: first start, menu with a gamepad, profiles, performance (with a link to OFXR-Bridge, a separate program for extra frames), limits.
- The in-game menu works with a gamepad (L3 + R3), sliders included.
- New hotkey "In-Game Menu": two buttons of your choice open and close the menu at once. Holding both sticks for 0.3 seconds keeps working.
- World Scale goes from 10 to 1000 % (before: 30 to 300 %). 100 % sits in the middle of the slider, below 50 % it moves in steps of 1 %.
- Games are found more reliably: a damaged or changed Steam cache, a broken Windows service or another Unity program in the background no longer get in the way. The log says why a program was passed over.
- Profiles work no matter which store the game is from: Steam, Epic, GOG, Game Pass or a plain folder. Uni2VR recognizes the game even if its EXE has another name, and finds it on your PC. Import and export leave the paths and store numbers of the other PC out.
- 32-bit games reach the headset even if Windows has no or a wrong OpenXR runtime set for them: Uni2VR then uses the 32-bit version of the VR software that is set for 64-bit games. Nothing in Windows is changed.
- An OpenXR add-on of other software that cannot be loaded no longer keeps games out of the headset, which mostly hit 32-bit games. Uni2VR switches it off for that game only.
- Camera distances go up to 150 m each way. A button beside each sets it back to 0. The sliders stay fine near zero.
- The Uni2VR window grows evenly with the scaling set in Windows (125 % and more). Before, only the writing grew and was cut off.
- Settings that differ from the defaults are highlighted, in the window and in the in-game menu.
- Recentering always leads to the camera and eye position you have set. Corrections no longer add up.
- Automatic re-centering: brings you back to the middle if you slowly slide or turn away while playing. The Re-Center button and hotkey are gone; the End key and the button of the headset still do it at once.
- Uni2VR offers to restart as administrator if the game runs that way.

**Controls**
- Holding both sticks opens the in-game menu after 0.3 instead of 0.5 seconds.
- Holding the Menu button of the left controller for 0.3 seconds sends Back (Xbox). A short press is still Start.
- Keyboard: Ins opens the in-game menu, Del closes it, End recenters. Home, Page Up and Page Down are free again.
- Clicks in menus register reliably with trigger and A.
- If a game ignores the gamepad, Uni2VR announces it again or switches to keyboard and mouse.
- Gamepad works in games whose new input system never saw it (e.g. Schedule I). Games with hardly any gamepad buttons get keyboard and mouse automatically (e.g. Sunkenland).
- Gamepad works in more games that use the Rewired input library (e.g. REVEIL).
- The crosshair follows the hand directly, without lagging or bouncing.
- The game camera no longer gets stuck after a film sequence.
- The pointer no longer hangs at the top or bottom after "invert mouse" was changed in the game's menu (e.g. The Music Machine).
- HUD buttons are no longer mistaken for a menu, which let the hand turn the camera (e.g. DREDGE).
- A hidden body no longer affects movement: the game still treats the character as visible, and its animations keep running.
- Fixed zigzag walking, a jumping pointer and walking that stopped when the game window lost focus.
- Button prompts no longer jump between gamepad and mouse with Input Device "Gamepad". The grips and triggers reach the game even if it shows a mouse cursor.
- The view stays calm during scripted rides, and walking no longer trembles in games that move in slow physics steps.
- Seated scenes are recognized as first person, with the correct eye height.
- The view stays calm in vehicles that shake or stutter while driving or flying (e.g. Morphite).
- A gamepad no longer switches the VR controllers off while you hold them. Virtual gamepads (e.g. Virtual Desktop's gamepad emulation) are recognized and left out.
- "Press any key" also accepts the controller, for games that ignored gamepad buttons there (e.g. Doorways: Prelude).
- Aiming no longer trembles in games that react late to the stick (e.g. Scanner Sombre).
- Fixed characters that could not move and scenes that never ended in games made with PlayMaker (e.g. Soul Axiom).
- Input Device "Gamepad" in games that cannot look around with the gamepad: the mouse aims, so the pointer follows the hand (e.g. Internet Cafe Simulator).
- Trigger and grip of the pointing hand reach the gamepad in third person games that never hide their mouse cursor (e.g. Shadow Puppeteer).
- Button and keyboard mapping: nothing can be assigned twice any more, the entry that had it before becomes empty. Each list has a "Default Mapping" button.
- Menu buttons can be pressed even if a Windows dialog lies over the game (e.g. the firewall question).
- If a game crashes while a key is held, the key is released.
- First Person View: the body stays under the head in every direction, and the hand no longer takes over the camera in some games (e.g. Sable).

**Picture**
- Menus and HUD are much smoother and easier to read, the in-game menu too: Uni2VR now shrinks them itself to the size the headset shows, instead of leaving that to the headset software. They are sharpened along with it; the Sharpness slider sets how much.
- The dot at the end of the beam always looks the same size, and lies on what can be seen instead of on invisible borders around objects.
- Distant 3D skies stay behind the scenery from the first moment (e.g. Through the Woods).
- Menu Blur off also reaches blur that is part of a bigger effect (e.g. Layers of Fear).
- Show HUD off now also works in games that keep a mouse cursor or buttons on the screen while playing, takes effect while the in-game menu is open, and also hides HUDs with a camera of their own. Menus still appear.
- Games that draw a small, coarse picture first and stretch it over the screen now appear in 3D at full resolution, with their menus on the panel, instead of as a flat window (e.g. A Short Hike).
- Fixed a black world with a working menu in games that lack a shader for anti-aliasing (e.g. CyberHook).
- Grass no longer vanishes when the hand points to the side (e.g. Sons of the Forest).
- First Person View: eyeballs, glasses and hats go with the hidden head (e.g. The Inquisitor), and a companion is no longer mistaken for the player (e.g. Phoning Home).
- First Person View and Hide Player Body: fur collars disappear with the character (e.g. Praey for the Gods).
- The in-game menu and the HUD panel have smooth lines and outlines instead of jagged ones (mipmaps, clear edge).
- The HUD follows the head in real time.
- The menu appears at eye level.
- The pointer beam is short and fades out, only the dot marks the target.
- Films the game lays over the camera are shown on a panel instead of filling the view.
- HUD and menus fixed for the HD render pipeline and Unity's old GUI system.
- Show HUD off also hides HUD parts that hang in the game world, such as markers and crosshairs (e.g. Red Wings).
- Objects you inspect up close are no longer shown twice in games with the HD render pipeline (e.g. REVEIL).
- Skies, fog, distortion effects and overlays are correct in both eyes in more games.
- The view is no longer smeared or stretched in games that use FSR upscaling (e.g. Death in the Water 2).
- Motion blur and the in-game crosshair are switched off in more games, crosshairs drawn by scripts included. They no longer come back after a menu (Valley).
- Switching off motion blur no longer makes the world look transparent in some games.
- Scenery no longer moves along with the view in some games.
- Distant objects stay visible and detailed longer in games with a narrow field of view.
- Weapons return to the hand after being lowered. Vehicle interiors are no longer mistaken for weapons.
- Things in the room are no longer mistaken for weapons and stay out of the hand (e.g. torches and gates in Doorways: Holy Mountains of Flesh).
- The in-game menu is also visible on the monitor when it was opened in the headset.
- Menus, subtitles and title cards appear in games that put their picture together by script (e.g. Gone Home).
- Main menus whose camera carries a glow effect are no longer left out (e.g. DeadCore).
- First Person View: games that aim with a small cursor in the middle of the picture show the dot all the time, and the hand aims (e.g. Cornerstone).
- Injecting into a running game that has to restart first always asks before it closes the game.
- Oversized weapons in the hand are scaled correctly (e.g. Slime Rancher).
- The desktop window shows the picture with the menu instead of staying black in some games.
- HUD stays transparent in games with their own fog effects. Menus drawn by a game's own script appear in the headset.
- Less flicker, and arms turn with the view in more games.

**Stability**
- Much higher frame rate in games with the HD render pipeline (e.g. The Inquisitor), without the short, regular halts (e.g. REVEIL).
- No more regular stutters in games with very large worlds.
- Walking is smooth in more games (e.g. The Story of Henry Bishop).
- Fixed a freeze in Direct3D 9 games that filled their memory (e.g. Shadow Puppeteer).
- Fixed a crash with SteamVR in games whose own VR is switched on, e.g. by files another VR mod left behind (e.g. Return of the Obra Dinn, Eastshade, Verlet Swing).
- Fixed a crash while loading in 64-bit games made with Unity 4, once they had filled their lower memory (e.g. Magnetic: Cage Closed).
- Fixed a loading screen that stayed in the picture in games made with Unity 4 (e.g. Magnetic: Cage Closed).
- Fixed the cause of a freeze in games whose fog or other effects remade their textures for every picture (ReCore).
- Games that use Direct3D 12: Uni2VR remembers that they work with Direct3D 11 and starts them with it right away. If such a game crashes at its start, it is tried once more with Direct3D 11.
- A game can no longer be started or injected twice (cause of double images).
- Fixed a crash at the start check in games with stripped C# code, and a freeze after a lost frame.
- Fixed a crash while playing in games made with Unity 6 whose unused engine code was left out (e.g. Bills Must Be Paid).

**Changed**
- New license: PolyForm Noncommercial 1.0.0 instead of MIT. Free for noncommercial use, videos and streams are allowed. The license texts are in the data folder, see the help.
- Games with VR of their own no longer get a profile just by running.
- Versions have names now: 1.16 is Mingo, 1.32 is Rudolf.
- A profile contains every setting, plus rating, problems, and the Unity and Uni2VR versions it was used with. All profiles lie side by side as `<game exe>.ini`.
- A change for all games also reaches profiles that still had the general value.
- New defaults: right stick turns smoothly, HUD height 0 cm, Freeze Game off.
- "Legacy Graphics" is now "D3D Compatibility" (off by default): forces Direct3D 11 in games made before Unity 2018. It sits under Display / View and is also in the in-game menu.
- Camera, eye, weapon and HUD offsets have uniform names: Y Height, X Lateral, Z Distance.
- "Attach Now" is now called "Inject Now".
- Logs: three per game, freezes are noted, account data is masked.

Improved in particular: All the Delicate Duplicates, Among the Sleep, Boxes: Lost Fragments, Death in the Water 2, DREDGE, Golden Light, In Sound Mind, Morphite, Outer Wilds, Praey for the Gods, Rain of Reflections, Red Wings, REVEIL, Sable, Scanner Sombre, Schedule I, Shadow Puppeteer, Slime Rancher, Sludge Life, Sons of the Forest, Sunkenland, The Inquisitor, The Music Machine, The Signal From Tölva, Too Many Weapons, Tormented Souls, Valley, Waking, Yonder.
