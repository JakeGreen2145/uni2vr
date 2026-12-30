# Uni2VR through Steam and Proton

**Experimental.** This optional launcher opens the ordinary Windows Uni2VR window in one Steam game's existing Proton prefix. You choose the game in that window. Steam keeps its runtime, Proton version, app environment and working directory. The Windows build stays unchanged.

Use an unprotected, flat Unity game that Steam launches directly as a Windows EXE. Start with a 64-bit Mono game that runs in D3D11. Skip games with anti-cheat, a separate launcher, native VR or required command-line arguments. The script checks for common protection folders and the Windows app keeps its own checks. These checks cannot identify every protected game.

## Try it in Desktop Mode

1. Choose Proton for the game in Steam. Play normally once and quit to initialize the prefix. You need Python 3.8+ in the launch environment, a prefix capable of running the Windows .NET Framework app, and working Windows OpenXR support in Proton for VR.
2. Put [uni2vr.py](uni2vr.py) and the unmodified x64 [Uni2VR.exe release](https://github.com/eiseneuter/uni2vr/releases/latest) in a folder accessible to Steam and its runtime, outside the game. No installation, package manager or additional VR mod is required.
3. Save your current launch options. In the game's **Properties → General → Launch Options**, enter the line below, adjusting both absolute paths. Keep the final `-- %command%` as shown.

   ```text
   python3 -I -B "/home/deck/Uni2VR/uni2vr.py" --inspect --payload "/home/deck/Uni2VR/Uni2VR.exe" -- %command%
   ```

4. Press **Play**. Steam should return to idle. Check Steam's terminal output for the host, Proton, prefix, Windows architectures and proposed command. You can start Steam from a terminal after exiting it to see that output. `--dry-run` is equivalent. Neither mode runs Proton or the game. The output includes local paths and Steam arguments, so review it before sharing.
5. Remove only `--inspect` and press **Play** again. In Uni2VR use **Choose EXE** to open the same game EXE listed in the output. Look under Wine's `Z:` drive for the Linux path. On later launches select its profile and press **Start in VR**. Keep Uni2VR open while playing.
6. Quit the game, then close Uni2VR. To play normally, restore your previous Steam launch options. Do this as well if a check fails, the window never appears or VR fails. Keep your prefix and saves.

## What is checked

The script accepts a Steam command ending in `/path/to/proton waitforexitandrun /path/to/Game.exe` or the `run` equivalent. It replaces just the last argument with the Windows app. It refuses extra game arguments because the GUI cannot pass them on. Steam wrappers and the Proton verb stay intact. The script uses `execv` to hand over its process to that command. There is no background helper, separate Wine server to stop or temporary installation to remove.

The launcher reads `STEAM_COMPAT_DATA_PATH/pfx` and checks its win64 registry marker. A conflicting `WINEPREFIX` or a `UNI2VR_DATA` test override stops launch. The script writes no files. Proton and Uni2VR can update the prefix as usual. Look under `%LOCALAPPDATA%\Uni2VR` there for profiles and logs.

The desktop route checks the x86-64 Wine server. The ARM64 route checks for an ARM64 Wine server and leaves x64 translation to Steam. The checks cover the standard and WoW64 layouts in [Proton 10](https://github.com/ValveSoftware/Proton/blob/proton_10.0/proton) and the separate ARM64 directory in [experimental Proton 11](https://github.com/ValveSoftware/Proton/blob/experimental_11.0/proton). Custom layouts may be refused. Windows EXE headers identify the intended guest architecture. A 32-bit Mono candidate still needs a prefix that can run both the x64 app and x86 game. 32-bit IL2CPP is refused. A detected Wine OpenXR DLL alone cannot confirm an active runtime.

## Validation status

Only synthetic launcher tests have run. Desktop Linux, SteamOS Desktop and Gaming Mode, standalone ARM64 Steam Frame, x86 Mono, IL2CPP and VKD3D-Proton all remain unvalidated. This launcher adds no D3D12 rendering support.

The first live check should confirm the x64 Windows game process in the same prefix as Uni2VR, Mono, D3D11 through DXVK, attach, a fresh stereo pair in the headset, focus changes, controller loss and recovery, then exit and relaunch. Repeat independently for each host and route. Record the Proton version, translation layer and actual OpenXR runtime. A successful launch only establishes process startup.

From the repository root, run the standard-library tests offline with a stub runner and temporary synthetic files.

```sh
python3 -I -B -O -m unittest discover -s linux -v
```
