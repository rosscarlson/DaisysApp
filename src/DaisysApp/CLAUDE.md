# Session notes: the app (shell, Core, app-wide)

Notes on the shell, Core and app-wide work (hotkeys, widgets, title bubbles, the rig's crash hunts). Entries touching
several modules are in each one's notes too. All below is released; git and `CHANGELOG.md` keep the details. Keep it
short (under ~8 KB): condense what's done.

## Latest

- **4.31.0 (2026-12-13, asked: a general Status overlay in Core, its card under Audio, volume / mute / play-pause
  first, 3 s, colours as the FPS overlay's but rounded):** Core 0.69 `Shell/StatusOverlay` (API, settings, a `Widget`
  with `card:false, clickThrough:true` hidden by `Showing` between statuses, body faded), `StatusKeys` (LL keyboard hook
  on its own thread, looks only; volume read from the default render endpoint, shown at once then followed 0.5 s),
  `StatusSettingsView` (Test goes through the API). Started in App after the modules (not in a product). Decisions
  (mine): on by default, media keys on; next/previous/stop too; play/pause state unknown from keys ("Play / Pause";
  a module that knows passes it). PLEX's default device stays at 100% under injected volume keys.
  **4.31.1** (the user couldn't see it nor turn it on): made like any widget, `StatusSettings.Made` (replaces Enabled)
  set by Make Widget (`MakeWidget`: opens it in edit), cleared by its Delete (`DeleteWidget`, strip or card); keys only
  while made. Test scripts: `%TEMP%\da-status-test` (UIA: pick the main window by name, the widget is a window too).
  **4.31.1a** (local, 2026-12-14; asked: shortcut keys on it; Devices' inputs on it, merged from the Device Widget):
  Core 0.70: `Show(glyph, text, detail, level, note, drawing)` (6-arg overload, the 4-arg one kept), `Shortcut`
  (from `Hotkeys.OnPressed`, `StatusSettings.Shortcuts`), `TextBrush`/`BarBrush`; the box is a `Viewbox` over the
  rounded card (sized to its content, so a device's taller status fits the same widget). Devices: see its notes.
  Not tried: a real shortcut (no keys sent). The app build doesn't rebuild modules: build the module's csproj too.
  **4.31.1b** (local; the user: Voicemeeter has PLEX's volume keys, the overlay said Volume 100% each time):
  `VoicemeeterRemote` moved from DaisysApp.Shared to Core (same namespace, `TypeForwardedTo` in Shared's
  `Voicemeeter/Forwarded.cs`, one lock round every call; the DLL allows one login per process, so a second copy in Core
  would fail its login: in DaisysDev, modules' old `DaisysApp.Shared.dll` did exactly that). `StatusVoicemeeter`:
  every Strip/Bus Gain and Mute before the key and every 40 ms for 600 ms, the first that moved shown (`Gain`, dB, bar
  −60..+12); remembered for a key that moves nothing; connected when the keys hook starts (the first login is slower
  than Voicemeeter's reaction). A debug line per volume key in the app log.
  **4.31.1c** (local, 2026-12-20; asked: a list of what it has shown, edited in place, beside the card's settings):
  Core 0.71 `Named(name, under, id)`; `StatusTexts` (StatusTexts.json: every title, word detail and note, a note under
  its title, a device's under its key; 400 at most, the edited kept), `StatusTextsView` (the list; its height follows
  the left column's). Numbers aren't kept as texts: an axis is named without its %.
  **4.31.1d** (local, 2026-12-20; asked: the overlay is boring, "Styles" to try, the old one "Standard"; branch
  `status-styles`, on top of `status-overlay`'s a–c): `StatusLooks.cs`: `StatusStyle.All` (id, name, own colours, maker)
  and a `StatusLook` each (Standard, Glass, Pill, Ring, Neon, Minimal); `StatusMeter` (animated level, painted by the
  look), `StatusIcon` (drawn volume and media icons, else the icon font). `StatusStylesView`: the tiles, live looks.
  `StatusSettings.Style`, `Styles` (each style's colours; the flat ones are the style in use's). Nunito Bold/ExtraBold
  in Core's `Fonts` (static: WPF can't vary a variable font). `tools/strings.py` rewrote other modules' en.json: keys
  added by hand. Scripts: `%TEMP%\da-styles-test` (`sheet`: every style × status to a PNG; `styles.ps1`: UIA).

- **4.27.0 (2026-12-01, the user and a friend: Devices' wheel jumpy after hours of a game, fine after a restart):**
  Controllers 0.3 `ControllerFeed`: each controller opened once, read on one thread ("DaisysApp-Controllers") at the
  quickest lease's rate, idle when no lease asked for 1 s; ForzaWheel (FFB lease: exclusive, `Keep()` for a stuck
  driver; the FFB reader is disposed by its lease, after the effects), Button2Key's DI part, Overlays, Devices, Capture
  read from it. Left on their own: Calibration (raw-mode device objects; UI-thread read now `TryEnter` 3 ms), FFB Test's
  vJoy open, winmm (`ControllerButtons`, Button2Key's joystick-API reads). Not proven on the rig (no wheel on PLEX):
  the cause was inferred (6+ readers per device queueing on `Gate` beside FFB, Calibration on the UI thread).
- **4.23.0 (asked 2026-11-28: updates for PLEX, GAMER11 and Yoga from the share, not GitHub; the user still clicks
  Update):** `Updates/LanUpdates.cs`. `UpdateService.CheckAsync` = GitHub + share, newer wins (same version: later
  `Published`/`Built`); the app stages the changed files in `%LOCALAPPDATA%\DaisysApp\lan-update`, the Update task
  (`--install-update`, `CheckAsync(staged: true)`) verifies the ECDSA P-256 signature (public key in the code; private:
  `%APPDATA%\DaisysApp-Build\lan-update-key.pem`, only on PLEX so far: GAMER11 needs a copy to push) and each SHA-256,
  waits for the app to close, renames old files to `*.old`, starts it with the Start task. Rule: same version and no
  build.json (a release) → not offered. Share: `\\PLEX\Array\Temp\build` (Z: on GAMER11 isn't visible to the elevated
  task: UNC). Modules built with Major.Minor.0 (deps.json carries the version), no commit hash in versions,
  ContinuousIntegrationBuild: two builds of the same code were byte-identical; 4.23.0 → 4.23.1 with Template changed =
  2 files (exe + Template.dll). Tested end to end on a DaisysDev copy with Limited test tasks and
  `DAISYSAPP_LAN_BUILDS` (staged, swapped, restarted in ~4 s, "Updated to 4.23.1", then up to date; a re-signed-less
  manifest refused). Not tested: the rollback, the elevated task reading UNC on a client (the app stages, so it doesn't).

- **4.18.11 (asked 2026-11-19: Notepad froze ~5-20 s on every Copy/Cut on the Plex PC):** WPF's
  `Clipboard.SetDataObject(text, true)` = OleSetClipboard (delayed rendering) + OleFlushClipboard. Chrome Remote
  Desktop's host (`remoting_desktop`) opens the clipboard on every change and holds it ~1 s waiting on our STA thread
  to render, so the flush failed after WPF's own 1 s of retries, and Ui.Copy's 10 tries made it 10-20 s (hang dumps:
  main thread in `CriticalSetDataObject`). Repro outside the app: WPF 1000 ms CLIPBRD_E_CANT_OPEN every time, Win32
  0-3 ms. Ui.Copy now does OpenClipboard/SetClipboardData(CF_UNICODETEXT) itself (10 × 30 ms at most) and logs the
  holder (`GetOpenClipboardWindow`) when it had to wait or failed. Notepad's picture copy is still WPF's `SetImage`
  (one try, ≤1 s). Not explained yet: the typing lag in Notepad and AI's input box on that PC (UI thread idle-fast).
- **4.17.28 (asked 2026-11-17 after 4.17.26's flood killed Plex: audit everything that retries for ever, add limits
  with a log line or a popup by severity):** Core 0.65 `Shared/Network/RetryGuard` (waits doubled to a cap; Warn after
  N in a row, a notification if `notify`; `budget` tries in 10 min → Paused until Reset). ServerLink: one guard for
  every connect (5 s→5 min, budget 30, notify; a connection closed within 30 s counts as a failure; Succeeded after
  30 s up; Reset on SetUp/ForgetKey/Forget). KeptChannel and ServerSync back off to 5 min, reset after a channel
  lasted 60 s. Zabbix (30 s→10 min; Refresh = `now`), HA (5 s→5 min, reset after 60 s up), Plex Now Playing
  (10 s→2 min), ApiAgent (8 limit waits), ButtServer's UDP finder (no spin). Left as they were (bounded, local or
  by hand): iRacing (4 tries), updates (Attempts), YouTube uploads (5), LibreHardwareMonitor (15 s, localhost),
  Arduino (15 s, COM), Govee (200 ms on a socket error, UDP), AI remote (by hand), Support's pings (the user's rate),
  ShareQueue (a minute; through ServerLink's guard). Harness in Temp (`retryguard-test`).

- **4.17.10, 4.17.13 (asked 2026-11-14: browser-like back / forward, mouse buttons + Core Hotkeys; then "not the 2nd
  level ones": the installed app was still 4.17.2):** `Shell/TabHistory.cs`. A place = every checked, visible
  RadioButton styled "TabButton" (visual-tree walk, collapsed branches skipped), outer first, so modules' `SubTabs`,
  Audio's own tabs, Settings' pages and (4.17.15, asked: AI's sessions) closable tabs all count; Go passes places
  with a button no longer in the tree (closed) or equal to here. Noted on `ToggleButton.Checked` (handledEventsToo) at Background priority (tab-then-sub-tab is one
  place); max 50; Go re-checks them in order, `going` set. Mouse: `PreviewMouseDown` XButton1/2; WM_APPCOMMAND by an
  HwndSource hook (WPF's BrowseBack binding never fired), skipped within 500 ms of a press. Hotkeys `App.Back` /
  `App.Forward` (unbound). Tested in DaisysDev with `%TEMP%\navtest\nav.ps1` (UIA selects, posted WM_XBUTTON).

- **4.0.0 (2026-11-03 audit, Core 0.55):** status in `docs/AUDIT-2026-11-03.md`. `RunningPrograms.Watch` delivers on
  the watcher's UI context, never twice at once; `DeviceChanges`' window made on the UI thread; `JsonStore.Save` via
  `.tmp`, `SaveSoon` flushed on exit.
- **4.30.0 (shortcuts broke when Windows renumbered the controllers):** `IJoyConfig.GetConfig`/`SetConfig` took a plain
  `byte[]`, which COM interop passes as a SAFEARRAY: E_INVALIDARG on every real controller since 3.37.15, so all were kept
  by number. `MarshalAs(LPArray)` fixes it. `Hotkeys.LookForNumbered` upgrades bindings that are off too
  (`ControllerButtons.LookAsync`, one look); a rescan calls `Joystick.ConfigChanged` first, as winmm keeps old numbers.
  `ShortcutsPage.BuildControllers` → `Hotkeys.MoveController`. Bindings of a profile not loaded move when it's loaded.
- **3.37.16 / 3.37.15 (Core 0.54 / 0.53):** every shortcut button is `HotkeyWindow.Button`; controller buttons kept by
  DirectInput instance ("Controller <OEM> Button N {guid}", `ControllerButtons.Same`/`Describe`, `Hotkeys.Upgrade`).
  A view built before its service registers gets null from `Hotkeys.Find`. GetConfig on real pads: `docs/UNTESTED.md`.
- **3.32.0:** Core `Widget`: **Background** slider (`IWidgetPlace.Opacity`, the background's only), **Click through**
  (`IWidgetPlace.ClickThrough`; Ctrl+Shift held catches clicks), strip hit test `OnControl`. Green logo; `TrayIcon`
  idle blue from it.
- **3.30.0 (another AI's duplicate-code audit):** Core 0.52 `Shared/Ui`, `Sizes`, `ConnectionForm`, `GroupGrid`,
  `SessionLog`, `Win32/`, `Shell/TabGroups`; Controllers 0.2 `InputRef`, `Capture`, `Actions/`. Lesson: a scripted
  `Ui.X` → `NetUi.X` hit the wrapper itself (stack overflow only a run showed).
- **3.26.8:** Core 0.51 `Shared/Audio/AppAudio` (no packages; Core Audio COM list, winmm play/record, `AppAudio.json`)
  + `AudioSettingsView`. Lessons: create the enumerator by CLSID (NAudio's [ComImport] wins the cast); System.Speech
  reads Length/Position/Seek of its stream.
- **3.26.2:** Core 0.48 `Shared/Network/Pings.SendAsync(address, timeoutMs, maxAgeMs)` shared by Performance and Support.
- **Idle audit (2026-10-29, answered from the code):** biggest idle costs: Performance's per-process PDH every 10 s,
  Video's ETW frame counter (`LogHistory` on by default), `ControllerButtons` 25 ms poll while a button is bound, LHM
  every 2 s. **Offered, waiting:** measure them on the rig.
- **3.25.3 / 3.24.6:** `DaisysApp.Controllers` lists controllers once (`RefreshAsync`, `RefreshButton`), Core 0.46
  `Rescan`; Core 0.44 `ControllerButtons.DirectInput` is the one lock for every DirectInput call.

## Reference (condensed)

- **Hotkeys (3.5.0, Core 0.33):** `Shared/Hotkeys/Hotkeys.cs` (`HotkeySpec`, `Hotkeys.Add` → `Hotkey`,
  `Replace(prefix, items)`, `Suspend()`, one `HotkeyManager` + controller listener, warnings in the adding module's
  log), `HotkeyWindow` (+ `Button`, 3.37.15), `ShortcutBox` (give it a `Hotkey`; `ClearFirst` in windows);
  Settings → Shortcuts is `Shell/ShortcutsPage.cs`. Storage stays in each module's settings via Get/Set. 3.37.14:
  **Also:** a row per clash (`ShortcutBox.Brief`). Controller buttons by instance since 3.37.15 (above).
- **Confirm? (3.5.0, 3.17.2):** `Shared/ConfirmButton.cs`: `Make`, `Arm`, `ArmIcon` (red ✕). Kept as dialogs: end
  Windows process, Realtime, busy AI tab close, Storage Delete now…, ForzaWheel import replace.
- **Widgets (3.7.0, 3.17.2, Core 0.35/0.41):** `Shared/Widgets/Widget` (`Aspect` via WM_SIZING, edit strip via
  WM_NCHITTEST, `MakeText`/`MenuItem`/`Offer`/`Menu`, `DeleteButton`, `ListCard`); B2KR's `PopOutWindow` is one.
  4.6.8: every strip in rows (`stacked` ignored); a new widget (`Width <= 0`, strip) starts `ClickThrough`. 4.18.10: modules leave a new place's size 0 (Performance, Zabbix pre-sized it, so never got it; Zabbix host's 260×190 is its `firstSize`).
  4.19.0 (asked: no overlay could be right-clicked): `WidgetRightClick` edits a click-through one on a right-click (WH_MOUSE_LL
  on its own thread, only while the pointer, shown, is over one: the 100 ms timer). Click-through stays the default.
  4.15.2: every widget not clicking through rests on the 1-alpha `CatchBrush` (card or not; before, card-less ones
  caught right-clicks only where their body drew), and so does a click-through one while Ctrl+Shift is held.
  4.18.8 (asked: a widget at the screen's bottom hid its strip): strip above (`PlaceStrip`) when it won't fit below
  in the monitor's work area (`StripAboveFor`); edit grows upward, `SaveBounds` takes `grownPx` off the top; WM_MOVING
  places it from the pointer (`grabY` at WM_NCLBUTTONDOWN): Windows builds each proposed rect on the last one as
  changed, so offsetting proposals drifted. Tested in DaisysDev with a real drag.
- **Title bubbles (3.13.0, 3.18.2, Core 0.39):** `TitleBadges` (`Green/Amber/Red`, `IsRed`, `Badge.Open` =
  "Module/SubTab"; AI's always last), drawn by `Shell/TitleBadgeStrip`. Tray icon colour follows (`Shell/TrayIcon.cs`).
- **Update banner (3.23.2):** `UpdateService.CountBehindAsync` → " (N Behind)"; 0 on failure.
- **Switched-off modules:** the main DLL is loaded once for `[Applet]` metadata only; nothing else is created.
- **Core 0.42 (3.18.0):** `SubTabs.Right`, `AppletGroup.HeaderRight`. **Logs (3.12.9):** in Tools, `Log.Clear(name)`.

## The rig's crashes (GAMER11, 192.168.1.10, AI remote port 38863)

- **Fixed in 4.3.1:** the crashes (0xc0000374 after a controller drops) were a Windows bug in dinput(8).dll
  `DIHid_CheckHidList` (scans one past `g_phdl`'s end). Core's `DirectInputFix.Apply()` patches 13 bytes when its
  pattern matches once (log "DirectInput fix … patched"; "not needed" after a Windows update: check the new code).
  Found with full page heap + WER dumps (`%TEMP%\da-pageheap\`).
- Logs come as the app's export zip (Tools → Logs); a read-only Claude session on the rig can read its logs.

## Lessons

- Local builds pick up OneDrive's `*-GAMER11.cs` copies: `dotnet build DaisysApp.sln
  -p:CustomAfterMicrosoftCommonTargets=<file with Compile Remove="**/*-GAMER11*.cs">`.
- Posted WM_LBUTTONDOWN/UP don't reach WPF's mouse handling; a real click needs `SendInput`.
- Dialogs opened by a UIA call draw white; a harness's second `ShowDialog` needs an explicit `ShutdownMode`.
- Tree walks from a hit test or `OriginalSource` must handle `Run`/ContentElements (use the logical parent).
- Bash heredocs with many quotes fail in this harness: write Python scripts with the Write tool and run them.
