# SimEffects

*A module of [Daisy's App](../../../README.md): the SimEffects tab (since 3.2.0). Switch it on or off in Settings → General → Modules. Its code is in this folder; it's installed to `modules\SimEffects\` next to `DaisysApp.exe`.*

What SimHub does for a sim rig, rebuilt tool by tool as each is needed. Each tool is a sub-tab (and a sub-module that
can be switched off on its own):

| Tool | What it does | Guide |
|---|---|---|
| **Profiles** (since 3.18.0) | One set of profiles for the whole module, a profile per game and one for no game (since 4.17.17 a block each, with Activate and its Options and Modules folding away): the profile in use (the **Profile:** drop-down at the right of the sub-tabs, or a game starting) is the game every tool reads, once, and every tool's settings (whether each is on, and its own) | [Profiles/README.md](Profiles/README.md) |
| **Shaker** | A racing game's telemetry played as vibration to bass shakers (ButtKicker, Dayton Audio, AuraSound…) on your audio devices: effects for crashes, impacts, curbs, road feel, off-road, gear shifts, wheel slip, ABS, the rev limiter and the engine, each with its own volume and settings, a Level Wizard to set them by shortcuts while driving, a profile per game (Forza Horizon, Forza Motorsport, iRacing, ACC, and since 4.10.0 Assetto Corsa and AC EVO), meters, and shortcuts for every volume | [BassShaker/README.md](BassShaker/README.md) (folder ⚠ `BassShaker/`) |
| **Arduino** (since 3.5.3) | Your Arduinos, each on its COM port with SimHub's sketch (as SimHub's Arduino setup left it, since 3.5.6) or the DaisysSim sketch, and what's wired to each (its **features**: gear and shift lights now; more kinds later, as plugins). The sub-tabs that drive a kind show while some Arduino has one | [Arduino/README.md](Arduino/README.md) |
| **Notify** (since 3.5.3; needs Arduino) | The Arduinos' lights: an 8×8 RGB matrix showing the gear (flashing over-rev) and 8 or 16 RGB LEDs as shift lights, with each car's redline found as SimHub does. Shown only while an Arduino has one of them | [Notify/README.md](Notify/README.md) |
| **Wheel** (since 3.5.3; Fanatec until 4.11.0) | The same shift lights on a wheel's rev LEDs: a Fanatec rim's (the ClubSport Steering Wheel RS's nine) or a Moza rim's ten (CS V2P, RS V2 and the other newer ones in your colours, the ES), the make picked | [Wheel/README.md](Wheel/README.md) |
| **Overlays** (since 3.33.0; the Input Overlay since 3.17.0, ForzaWheel's before) | Widgets over the game, made, edited and deleted in a list: **Inputs** (the pedals' and wheel's last few seconds as traces, with the speed), the **Dash** (a round tach, the gear and speed, TCS and ABS lights, after Forza Horizon's), the **Radar** (the cars round yours, fading in as one comes near; iRacing, since 4.18.14) and Analysis' blocks (Tires, Performance, Timing, Position, Leaderboard) | [InputOverlay/README.md](InputOverlay/README.md) (folder ⚠ `InputOverlay/`) |
| **Analysis** (since 3.23.1) | Your car, tyres and race (every game since 4.10.0: Forza Horizon 4–6, Forza Motorsport, iRacing, Assetto Corsa, ACC and AC EVO; Forza Horizon only before) as blocks, each of which is an overlay (on Overlays since 3.33.0) showing the rows you tick (Performance's graphs, and Timing and Position in large type for driving, since 3.24.0; a tile per track with each class's best, since 3.24.2); every lap kept by track, car and class (a track named by the game, or in Forza Horizon known by where its races start and how long a lap is, named by you the first time), with best laps, every lap and the tracks | [Analysis/README.md](Analysis/README.md) |
| **Recordings** (since 4.20.0) | A session's telemetry and its video recorded as you play (**Record**, right of Play), then played back as if the game were running, every tool reading it, to tune the effects while watching | [Recordings/README.md](Recordings/README.md) |
| **AmbiLight** (since 3.9.0) | What's on your displays (the ones you tick) on Govee lights behind them, as Philips' Ambilight: each zone of the light placed and sized over the screens, down to a segment each; lights found by name and tested before adding | [AmbiLight/README.md](AmbiLight/README.md) |

Settings: `%APPDATA%\DaisysApp\BassShaker.json` (Shaker), `Arduino.json`, `Notify.json`, `Fanatec.json` (the Wheel's), and
`SimLights.json` (the shift points and each car's redline, shared by Notify and the Wheel), `AmbiLight.json`, `InputOverlay.json`, `Analysis.json` (and its laps, `AnalysisLaps.jsonl`), `SimRecordings.json` (Recordings' volume and loop; the recordings: `%LOCALAPPDATA%\DaisysApp\SimRecordings\`), `SimProfiles.json` (the profiles, with each tool's settings in each); `SimEffects.json` remembers
which tool was showing. Log: `SimEffects-<date>.log`. Settings → SimEffects has a page for the Shaker (its Test level, since 3.7.0); everything else is on the tab.

**Shared by the tools:**

- **Telemetry** (`Telemetry/`): each game's reader, and `TelemetryHub`, one reader per game and port. Since 3.18.0
  every tool reads the profile in use's game through `Profiles/SimData.cs` (`SimData.Open()`): read once, the same
  frames for the Shaker, the shift lights and the Overlays, and a new game for all of them when the profile
  changes. A new tool reads the game by opening it there.
- **Profiles** (`Profiles/`, since 3.18.0): see [Profiles/README.md](Profiles/README.md). A tool takes part with
  `SimProfiles.Register` (its settings object, the properties kept per profile, its on / off, what to do when another
  profile is put in) and calls `SimProfiles.Saved(this)` from its settings' Save.
- **Car names** (`Telemetry/CarNames.cs`, since 3.24.0): Forza's cars by number for Horizon 4, 5 and 6 and Motorsport
  7 and 2023 (`Telemetry/Cars.json`, built from the community's car ordinal lists, embedded in the DLL), for the game
  the profile's Version names or the one running. Every tool's car name (Notify's redlines, Analysis) comes from it.
- **Paused** (since 3.24.0): while the game is paused (frames still coming, not driving) the shift lights, the Input
  Overlay and Analysis hold what they showed; the Shaker goes quiet, as before.
- **Widgets** (since 3.24.2): Analysis' and the Shaker's draw their own card (`OverlayFrame.cs`): little padding, and
  the edit strip in rows (since 3.24.3): Background (how see-through), On top, Click through and Title (where
  there's one), Done and Delete at the bottom right. A tool's widgets show only while the tool is on and the profile
  plays (Core's `Widget.Showing`, since 3.24.3; before, only Stop hid them): off or stopped, they hide, and come back
  with it (the Input Overlay already went off).
- **Status lines** (since 3.24.3): a tool's line about the game says nothing while the game isn't sending (no more
  "Waiting for … on port …"); the **Play** button's colour says whether the profile's game is running (see
  [Profiles/README.md](Profiles/README.md)).
- **Shift lights** (`Lights/`): where to shift and what the lights show, worked out once for Notify and the Wheel
  (see [Notify/README.md](Notify/README.md), "Shift points and redlines").

**Code:**

| File | |
|---|---|
| `SimEffectsApplet.cs` | The tab: an `AppletGroup` from DaisysApp.Core with its sub-tabs (Profiles first) and the Profile drop-down at their right (`HeaderRight`); loads the profiles before any tool is made; makes the `ArduinoHub` the Arduino and Notify tools share, and shows Notify only while an Arduino has its lights (`ShowTool`) |
| `Profiles/` | The profiles, the module's telemetry (`SimData`) and Auto Start: see [Profiles/README.md](Profiles/README.md) |
| `InputOverlay/` | Overlays (⚠ the Input Overlay's folder): see [InputOverlay/README.md](InputOverlay/README.md) |
| `Analysis/` | Analysis: see [Analysis/README.md](Analysis/README.md) |
| `Recordings/` | Recordings: see [Recordings/README.md](Recordings/README.md) |
| `OverlayFrame.cs` | A widget's own card (`IOverlayPlace`: Background, Title), and `Make`: Core's `Widget` with it, its strip stacked and without Opacity (`opacity: false, stacked: true`), its options |
| `SimUi.cs` | The module's own pieces for the Arduino, Notify and Wheel tabs (the rest is Core's `Shared/Ui`) (cards, headers, slider rows, fields, the ON / OFF chip, Confirm? buttons, two scrolling columns, a board's status light, the colour picker of Notify and the Wheel) |
| `Telemetry/Telemetry.cs` | `Game`, `Games` (titles, which use a port, the programs each runs as, their reader), `TelemetryFrame` (the same for every game: speed, RPM, throttle, brake, clutch, handbrake and steering (since 3.17.0), gear as the game counts and `GearNo` (-1 R, 0 N), the car's id and name, iRacing's own shift-light RPMs, accelerations, wheels; Forza's car and race data since 3.23.1, `HasRace` and after; since 4.10.0 every game's, with the track, the session and its flags: `TrackKey`, `Sessions` and after), `SessionKind`, `ITelemetrySource` |
| `Telemetry/LiveBridge.cs` | (4.33.0a) The game's telemetry for other modules (Core's `SimFeed`, the ButtonBox's widgets): read through `SimData` only while one wants it, ≤ 60 frames a second; iRacing's Relative from each car's estimated time |
| `Telemetry/TelemetryHub.cs` | One reader per game and port on its own thread while some lease is open; `Open` hands out a lease that reads like a source (the newest frame each time) |
| `Telemetry/ForzaSource.cs` | Forza's Data Out over UDP: the sled (232 bytes, with the car's number, class, PI, drivetrain and cylinders at 212–228) and the dash at 232, or 244 in Horizon (Horizon's CarGroup at 232); since 4.10.0 Motorsport (2023)'s TrackOrdinal (327) and its class letters; the newest packet only |
| `Telemetry/IRacingSource.cs` | iRacing's shared memory: header, variable list by name, the newest of its buffers; redline, idle, the shift lights (`DriverCarSL*RPM`) and the player's car (`CarPath`, `CarScreenName`, and since 4.10.0 `CarClassShortName`) from the session YAML; since 4.10.0 the race data (`Race`: the session, laps, times, place, flags, the line from speed and heading) and the track (`ReadTrack`, WeekendInfo) |
| `Telemetry/CarsAcross.cs` | How far each of iRacing's cars is to the side of yours, for the Radar (since 4.20.1; `IRacingSource.Near` reads the arrays): its steering against its class's usual at that place (half counted) and yours the same way, set right by the spotter, shown as a spring |
| `Telemetry/CarNames.cs` | Forza's car names by number per game (`Cars.json`), `Edition` (the game being read: "FH6"…, since 4.10.0 also "iRacing", "ACC", "AC", "ACEvo"), the versions a profile can pick; since 4.10.0 `Number` (a car's or class's number from the game's name for it) and `Pretty` (a game's id as a name) |
| `Telemetry/AccSource.cs` | ACC's shared memory: the physics page (field place × 4), the graphics page's status, the static page's car model; since 4.10.0 also Assetto Corsa's and AC EVO's (`Kind`; EVO's own graphics and static pages), and their race data (`RaceAc`, `RaceEvo`: the session, laps, times, place, flag, the car's place in the world; `ReadStatic`: the track) |
| `Telemetry/Stint.cs` | (since 4.10.0) The run's clock and distance for the games that run sessions (Analysis' race clock), and laps counted at the line where the game doesn't |
| `Lights/` | The shift lights' logic and cards: see [Notify/README.md](Notify/README.md) |
| `AmbiLight/` | AmbiLight: see [AmbiLight/README.md](AmbiLight/README.md) |

The project references DaisysApp.Shared (audio devices, with NAudio), Vortice's Direct3D 11 and DXGI (AmbiLight's screen capture) and `src/DaisysApp.Controllers` (Input Overlay's controllers and the Wheel's Refresh, the list every module shares; ForzaWheel's `InputRef.cs` and `Capture.cs` linked in). Translations in `lang/`.
