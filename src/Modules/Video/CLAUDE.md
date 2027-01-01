# Session notes: Video

Past work on this part of Daisy's App (Claude Code reads this file only when it works in this folder). Entries touching several modules are in each one's notes. All released unless said; git and `CHANGELOG.md` keep the details. Keep it short: condense what's done.

## Latest

- **4.35.1s:** "already in use by another copy" with no copy: softcam's `scCreateCamera` fails while its shared memory exists, and a program that only *loaded* the filter (Discord)
  keeps it. `CameraTakeover` carries on in it if its heartbeat is still for 0.6 s (the size stays: receivers sized their buffers by it). Harness `%TEMP%\da-cam` (`t.sh`, `t6.sh`).
- **4.27.2 (asked 2026-12-01: Record overlays off also hid them from Discord's stream; keep them for Discord, out of
  the file only):** 4.21.11's `WDA_EXCLUDEFROMCAPTURE` dropped (`ScreenRecordings.UpdateOverlays` never hides now;
  `KeepOut`'s own Hide-from-capture still works). `WindowCapture.cs`: Windows.Graphics.Capture by raw COM vtables (no
  SDK projection), Win11 only (`IsBorderRequired` false, `IsCursorCaptureEnabled` = Cursor); the window's picture put at
  its DWM bounds on a monitor-sized canvas, so crop/cameras are unchanged. `Recorder.Loop` picks every 250 ms
  (`Underneath`): App source = its window; Monitor/Region = the foreground window if it covers the area (not ours);
  else duplication (overlays in). A window that fails isn't retried. Tested: a harness got a WPF window's picture
  (Open, Next, 2560x1440 canvas). Not tested: a real recording/game, HDR, Discord.
- **4.18.12 (asked 2026-11-20):** Settings → Video → Recording's profile fields in an `Expander` (`ProfileEditor`,
  collapsed; New opens it); `Profile_Edited` only previews (note, max box) and enables `SaveProfileButton`;
  `SaveProfile_Click` → `Apply(p)` + save; Reset (ConfirmButton, all profiles) at the bottom. Tested in DaisysDev via
  UIA (collapsed, expanded, an edit enables Save, Save writes `VideoProfiles.json`).
- **4.18.4 (2026-11-18: the friend's logs, DESKTOP-QTNJDH2, two 5120×1440, DISPLAY1 main at 0,0, DISPLAY2 above
  at 0,-1440):** (1) recording DISPLAY1 failed 0x80070057 at `Hub.Join` → `DuplicateOutput`: Mini Mirror's own
  duplication of it. Now `Hub.Join` claims the monitor (`claimed`, lock-free `Running`), calls
  `MiniMirror.MonitorCapture.Yield` (sets `yieldRequested` under `dupLock`, waits ≤1.5 s for `duplication` null), and
  Mini Mirror's `TryInitialize` joins the hub (`Join`, `JoinedFrame` via `ScreenCapture.NextPicture`) and goes back to
  its own when `Alone`. (2) Record's monitor list sorted by place, so "Monitor 1" was DISPLAY2: now the DISPLAYn
  number. (3) Slow mirrors with FH5 + overlays: captures 40 ms–3 s each and "WPF behind" 5/s; now see-through windows
  (mirrors, Core widgets, FPS overlay, title badges) in software (Core 0.67 `RenderPace.Software`) and capture
  devices `SetGPUThreadPriority(7)` (`GpuPriority`; succeeds without admin here). (4) A monitor off overnight (1024×768,
  stuck) put DISPLAY1 on GDI until restart: a display change now clears GDI. Tested in DaisysDev (one monitor, HDR):
  mirror on DISPLAY1 + Record → recording 21 s 60 fps, mirror 64/s from Video's capture, own capture back after;
  mirror drawn right in software. Not tested: a game loading the GPU, the GDI reset, two monitors' numbering.
- **4.16.3 / 4.17.7 (a friend's slow mirrors with SimEffects' overlays):** `MirrorWindow.OnFrameReady` BeginInvoke at Render,
  newest wins; `MirrorCompositor` holds `HighResTimer`; logging (`Mirror X shown`, 15 s line, Core `RenderPace`, "WPF
  behind" < 30/s, `FrameHook.Report`). If WPF behind: non-layered mirrors (`SetWindowRgn`), overlays not hooked every frame.
- **4.16.0:** the quality profiles moved to Core (`Shared/Video/VideoProfiles`, `VideoProfiles.json`, Core 0.64) for
  Plex → Scanner's transcodes; `GamingSettings.Profiles` is now `VideoProfiles.All` (JsonIgnore), `Load` touches it
  first so Gaming.json's old list is read before it's saved without it; `Save` saves the profiles too; 1080p and
  720p added (also to a migrated list). Tested: migration in a test copy (High/Medium/Low + 1080p/720p). Not
  tested: editing a profile in Settings, recording after the move.
- **3.37.16:** Recording's shortcuts button is Core's (`WebcamShortcutsButton`, badge checkbox via `extra`; its list
  skips bindings not added yet); Settings' `ShortcutWarning`/`FailedHotkeys` gone; camera hide matched by
  `ControllerButtons.Same`; Mini Mirror's `SelectionKeys` on Core's `HotkeyManager` (not tried after the change).
- **3.37.15:** Mini Mirror's mirror/group shortcuts are Core's `HotkeyWindow.Button`; controller buttons by device id (Core). Not tried on the rig.
- **3.37.10:** a region recording asks for the region every time (`GamingService.StartRecording(source, picked)` → `RegionSelector.Pick`, `pickingRegion`; `SelectorWindow.Closed` → `finish(null)`). Not tested: dragging a region then recording.
- **3.37.0:** Record card icon buttons; Record Monitor/Region/App shortcuts (`Gaming.RecordMonitor/…` → `ToggleRecording(CaptureSource?)`); webcam shortcuts in Core's `HotkeyWindow` (6 rows, bubble checkbox in `Extra`); a region's recording opens its folder on stop. Not tested: recording by the new shortcuts.

## Mini Mirror (condensed)

- **On / off (3.12.2):** `MiniMirrorData.Enabled`/`OnOffShortcut`, `SetEnabled` (off closes every `MirrorWindow`, other bindings `Enabled = false` but listed), `OnOffHotkey` = "MiniMirror.OnOff" (also in `RegisterHotkeys`' Replace list, same handle). Key test fixture: `%TEMP%\mmtest\key.py` presses Ctrl+Alt+Shift+F19/F20.
- **Process Watcher (3.18.4, 3.18.6):** `MirrorDefinition.Programs`/`MirrorGroup.Programs`, `MiniMirrorData.OnByProgram` (saved); `programTimer` 2 s → `CheckPrograms`; by hand clears `OnByProgram`. Card: `FillPrograms`, Add / Select App, `SetPrograms(list, text, owner)`. Not tested: the hand override, a group's list.
- **Capture on a friend's PC (DESKTOP-QTNJDH2; 2.6.x, 3.18.5, 3.24.4):** `MonitorCapture.CheckStall` GDI probe, 8-bit then GDI fallback, `CaptureDiagnostics`; on E_ACCESSDENIED (secure desktop) the D3D11 device is kept (`deviceLuid`), `NotNow` only retries the duplication, `retryMs` 0.5 → 5 s; one Info line per refusal spell. Not tested: the refusal path itself. 3.18.5's lock/unlock is for that PC to try.

## Other (condensed)

- **3.7.0:** `GamingSettings.WebcamOn` → the webcam restarts at start without sound; the relay's source defaults to `AudioRelay.MainPlayback()`. Not tested: the restart (would take the user's camera).
- **3.8.x Fire TV (removed in 3.8.6; in git at v3.8.0–v3.8.5).** Lessons: Fire OS 8.1.8.5 re-enables packages at boot; `disable-user` mostly holds; the launcher's ads can't be replaced; Private DNS cut the TV off.
