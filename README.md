# Art of Rally Pace Notes

Automatic pace notes for **art of rally**, with on-screen icons and a spoken co-driver, on **macOS and Windows**.

This is based on [Theaninova/ArtOfRallyPaceNotes](https://github.com/Theaninova/ArtOfRallyPaceNotes) (MIT). The original is a deliberately bare proof of concept: one demo stage, placeholder icons, and an auto-generator that only knows two right-hand corners. In the author's words, writing notes by hand is "extremely tedious (which was sorta the point)". This version removes the tedium: it calls **every corner on every stage automatically**, so you don't need to write any files.

- **Corner calls:** every bend, left and right, gets a Patterson-style call: 6 (fastest) to 1 (slowest), plus Square, Acute and Hairpin. The calls come from the route geometry (how tight the corner is and how far it turns). The generator was tuned against the routes of all 48 rally stages in the game (376 km), where it averages about 5 calls per km.
- **Co-driver voice:** notes are spoken ("three right… into four left"). The installer generates the voice with your computer's built-in text-to-speech, or you can record your own voice pack.
- **Timing:** each note appears about 2.5 s before its corner at your current speed. It stays up until you reach the tightest point of the corner.
- **Chained corners:** a corner that follows closely is shown beside the current one and called with "into".
- **Icons:** a clean set, colour-coded from blue (fast) to red (slowest).
- **Hand-written notes:** a CSV file for a stage still takes priority, exactly as in the original.

It loads through [BepInEx 5](https://github.com/BepInEx/BepInEx), which works on both macOS and Windows. Unity Mod Manager isn't needed.

Built for art of rally **1.5.8b**. It has been tested on macOS (Steam, Apple Silicon via Rosetta). The Windows build uses the same DLL; the Windows installer has not yet been tested on a real machine.

## Install

Download the zip for your system from **[Releases](../../releases/latest)** and unzip it.

### Windows

1. Double-click **`install.bat`**. It finds the game (Steam, GOG or Epic), installs BepInEx, copies the mod, and generates the voice.
   - If the game isn't found, it asks for the folder that contains `artofrally.exe`.
2. Start the game normally.

### macOS

1. Open Terminal in the unzipped folder and run:
   ```bash
   ./install.sh
   ```
2. In Steam, right-click **art of rally**, open **Properties**, then **General**, and set **Launch Options** to the line the installer printed:
   ```
   "/Users/<you>/Library/Application Support/Steam/steamapps/common/artofrally/run_bepinex.sh" %command%
   ```
   Keep the quotes. You only need to do this once.
3. Start the game from Steam.

If your game is somewhere else, run `GAME_DIR=/path/to/artofrally ./install.sh`.

### In game

Press **Ctrl+F10** (on a Mac, Cmd+F10 also works; you may need to hold **fn**) to open the settings window. Click **Test voice** to check the sound.

The log is at `<game folder>/BepInEx/LogOutput.log`.

## Settings

| Setting | Default | What it does |
|---|---|---|
| Mode | Auto | Auto: use a CSV if the stage has one, otherwise generate. ManualOnly / GeneratedOnly / Off. |
| Show Icons | on | Turn off for voice-only notes. |
| Speak pace notes | on | The co-driver voice. Volume and voice pack are set here too. |
| Say "into" | on | Calls close corners together: "three right into four left". |
| Lead Time | 2.5 s | How far ahead of a corner its note appears and is spoken, at your current speed. |
| Min Lead | 50 m | The note always appears at least this far before the corner, even when you're slow. |
| Show next corner | on | Shows the following corner as a small icon when it comes within the Chain Distance. |
| Chain Distance | 40 m | How close the next corner must be to be shown and called together with the current one. |
| Severity Bias | 1.0 | Raise it if the calls feel too optimistic (corners called tighter), lower it if they feel too cautious. |
| Size / Position | 200 px, centre top | Where the icon is drawn on screen. |

Settings are stored in `BepInEx/config/com.theaninova.artofrally.pacenotes.cfg`.

## Customising

Everything lives in `<game folder>/BepInEx/plugins/ArtOfRallyPaceNotes/`:

```
ArtOfRallyPaceNotes/
├─ ArtOfRallyPaceNotes.dll
├─ PaceNoteAssets/<set>/3R.png, HpL.png, ...    icons     (sets: default, original)
├─ PaceNoteConfigs/<set>/<area>_<stage>.csv     hand-written notes (sets: default, demo)
└─ VoicePacks/<pack>/3R.wav, HpL.wav, into.wav  voice     (pack: default, generated)
```

Note names are a severity (`1`–`6`, `Sq`, `Ac`, `Hp`) followed by `L` or `R`. After changing a set or pack name in the settings window, click **Save**. Running the installer again never deletes sets you added.

- **Hand-written notes:** each CSV line is `startWaypoint,endWaypoint,Note`. The note shows while you are between those waypoints. Turn on **Show Current Waypoint** to see waypoint numbers as you drive. Any note name works: a name with no matching image is shown as text. The original author's Noormarkku demo is in the `demo` set.
- **Your own voice:** record WAV files (any sample rate; 16-bit PCM is simplest) named like the icons, plus `into.wav`, and put them in `VoicePacks/<yourpack>/`.
- **Different TTS voice or wording:** edit `tools/voice_phrases.txt` and re-run one of:
  - `tools/make_voices.sh <folder> [voice]` on macOS (list voices with `say -v '?'`)
  - `tools\make_voices.ps1 -OutDir <folder> [-Voice <name>]` on Windows

The voice clips are never included in this repository or its releases. Each install generates them locally with the operating system's own speech engine.

## Uninstall

- **macOS:** `./uninstall.sh` removes the mod, and `./uninstall.sh --all` also removes BepInEx. If you remove BepInEx, clear the Steam Launch Options too.
- **Windows:** `powershell -ExecutionPolicy Bypass -File uninstall.ps1 -GameDir "<game folder>"` removes the mod. Add `-All` to also remove BepInEx.

## Building from source

You need the [.NET SDK](https://dotnet.microsoft.com/download) (8 or newer) and an installed copy of the game. The build compiles against the game's own DLLs, which can't be redistributed.

```bash
./build.sh          # builds dist/ArtOfRallyPaceNotes (uses the default Steam path on macOS; set GAME_DIR otherwise)
```

```bash
./package.sh        # builds and creates the macOS and Windows release zips in release/
```

On Windows you can build directly:

```
dotnet build ArtOfRallyPaceNotes.csproj -c Release -p:ManagedDir="C:\...\artofrally\artofrally_Data\Managed" -p:BepInExCoreDir="C:\...\artofrally\BepInEx\core"
```

The resulting DLL is the same on both platforms.

### Tools

- `tools/make_icons.py` redraws the icon set (needs Pillow): `python3 tools/make_icons.py PaceNoteAssets/default`.
- `tools/extract_waypoints.py` (needs UnityPy) pulls the route waypoints out of the game's stage files.
- `tools/Harness` runs the same corner detector the game uses (`src/Generation/CornerDetector.cs`) over those waypoints. It prints how many calls it makes per stage and the spread of severities. Use it to retune the thresholds in `CornerDetectorSettings`.

## Changes from the original

- Unity Mod Manager was replaced with BepInEx so the mod runs on macOS, and Windows still works. UMM's menu was replaced with a built-in settings window.
- New corner detector, speed-based timing, chained corners, voice, new icons, and Off/Manual/Generated modes. The Mode setting had no effect in the original.
- Fixes:
  - The stage is read from the current game mode. The original always read Custom Rally data, so the wrong CSV loaded in Career and Free Roam.
  - Notes no longer stay on screen after you leave a stage.
  - Bounds checks were added, so scenes without waypoints and CSVs with out-of-range waypoints no longer crash.
  - `GUI.color` is now restored after drawing.
  - Finder's `.DS_Store` and `._*` files are no longer loaded as images.
  - The CSV reader tolerates spaces, a byte-order mark, blank lines and `#` comments.

## Credits and license

MIT, see [LICENSE](LICENSE). Original mod by [Theaninova](https://github.com/Theaninova). BepInEx (LGPL-2.1) is downloaded by the installers from its official releases; it is not included here. art of rally is © Funselektor Labs. This is an unofficial fan mod.
