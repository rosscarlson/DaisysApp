# Session notes: SimEffects

Read only when working in this folder. Current state and lessons; history is in git and `CHANGELOG.md`. Keep under ~8 KB.

## 4.24.0: Track Manager (written 2026-11-28; not built, not committed)

- **Asked (2026-11-28):** a Track Manager window listing every track with its details. The last race raced can be
  renamed or added until the next race; any race can be marked correct at any time. A race on an unknown track pops
  something up with a sound. Export the changes so the user can import them on their PC and pull them into the
  project. Only races recorded from that moment on; **FH4 and FH5 only** (FH6 is being finished: nothing in it
  editable). Buttons: SimEffects Analysis' page, and Analysis' top right next to Share. Version 4.24.0, including the
  day's FH6 work. **Don't build, commit or publish yet**: the user first reports more track-name fixes.
- **Files:** new `Analysis/TrackManager.cs` (`RaceInfo`, `TrackReport`, rules, `TrackReports.json`, Export/Import
  `DaisysApp.TrackReports`), `Analysis/TrackManagerWindow.cs`, `tools/track_reports.py` (lists exports; `--apply`
  adds new tracks and roads to Tracks.json/Routes.json; round-trips both files byte-for-byte, tested on copies).
  Changed: `LapTracker` (`Raced` event, `firstLength`, `Add` makes a `Track.Added` in FH4/FH5), `LapStore.MoveRace`,
  `KnownTracks.Merge` (keeps Added; no position claims for them; claimed → Added false), `TrackRoutes.SetLocal`
  (drivers' roads), `AnalysisSettings` (`Track.Added`), `AnalysisApplet` (wiring, popup, `Driver`), `SessionsView`
  (icon beside Share), `UploadsView` (Uploads card header), `Analysis/README.md` (Track Manager section, Code rows),
  `lang/en.json` (36 keys by hand), CHANGELOG 4.24.0, README version line, `Directory.Build.props` 4.24.0.
- **Decisions:** `Since` = 2026-11-28 16:19 -05:00. "Last race" = the last kept in any game (an FH6 race after it locks
  the FH5 one). Rename to an existing name moves the race (laps, record, log) onto that track. Rename to a new name
  makes a driver's track at the race's start with its road, so the developer decides about the file's names. Back to
  the app's name means no report. The popup is a sound, a notification, and the window opened `ShowActivated=false`
  at the race's end (not mid-race, so the game keeps focus), shown in the taskbar. Export carries the driver's name
  (Session Analysis' Driver). Added tracks keep their `Found` into the file, so Merge claims them by it.
- **Next:** add the user's track-name fixes (Shirakawa and 10 roads done; Legend Island to drive). Then build the module and the app and check the window, the popup over a
  game, Merge keeping Added tracks across a restart, and Export→Import→`track_reports.py`. Then commit and release
  when asked (a GitHub release only if asked).

## FH6 tracks (4.23.1b–i on the LAN; 16:04–16:48 fixes only in the 4.24.0 worktree, 2026-11-28)

- **Road rule** (`TrackRoutes`, `Routes.json`: 77 roads, 20 m cells, ±2 reach). `Better` moves a race when its own
  road is under 50% and another's is 90% or more (finished: min of on-road and road-driven); ties go to the nearest
  start. Kept races are re-checked whenever `Stamp` changes (`RoutesChecked`).
- **Laps never count** (4.23.1c): they only say lap race (2 or more) vs sprint; lap races keep their whole laps.
- **Labels one off:** Tracks.json's 10-30/10-31 names often sat on a neighbour's grid. Fixed by the user's drives:
  - Shimanoyama Sprint (d)
  - City Docks XC ← Taiyaki (e)
  - Taiyaki ← Nukabira (f)
  - Nukabira ← Mt. Haruna (g)
  - Mt. Haruna ← Norikura (h)
  - Norikura Skyline: a new entry and road (i)

  A rename keeps `Found`, so races follow. A race at a grid with no track isn't kept (its log stays).
- **16:04–16:48 (rig-2026-11-28h, all recognised but one):** roads added for Shinjuku Gyoen XC, Shimanoyama Charge,
  Airfield Trail, Hokubu Trail/Circuit, Sunflower Charge, Daikoku Chase, Rainbow Bridge, Narai-Juku (one 2.4 km lap,
  55 s) and Shirakawa. Shirakawa wasn't kept: its entry sat on Oka XC's grid; now at its grid (1306, 120, 300), Laps 2.
  Python replay of `Rerouted` (`%LOCALAPPDATA%\Temp\da-route-an\replay.py`, no build): only 11-25 15:19 moves
  (Shimanoyama Charge → Shinjuku Gyoen, 100%), which settles that pair. Left to drive: Legend Island (the road one, 4
  laps, 4282,-5365; not the Trail or the XC). Server agent to relabel: the Goliath (19183dc11fb631ef, as Legend
  Island Trail) and today's 13:01, 13:25, 14:01 and 14:44 races.
- **Tools:** `%LOCALAPPDATA%\Temp\da-rig\rig.py run …` (prompt4 → promptN; output in `D:\Temp\rig-2026-11-28X`; next i,
  prompt11). `routeharness` takes log dirs and prints moves. `cmpr.py` compares roads.
- **LAN release:** edit the JSON (Python, CRLF kept), build the module and run the harness, update the docs, commit,
  `.\build.ps1 -Lan`, `git push origin HEAD:main`.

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

## Waiting on the user (`docs/UNTESTED.md`)

Real hardware (shakers, Arduino, Fanatec/Moza LEDs, Govee) and Analysis in real games. Open: Position without Lap; the
Trace's "Both pedals" marks.
