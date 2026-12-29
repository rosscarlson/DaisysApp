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
- **4.33.0h–j: Star Citizen.** `Widgets/ScFeed.cs`: the game's local gRPC (RSI SDK 5.0.4, 127.0.0.1:2942, h2c,
  Bearer passphrase: `ScPassphrase` else `FindPassphrase`, unverified); `ScWidgets.cs` dashboards + 1 × 1s, ids `sc*`.
  Display only (RSI's terms). Mock: `%TEMP%\bbtest\scmock` (`cargo run`; set `ScPort`/`ScPassphrase` "bb-test-pass").
- **Widget look (4.33.0m, the user: match the knob, much darker; use it for every new widget):** black everywhere;
  boxes `WDraw.Panel` (black, 1.2 px Navy outline, or the state's colour), lit ones `Lit` (dark tint + colour
  outline), never solid fills; bars/rings thin on the `Track` navy, the filled part a dark tint (`Over(c, 0.3)`)
  outlined in its colour; cyan spaced capitals for labels, white figures, grey secondary, red/yellow for warnings.
  Check with `%TEMP%\bbtest\render2` (`dotnet run`: every widget with made-up sim + SC data → `sheet.png`; it loads
  the dll from DaisysDev's modules folder).
  Since 4.33.0l `Tile` is black and `Card` a 1 px `Edge` outline. Not yet seen on the box. render2 takes id prefixes
  (`dotnet run -- ir dash`) and `err` (no sim data); it needs DaisysDev's Core dll current (copy the built one there).
- **4.33.0n:** no data → `WDraw.Note` → red `ErrorIcon` (why in the tab's `problemsText`); all bad → `ErrorPage`.
  Picker: group + widget drop-downs. iRacing group (`IRacingWidgets.cs`, ids `ir*`, Core 0.77 `SimReading.Vars`);
  not tried with iRacing running.
- **4.33.0k: more pages per push button** (the user: 4 pages weren't enough). `BoxProfile.MorePages[b]` holds button
  b's pages after `Screens[b]` (kept so old files read; `PagesOf`, `SetPages`, `Page(b, n)`; not on System).
  `TouchSync.Sub`; pressed again → next, no wrap (the user: "if there is a next one"), twice within 400 ms → first;
  `Step` walks all. The box keeps 4 slots: a button's other pages are drawn into its slot (no firmware change).
  View: `touchSub`, `PageList` (click, drag by grip, bin), pencil + **+** icons, the panel's title the page's name,
  `PageCaption` under the face's buttons ("Race (2/3)"), `TouchPage.PageName/DefaultName` ("Page 1.2"). Tested in
  DaisysDev (add, pick, drag, title); not the box's presses, removing, Next/Previous.
- **4.34.0r–t:** SC widgets on standby (game sending, nothing for them) draw `WDraw.StandbyIcon` (cyan ring + dot;
  `WDraw.Standby`, `LastIdle`, LiveScreen page state 2); red error only with no game. Knob name for an unnamed switch:
  its input's Description (`BoxProfile.NameOf(c, inputId)`). Face lines `Binding.Text` (Description, else link, else
  `Short`), 12 px. Binding map: `BindingMapWidget : Widget` (Viewbox-scaled 4 × 4 cells, `Ui.Every` 50 ms lights from
  `BoxEngine.IsLit`, rebuilds when `Key` changes, checked every 0.5 s), place `ButtonBoxSettings.MapWidget`, made by
  `MakeMap` (button E765, `Widget.Offer` on the face), closed in `CloseWidgets` on Dispose. Tried in DaisysDev.
- **4.34.0p: the System profile is ordinary.** Its old fixed pages 2–4 are widgets (`Widgets/InputWidgets.cs`,
  `BoxInputsWidget`, ids allinputs/switches/knobs, 2 × 2, a 480 × 232 plan scaled; lit from `BoxEngine.IsLit` via
  `LiveScreen.IsLit`/`Poke`, flips via `LiveScreen.FlipSwitches/FlipKnobs`). A page showing one is a checking page
  (`TouchSync.Checking` → `BoxEngine.Checking`: no actions, empty joystick map; knob 8 inverts the switch/knob used
  last on Switches/Knobs). System's pages are widget pages with MorePages; `SystemVersion` 3 filled pages 2–4 once;
  `Sort` no longer pins it last (its Order put last once on that upgrade); new profiles go before it when it's last.
  Still special: no joystick, no knob functions, can't be deleted, box commands run while paused.
- **4.34.0w–y: links per profile.** A link's value is "ButtonBox Knob1Right @Profile" (Core 0.79 `BoxInputs`:
  `Profile` set by `BoxEngine` on reload, presses raised with it, `Linked`/`LinksOf(input, profile)`, `Unlink`,
  `RenameProfile`/`DropProfile` from the view's Rename/Delete, `Hotkey.Unbind(value)`; unscoped old values go to the
  profile in use in `Hotkeys.Apply`). `BoxProfile.LinkNames` (pencil) overrides the shortcut's name. Not tried in DA.
- **4.34.0z:** `ButtonBoxSettings.ShownPages` (profile → [button, sub]; TouchSync `Restore` on a profile coming into use,
  `Remember` in `Show`/tpage); face right-click `FillMenu` (Copy/Paste via static `copied`, Clear, MakeJoystick;
  links via Core `BoxInputs.Link`). Not tried in DA.
- **4.34.0zb–zf:** `BoxProfile.MapOn` (Enable Widget chip, `MapToggle`; `SyncMap` after every Active change); the screen's
  Bindings widget draws `TouchSync.DisplayKey` words; `KnobSync.Showing` from firmware 2.0's `showing` → `ShowKnobPage`.
- **DaisysDev testing:** `%TEMP%\bbtest\uia.ps1` (-Path, -Click, -Shot), `scripts/mouse.ps1 X Y` and
  `scripts/drag.ps1` for real clicks (the face's push buttons ignore UIA; a notice banner shifts the layout ~65 px).
  Copy the built module dll/pdb into `%TEMP%\DaisysDev\modules\ButtonBox`; the window takes ~25 s to appear.
- **Screen fully off:** needs the LED on GPIO 44 (see the ButtonBox folder's notes).

## Next

- 4.34.0p–t on the box (inputs widgets, binding map lights, standby icon in SC): the inputs widgets light on presses/turns, knob 8 inverts, inputs idle on a checking page.
- Box plugged in: flash firmware 2.6, watch a live page, try `spi 20` / `27`; try 4.33.0k's presses (again, twice
  quickly), removing a page, Next/Previous across pages.
- Star Citizen: the user tries the widgets in the game; check the attributes.xml passphrase find.
- iRacing: the user tries the ir* widgets in a session (SimEffects profile = iRacing); fix what reads wrong.
