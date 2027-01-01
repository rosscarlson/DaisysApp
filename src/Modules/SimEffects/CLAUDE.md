# Session notes: SimEffects

Read only when working in this folder. Current state and lessons; history is in git and `CHANGELOG.md`. Keep under ~8 KB.

## 4.36.0: Event Lab Yoshimura Circuit (asked and released 2026-12-31)

- FH6 Event Lab, by MISTERX74; grid (2553, 811, 8055), a 4.85 km lap, 3 laps. Start and road from the rig's race log
  `2026-12-31 20.55.59.csv` (lap 2); 21.24.01's road is the same. Nearest known road overlaps 17%.
- 4.36.1 (same night): **The Marathon**, FH6's (FH5 has one of the same name): a 47 km sprint, grid (4731, 143, -6040),
  from `2026-12-31 22.18.57.csv`; the height from `22.17.13.frames` (the log has none).
- FH6 tracks still can't be added in the app (`TrackManager.Editable` is FH4 and FH5): each new Event Lab track needs a
  release. Its log is kept, so add it from there.

## FH6 Yukimi Circuit, Time Attack (asked and released 2026-12-06: 4.28.3, 4.28.4)

- 4.28.3: Edamame Circuit's grid races Yukimi Circuit now (renamed, Found kept; its road one lap of the rig's 19.34.35).
- 4.28.4: Time Attack sends no lap number, lap time or place; RaceTime runs on across runs. `LapTracker.TimeAttack`
  cuts laps at the run's first fed frame's line. Replay (`%LOCALAPPDATA%\Temp\lapreplay2 <Analysis.json> <frames>
  FH6`): 0:58.838; 45.084, 44.586, 45.266, 43.282; races unchanged. Rig data `D:\Temp\rig-2026-12-06a`/`b`.
- **Next:** the user tries Time Attack live. Offered: drop the rig's wrong 19.49.15 race (1:44.990, a sprint).

## 4.27.3: Shaker devices found again (asked and released 2026-12-03)

- **Asked:** after a reboot the devices are "re-ordered" and invalid; removing and adding loses the effects' per-device
  levels. Track them by something stable, and a Name field plus a Hardware drop-down on an opened device.
- **Did:** effects key devices by `ShakerDevice.Key` already; only `DeviceId` (Windows' endpoint id) went stale.
  `HardwareMatch.Relink` moves entries whose id isn't active onto the one active device with their `Hardware` name
  (exact, then without "N- ", then before " ("), L/R entries together. Volume shortcut ids are `Device:{Key}` now
  (ids aren't stored: keys live in the device). Tested in DaisysDev (fixture `%APPDATA%\DaisysDev\BassShaker.json`
  given fake ids, restored after; scripts `%LOCALAPPDATA%\Temp\da-4273-test\shot.ps1`, `edit.ps1`).
- **Next:** the user tries it on the rig after a restart (docs/UNTESTED.md). Two identical devices stay for Hardware.

## 4.26.0: Analysis' Output, races in Recordings (asked and released 2026-11-29)

- **Asked:** play a recorded race in Analysis as input to the module (the Shaker reacting as while driving); all
  sessions in Recordings, Play opening them in Analysis; a toggle for sending the data.
- **Did:** `RaceLog` keeps every frame in `<log>.frames` (FrameWriter; ~4.5 KB/s). `Recordings/RaceFeed.cs`: Analysis'
  `Playback` drives a `PlaybackClock` (rate added) for `SimPlayback.Feed` (external clock: no Tick/Loop); older races
  synthesised from the CSV (50 Hz). Output kept in `SimRecordings.json` (`RaceOutput`); while on, the bar's Unloaded
  doesn't pause. Recordings lists `RaceFeed.Races()` (Analysis' `Items`, not imported), Play → `SimEffectsApplet.Current.Select` +
  `AnalysisApplet.PlayRace` (lap 0 = whole session). Tested in DaisysDev with `%TEMP%\da426\fake_race.py 8000 20 3`.

## 4.25.0: every PC's tracks are GAMER11's (released 2026-11-28)

- `Tracks.json` made the rig's `Analysis.json`; `Routes.json` 83 of 83 (scripts `%LOCALAPPDATA%\Temp\da-route-an\`).
  Left: FH5 Castillo Del Mar and Narai-Juku run as 1 lap (the Track Manager's job). Not tried live: the Track
  Manager's popup, Rename/Add, Export→Import.

## 4.24.0: Track Manager (released 2026-11-28)

- FH4/FH5 only, races since `Since` (2026-11-28 16:19 -05:00). Last race (any game) renamed/added until the next;
  Correct any time. Rename to an existing name moves the race; to a new name makes a driver's `Added` track at its
  start with its road. Popup at the race's end (sound, notification, window `ShowActivated=false`). Export carries the
  Driver; `tools/track_reports.py --apply` puts exports in Tracks.json/Routes.json keeping `Found`.
- Files: `Analysis/TrackManager.cs`, `TrackManagerWindow.cs`, `LapTracker` (`Raced`), `KnownTracks.Merge` (Added),
  `TrackRoutes.SetLocal`, `AnalysisApplet`, `SessionsView`, `UploadsView`.

## FH6 tracks (4.23.1b–4.25.0)

- **Road rule** (`TrackRoutes`, `Routes.json`: 83 roads, 20 m cells, ±2 reach). `Better` moves a race when its own
  road is under 50% and another's is 90% or more (finished: min of on-road and road-driven); ties go to the nearest
  start. Kept races are re-checked whenever `Stamp` (the file's hash) changes (`RoutesChecked`). 4.26.9a: FH5 has 30
  roads (scott's export 2026-12-01: 28 confirmed, 3 renames; 16 places given his start, lap, laps; Las Granjas' place
  was 7 km off), and a finished race taken for a track with no road moves too (all 31 of his and the rig's 12 checked:
  `da-route-an/routecheck.py`). Lookout Circuit, Cordillera Trail have no road: their grids next to Copper Canyon's
  and Las Granjas' still pick the nearest start.
- **Laps never count** (4.23.1c): they only say lap race (2 or more) vs sprint; lap races keep their whole laps.
- Tracks.json's 10-30/10-31 names often sat on a neighbour's grid; fixed by the user's drives (4.23.1d–i, 4.24.0
  Shirakawa). A rename keeps `Found`, so races follow. A race at a grid with no track isn't kept (its log stays).
- Server agent to relabel: the Goliath (19183dc11fb631ef, as Legend Island Trail) and 11-28's 13:01, 13:25, 14:01,
  14:44 races.
- **Tools:** `%LOCALAPPDATA%\Temp\da-rig\rig.py run 'C:\Users\ross\OneDrive\Code\Windows\DaisysApp' 'Track data copy'
  promptN.txt` (output `D:\Temp\rig-2026-11-28X`; next j, prompt12). `%LOCALAPPDATA%\Temp\routeharness` (`rh.exe
  <rig dir> <log dirs…>`: Merge, then `Rerouted`; build the module first); `da-route-an\replay.py` (no build),
  `dbdiff.py` (file vs rig), `tracksmd.py` (Downloads\Tracks.md).

## Recordings (4.20.0): a new reader of `SimData` must check `TelemetryFrame.Playback` before keeping or learning anything.

## How the module fits together

- `AppletGroup` tab: Profiles, Shaker (⚠ `BassShaker/`), Arduino, Notify, Wheel (Fanatec / Moza), AmbiLight,
  Overlays (⚠ `InputOverlay/`), Analysis. `HeaderRight` = Profile drop-down + Play/Stop + shortcut.
- **Profiles:** `SimProfiles`; each tool `Register`s a `ToolScope` **before building its view**, its settings' Save
  calls `SimProfiles.Saved`. `On => Enabled && SimProfiles.Playing`: runtime uses `On`, UI `Enabled`.
- **Telemetry:** `SimData.Open()` over `TelemetryHub`. SimHub holds UDP 8000 on the rig. FH: no map id (`Terrain`),
  Distance is progress (~5.95 km a whole lap), grid far from the marker (`Track.Entry`).
- **Analysis:** `RaceLog` logs a race, `LapTracker.Claim` keeps it. `KnownTracks.Merge` makes FH tracks the file's at
  each start (since 4.18.9 no user tracks; 4.24.0's FH4/FH5 Added are the exception). Sessions/Compare/sharing in
  `Sessions/` (`SessionShares`, `ShareQueue`, `ShareWindow`). YouTube's OAuth client is the `YOUTUBE_CLIENT` secret.
- Widgets: Core's `Widget` only; block widgets read `AnalysisApplet.Current`.

## Test fixtures and tools

- DaisysDev / DaisysDevX (`%TEMP%\DaisysDevX`, FH6, port 8123): copy the build's `modules\SimEffects\` in. Build the
  module's csproj (the app's build doesn't rebuild modules). Test race logs land in the real `ForzaSessions`: delete
  them.
- Fakes: `%TEMP%\xg\` (`fake_fh.py`, `fake_ac.py`, `fake_ir.py`); UIA helpers in `%TEMP%\sm\`, `%TEMP%\da317\`.

## Lessons

- UIA Toggle raises no `Click`: use `Checked`/`Unchecked`. Don't name a Window method `Show()`. A card's body must
  never hide itself.
- Edit with Python, not `sed -i`. The Bash tool collapses `\\` even in quoted heredocs: write regex scripts with the
  Write tool.
- `strings.py --prune` reorders and drops keys: add new keys to `en.json` by hand (HEAD's plus yours).
- PowerShell 5.1 mangles `"` in `git commit -m`: use `-F file`. Stage only your files (another session shares the
  index).
- A HID write to the Fanatec base must never block (overlapped, 250 ms, `CancelIoEx`).
- Moza (4.27.1, a friend, Pit House closed, FFB through ForzaWheel): the Wheel connecting killed FFB until game + app
  restart. Cause inferred (no Moza here): `Show` wrote every frame and read 256 B of the base's answers a second;
  now `SerialLink.Drain()` (ClearCommError, no wait) before each update, 50 ms minimum gap; Refresh = `LookAgain`
  (no `GameControllers.RefreshAsync`). If it still happens: try without the mode write, or another rim id (21).

## Waiting on the user (`docs/UNTESTED.md`)

Real hardware (shakers, Arduino, Fanatec/Moza LEDs, Govee) and Analysis in real games. Open: Position without Lap; the
Trace's "Both pedals" marks.
