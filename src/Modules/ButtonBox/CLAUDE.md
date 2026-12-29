# Session notes: ButtonBox

Read only when working in this folder. Keep it short.

## Where things stand (2026-12-29)

- **The box:** the user's ESP32-S3 button box (hardware, firmware, wiring: `D:\OneDrive\Code\Windows\ButtonBox`).
  Firmware `firmware/buttonbox` there (TinyUSB, PID 0x8271), the round knob's `firmware/knob` (CrowPanel, on USB;
  `Firmware\knob.bin` + `KnobSync.BundledFirmware`).
- **Design (why pictures):** DA draws everything the box and knob show (`KnobPage`, `TouchPage`, the widgets) and
  sends pictures, so the look lives in one place and the firmware stays simple; the tab shows the same picture.
  Button2Key's assignment code is shared (`DaisysApp.Controllers/Actions`). Core's `SerialPorts` opens with
  `rts: false` (an S3's TinyUSB reads DTR off + RTS on as "reboot to the bootloader").
- **Pacing:** TinyUSB CDC drops bytes when its rx queue is full, so pictures go 2048 bytes per `more` (box 2.2+), the
  knob's 1024 per `more` (1.5+), a ping every 5 s (12 s quiet: the box's test screen).
- **History in brief:** 4.29.1 sub-tab, knob; 4.32.0d–n touchscreen pages, connect window, ButtonBox commands
  (`:nextpage`, `:brighter`…; a changed BindingWindow needs every module's copy of DaisysApp.Controllers.dll), the
  **System** profile (by name, `IsSystem`; pages: Tools, all, switches, knobs; knob 8 sends `tinv`/`kinv`), Export /
  Import; 4.33.0c the face's push buttons select their page; 4.33.0e All2Joy (joystick fixed in firmware);
  4.33.0f knob brightness commands (knob ≥ 1.7, not flashed yet).
- **4.33.0a: widgets.** Each page a grid (1–4 × 1–4) of `PlacedWidget`s. Data from Core's `Shared/LiveFeeds`
  (`HardwareFeed`, `SimFeed.Want()`). `Widgets/LiveScreen` draws on an STA thread only the page showing, diffs against
  what the box has per slot, sends the bounding box as `tblit` (packed RGB565), one frame at a time (`LivePending`,
  box 2.6 answers `ok`); firmware < 2.6: `timg` once a second. Bottleneck: the box's SPI at 10 MHz (`spi <MHz>`).
- **4.33.0b:** System Tools page first; box inputs linked straight to other modules' shortcuts (**Core 0.74
  `Shared/Hotkeys/BoxInputs`**, "ButtonBox only" while listening); `J2KAction.Description`; widget pages' 30 px header
  (name left, `LiveScreen.Say` right); `Commanded` says box commands with their value.
- **4.33.0g:** `EspFlasher` (ROM protocol per esptool 5.2; **not tried on hardware**), `Firmware/box.bin` (2.6),
  Download = raw GitHub main else bundled; control `Names`, `TouchScreen.ShowName`, `BindingsWidget`.
- **4.33.0h–j: Star Citizen.** `Widgets/ScFeed.cs`: the game's local gRPC (RSI SDK 5.0.4, `sc.game.telemetry.v1`
  `TelemetryStream`, 127.0.0.1:2942, h2c via HttpClient `RequestVersionExact`, `authorization: Bearer`, decoded by
  `Pb`); `ScFeed.Want()` (LiveScreen's `UsesSc`), `Fresh` = a frame in 2 s; "Connected" only after the first frame.
  Passphrase: `ScPassphrase` else `FindPassphrase` (user.cfg, attributes.xml: unverified). `Widgets/ScWidgets.cs`:
  7 dashboards (On foot 4.33.0i) + 28 1 × 1, ids `sc*`. Colours (4.33.0j): `Level` (shields/hull/health red < 33 %,
  yellow < 66 %), `Tank` (fuel yellow < 30 %, red < 15 %), `ScOnFootDash.Low` (vitals yellow < 25 %, red < 10 %),
  `Alert` (text keeps only red/yellow). Display only (RSI's terms). Tested against the SDK's mock
  (`%TEMP%\bbtest\scmock`: `PROTOC=%TEMP%\protoc\bin\protoc.exe cargo run`, prints its port: set `ScPort` and
  `ScPassphrase` "bb-test-pass" in DaisysDev's ButtonBox.json; values in `src/main.rs`, now low ones). Not the game.
- **Widget look (4.33.0m, the user: match the knob, much darker; use it for every new widget):** black everywhere;
  boxes `WDraw.Panel` (black, 1.2 px Navy outline, or the state's colour), lit ones `Lit` (dark tint + colour
  outline), never solid fills; bars/rings thin on the `Track` navy, the filled part a dark tint (`Over(c, 0.3)`)
  outlined in its colour; cyan spaced capitals for labels, white figures, grey secondary, red/yellow for warnings.
  Check with `%TEMP%\bbtest\render2` (`dotnet run`: every widget with made-up sim + SC data → `sheet.png`; it loads
  the dll from DaisysDev's modules folder).
  Since 4.33.0l `Tile` is black and `Card` a 1 px `Edge` outline. Not yet seen on the box. render2 takes id prefixes
  (`dotnet run -- ir dash`) and `err` (no sim data); it needs DaisysDev's Core dll current (copy the built one there).
- **4.33.0n (54cb734):** (1) **no data → red error icon** (the user: icon only on the device, the error in the
  module). `WDraw.Note` now only records why (`[ThreadStatic] problem`); `WDraw.Show` draws a widget into a
  DrawingGroup and swaps in `ErrorIcon` if it noted; `Quiet` is the old text note (Combat's "No weapons").
  `LiveScreen`: `Item.Problem`, every widget bad → `ErrorPage()` (one icon mid-screen, header too), `Problems` →
  the view's red `problemsText` under the face (Tick). (2) **Picker:** group + widget drop-downs (`pickGroup`,
  `SourceNote`) instead of a button per widget; picking replaces the cell's widget at its default size.
  (3) **iRacing group** (`Widgets/IRacingWidgets.cs`, ids `ir*`, all 2 × 2): Dash + the 8 black boxes (F1 timing,
  F2 standings, F3 = `RelativeWidget`, F4 fuel, F5 tyres, F6 tyre info, F7 pit, F8 in-car). Data: **Core 0.77**
  `SimReading.Vars` (irsdk names; every dc…/dp…; `IncidentLimit`, `DriverCarFuelMaxLtr` from the YAML) and
  `SimCar.BestLap/LastLap`, filled by SimEffects' `IRacingSource.Vars()` only while `SimFeed.Wanted`.
  `DashboardWidget.Lights` shared. Tested: render2 sheet, error icon + picker in DaisysDev; **not with iRacing
  running** (PitSvFlags bits, wear, units unverified) nor on the box.
- **4.33.0k: more pages per push button** (the user: 4 pages weren't enough). `BoxProfile.MorePages[b]` holds button
  b's pages after `Screens[b]` (kept so old files read; `PagesOf`, `SetPages`, `Page(b, n)`; not on System).
  `TouchSync.Sub`; pressed again → next, no wrap (the user: "if there is a next one"), twice within 400 ms → first;
  `Step` walks all. The box keeps 4 slots: a button's other pages are drawn into its slot (no firmware change).
  View: `touchSub`, `PageList` (click, drag by grip, bin), pencil + **+** icons, the panel's title the page's name,
  `PageCaption` under the face's buttons ("Race (2/3)"), `TouchPage.PageName/DefaultName` ("Page 1.2"). Tested in
  DaisysDev (add, pick, drag, title); not the box's presses, removing, Next/Previous.
- **4.34.0p: the System profile is ordinary.** Its old fixed pages 2–4 are widgets (`Widgets/InputWidgets.cs`,
  `BoxInputsWidget`, ids allinputs/switches/knobs, 2 × 2, a 480 × 232 plan scaled; lit from `BoxEngine.IsLit` via
  `LiveScreen.IsLit`/`Poke`, flips via `LiveScreen.FlipSwitches/FlipKnobs`). A page showing one is a checking page
  (`TouchSync.Checking` → `BoxEngine.Checking`: no actions, empty joystick map; knob 8 inverts the switch/knob used
  last on Switches/Knobs). System's pages are widget pages with MorePages; `SystemVersion` 3 filled pages 2–4 once;
  `Sort` no longer pins it last (its Order put last once on that upgrade); new profiles go before it when it's last.
  Still special: no joystick, no knob functions, can't be deleted, box commands run while paused.
- **DaisysDev testing:** `%TEMP%\bbtest\uia.ps1` (-Path, -Click, -Shot), `scripts/mouse.ps1 X Y` and
  `scripts/drag.ps1` for real clicks (the face's push buttons ignore UIA; a notice banner shifts the layout ~65 px).
  Copy the built module dll/pdb into `%TEMP%\DaisysDev\modules\ButtonBox`; the window takes ~25 s to appear.
- **Screen fully off:** needs the LED on GPIO 44 (see the ButtonBox folder's notes).

## Next

- 4.34.0p on the box: the inputs widgets light on presses/turns, knob 8 inverts, inputs idle on a checking page.
- Box plugged in: flash firmware 2.6, watch a live page, try `spi 20` / `27`; try 4.33.0k's presses (again, twice
  quickly), removing a page, Next/Previous across pages.
- Star Citizen: the user tries the widgets in the game; check the attributes.xml passphrase find.
- iRacing: the user tries the ir* widgets in a session (SimEffects profile = iRacing); fix what reads wrong.
