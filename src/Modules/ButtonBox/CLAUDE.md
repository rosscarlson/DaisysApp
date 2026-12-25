# Session notes: ButtonBox

Read only when working in this folder. Keep it short.

## Where things stand (2026-12-24)

- **The box:** the user's ESP32-S3 button box (hardware, firmware and wiring: `D:\OneDrive\Code\Windows\ButtonBox`).
  Firmware `firmware/buttonbox` there (TinyUSB, PID 0x8271; the variant's 1001 is skipped here), the round knob's
  `firmware/knob` (CrowPanel, on USB since 4.32.0e; `Firmware\knob.bin` + `KnobSync.BundledFirmware`).
- **Design (why pictures):** DA draws everything the box and knob show (`KnobPage`, `TouchPage`, the widgets) and
  sends pictures, so the look lives in one place and the firmware stays simple; the tab shows the same picture.
  Button2Key's assignment code is shared (`DaisysApp.Controllers/Actions`, `ActionKind.Joystick`). Core's
  `SerialPorts` opens with `rts: false` (an S3's TinyUSB reads DTR off + RTS on as "reboot to the bootloader").
- **Pacing:** TinyUSB CDC drops bytes when its rx queue is full (while the box blits), so pictures go 2048 bytes per
  `more` (box 2.2+), the knob's 1024 per `more` (1.5+), and a ping every 5 s (12 s quiet: the box's test screen).
- **History in brief:** 4.29.1a the sub-tab; 4.29.1b–c the knob (profiles as pages, functions); 4.32.0d–h
  touchscreen pages, connect window, knob on USB, wording pass, ButtonBox commands (`:nextpage`, `:brighter`…;
  BindingWindow's `commands`; a changed BindingWindow needs every module's copy of DaisysApp.Controllers.dll);
  4.32.0j–m 4 pages per profile picked by push buttons 1–4, the **System** profile (by name, `IsSystem`; inputs do
  nothing; 3 pages: all, switches, knobs; knob 8 sends `tinv`/`kinv`), Export / Import .zip, directions the box's
  alone (firmware 2.5), **Off** closes both ports, Invert Knob in the gear window; 4.32.0n live marks on the face.
- **4.33.0k: more pages per push button.** `BoxProfile.MorePages[b]` holds button b's pages after `Screens[b]`
  (`PagesOf`, `SetPages`, `Page(b, n)`; not on System). `TouchSync.Sub` = which one; pressed again → next (no wrap),
  twice within 400 ms → first; `Step` walks all. The box still has 4 slots: another page of a button is drawn into
  its slot (LiveScreen diffs). View: `touchSub`, `PageList` (drag by grip, bin, click), pencil + **+** icons,
  `PageCaption` under the face's buttons, `TouchPage.PageName/DefaultName` ("Page 1.2").
- **4.33.0a (2026-12-24): the screen is a status screen of widgets** (the user: no touch buttons). Each page a grid
  (1–4 × 1–4, default 2 × 2; old 4 × 3 button pages become 2 × 2 in `Normalize`) of `PlacedWidget`s (kind, col, row,
  w, h) filling their cells. Widgets: CPU, GPU, RAM, VRAM, CPU cores, Disk, Network, Temps (1 × 1); Dashboard (2 × 2),
  Relative and Position (1 × 2); Inputs, G-force, Tyres, Laps, Fuel, Power (1 × 1). Data from **Core 0.73
  `Shared/LiveFeeds`**: `HardwareFeed` (Performance publishes its 1 s samples: nothing measured twice) and `SimFeed`
  (SimEffects' `Telemetry/LiveBridge` reads `SimData.Open()` only while someone holds `SimFeed.Want()`, ≤ 60/s;
  Relative from iRacing's CarIdxEstTime: `Racer` got `Distance`, `Est`, `EstLap`). `Widgets/LiveScreen` draws on an
  STA thread (WPF objects made there), only the page showing, while the box is connected or the tab is visible;
  diffs against what the box has per page, sends the bounding box as `tblit` (PackBits-like on RGB565), and draws a
  frame only when `BoxLink.LivePending` is 0 (box 2.6 answers `ok` after drawing): no backlog, no flicker. Firmware
  < 2.6: whole page via `timg` once a second. Hardware widgets 10 fps (values eased over the second, graphs slide),
  sim 30 (Relative 8, Position 5, Tyres 4, Fuel 2; `Key` skips a redraw when nothing changed). Measured: 1.5–12 ms
  a widget draw, 4–30 KB a full widget packed; a live 2 × 2 hardware page ≈ 0.3% of the PC's CPU (i7-8086K).
  The bottleneck is the box's SPI at 10 MHz (`spi <MHz>` in 2.6, NVS; untested higher).
- **Tested 4.33.0a** in DaisysDev without the box (not plugged in): pages live in the tab (hardware real, sim
  "Waiting for the game"), the editor (add / size / move / remove), every widget drawn with made-up race data in
  `%LOCALAPPDATA%\Temp\bbtest\render2` (sheet.png; also checks the pack round-trips through the firmware's decoder).
  **Not tried:** firmware 2.6 on the box (built, not flashed), `tblit` / `ok` for real, the sim widgets with a game.

- **4.33.0b (2026-12-25), asked:** a System **Tools** page first (others shift right) with knob 1 as brightness and
  its press the screen fully off; System always last; bind the box's inputs straight into other modules' bindings
  (SimEffects Shaker volumes) with a ButtonBox checkbox in the listen popup; the page name top left and the pressed
  binding's **Description** top right. Done: `BoxProfileStore.Upgrade` (System `SystemVersion` 1: Tools screen with
  `bright` widget, Knob1 `:dimmer`/`:brighter`/`:screen` with Descriptions); `Sort` puts System last; `BoxEngine`
  runs System inputs only while `ToolsShown` (TouchSync's Shown 0; box commands even when paused); knob 8 inverts on
  Shown 2/3; commands step 5 %. **Core 0.74 `Shared/Hotkeys/BoxInputs`**: values `"ButtonBox <inputId>"`, raised by
  `BoxEngine`'s Link.Input (`BoxInputs.Raise`), handled by Core `Hotkeys` like controller buttons (Hold/Released too);
  `Linked(id)` set kept by `Hotkeys.Apply` → the engine skips its action and its `map` line; `ShortcutBox` takes box
  presses while listening, ignores the box's own joystick (`JoystickName`), "ButtonBox only" checkbox while listening.
  `J2KAction.Description` + `BindingWindow.AskDescription` (Controllers). Widget pages have a 30 px header
  (`HeaderWidget`, `LiveData.PageName/Saying`, `LiveScreen.Say`); `Commanded` says box commands with the value
  ("Brightness 85%"; the input found by its last press time, not a race). `LiveScreen` sends nothing while ScreenOff.
  Tested in DaisysDev with a throwaway fake-input build: knob 1 dims and says it, press → Off, Master Shortcuts →
  knob 2 left linked and turned the Shaker master 80→70 %, link shown on the face, Description box in the popup.
- **4.33.0h: Star Citizen widgets.** `Widgets/ScFeed.cs`: the game's local gRPC (RSI SDK 5.0.4, `sc.game.telemetry.v1`
  `TelemetryStream`, 127.0.0.1:2942, h2c via HttpClient `RequestVersionExact`, `authorization: Bearer`, grpc-status in
  headers or trailers; field numbers from the SDK's types.proto, decoded by `Pb`); held by `ScFeed.Want()` like
  SimFeed (LiveScreen's `UsesSc`), `Fresh` = a frame in the last 2 s; "Connected" only after the first frame (the game
  opens the stream, then refuses a wrong passphrase). Passphrase: setting `ScPassphrase`, else `FindPassphrase`
  (user.cfg, attributes.xml `GameTelemetryPassphrase`: the attributes format is from community notes, unverified).
  `Widgets/ScWidgets.cs`: 7 dashboards (4.33.0i: `ScOnFootDash`, `Intoxication` parsed) + 28 1 × 1; 4.33.0j: `Level` (shields, hull, health: red < 33 %, yellow < 66 %), `Tank` (fuel: yellow < 30 %, red < 15 %), `ScOnFootDash.Low` (oxygen, food, water: yellow < 25 %, red < 10 %), `Alert` (text keeps only red/yellow) (`ScValueWidget` with a `ScFigure`), group "Star Citizen", ids
  `sc*`. Display only (RSI's developer terms: a display must never trigger a game action). Tested against the SDK's
  `sc-telemetry-mock` (`%TEMP%\bbtest\scmock`: Rust, `PROTOC=%TEMP%\protoc\bin\protoc.exe cargo run`; prints its port:
  set `ScPort` and `ScPassphrase` "bb-test-pass" in DaisysDev's ButtonBox.json). Not tried with the real game.
- **4.33.0g:** `EspFlasher` (ROM protocol, checked against esptool 5.2's loader.py / reset.py: 4 status bytes,
  0x400 blocks, SPI_ATTACH 8 zero bytes, SPI_SET_PARAMS 16 MB, otadata 0xE000 erased, MD5, RTC_CNTL_OPTION1
  0x6000812C cleared before the RTS reset); `Firmware/box.bin` bundled (2.6); Download = `FirmwareSource` (raw GitHub
  main) else the bundled copy; **not tried on hardware** (nothing plugged in here). `BoxProfile.Names` / `NameOf`,
  `TouchScreen.ShowName` (`WidgetCatalog.Top`), `BindingsWidget` (LiveData.Names via `LiveScreen.Set(..., names)`).
- **4.33.0f:** knob screen brightness: commands `:knobbrighter` / `:knobdimmer` / `:knobscreen` (settings
  KnobBrightness 80 / KnobScreenOff); `KnobSync.Push` sends `bright` / `screen` only to knob firmware ≥ 1.7
  (`sentLight`); System profile `SystemVersion` 2 adds knob 2 (if unset) and a `knobbright` widget at col 1.
  Knob 1.7 is NOT flashed yet (knob unplugged 2026-12-25; it's on USB, so DA's Update the knob (WiFi) can't reach it:
  esptool on COM7, see the ButtonBox repo's firmware/knob-viewer/CLAUDE.md).
- **4.33.0e:** All2Joy (`BoxProfile.AllJoystick`, the button moved into a row with Select App by `RenamePick`'s
  return): switches and knobs 1–40 in face order, page buttons untouched. The joystick (one, `joy 1`) is fixed in the
  firmware's USB descriptor (VID 303A PID 8271 "ButtonBox"), so its Windows identity never changes with the map.
- **4.33.0c:** the face's push buttons select their page (`touchPage`, `touch.Show`); `TouchSync.Push` set `Shown = 0`
  on every push with no box (never set `shownFor`), so a save jumped the preview to page 1; buttons named "Page N";
  widget buttons' UIA names are the widget names. Tested in DaisysDev with real clicks.
- **Screen fully off:** needs the panel's LED on GPIO 44 (the user rewires, then says). Then in firmware: backlight 0
  plus DISPOFF/SLPIN (0x28/0x10) on `screen off`, SLPOUT/DISPON on `screen on` (DISPOFF with the backlight lit
  showed white, hence black-drawing now).

## Next

- Flash box firmware 2.6 when the box is plugged in (see the ButtonBox repo's CLAUDE.md), then watch a live page;
  try `spi 20` / `spi 27` for faster draws.
- Star Citizen: the user tries the widgets in the game; check the attributes.xml passphrase find.
