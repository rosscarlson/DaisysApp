# Session notes: ButtonBox

Read only when working in this folder. Keep it short.

## Where things stand (2026-12-29)

- **The box:** the user's ESP32-S3 button box (hardware, firmware, wiring: `D:\OneDrive\Code\Windows\ButtonBox`).
  Firmware `firmware/buttonbox` there (TinyUSB, PID 0x8271), the round knob's `firmware/knob` (CrowPanel, on USB;
  `Firmware\knob.bin` + `KnobSync.BundledFirmware`, now 2.0).
- **Design (why pictures):** DA draws everything the box and knob show (`KnobPage`, `TouchPage`, the widgets) and
  sends pictures, so the look lives in one place and the firmware stays simple; the tab shows the same picture.
  Button2Key's assignment code is shared (`DaisysApp.Controllers/Actions`; a changed BindingWindow/IconLibrary needs
  every module's copy of DaisysApp.Controllers.dll). Core's `SerialPorts` opens with `rts: false` (TinyUSB reads DTR
  off + RTS on as "reboot to the bootloader").
- **Pacing:** TinyUSB CDC drops bytes when its rx queue is full, so pictures go 2048 bytes per `more` (box), 1024 per
  `more` (knob), a ping every 5 s (12 s quiet: the box's test screen). `KnobLink` whitelists the knob's lines
  (pick/fn/turn/home/showing): a new knob message must be added there.
- **Widgets (4.33.0a+):** each page a grid of `PlacedWidget`s; data from Core `Shared/LiveFeeds`; `Widgets/LiveScreen`
  draws the page showing on an STA thread and sends changed boxes as `tblit` (box 2.6+). Star Citizen (`ScFeed`,
  `ScWidgets`, ids `sc*`, display only; mock `%TEMP%\bbtest\scmock`), iRacing (`IRacingWidgets`, ids `ir*`), inputs
  widgets (`InputWidgets.cs`; a page with one is a checking page). No data → red `ErrorIcon`; SC standby → `StandbyIcon`.
- **Widget look (the user: match the knob, much darker; use it for every new widget):** black; boxes `WDraw.Panel`
  (navy outline or the state's colour), lit `Lit` (dark tint + outline), never solid fills; thin bars on `Track`; cyan
  spaced capitals for labels, white figures, grey secondary. Check with `%TEMP%\bbtest\render2` (`dotnet run [-- ids]`,
  → `sheet.png`; loads the dll and Core from DaisysDev, copy the built ones there).
- **Screens (4.35.1q):** one list `BoxProfile.Pages` (each `TouchScreen.Id`); old `Screens`/`MorePages` moved in once by
  `Normalize` → `MovePages` (empty ones dropped; Button b → `:show:<id>` of its first). Push buttons are ordinary
  inputs; `BoxEngine.IsScreenCommand` (`:show:`, `:nextpage`, `:prevpage`) runs always (tab in front, off, checking
  page). `TouchSync.Jump` (pressed again → next; twice <400 ms → its own), `Step` (Next/Previous, knob swipe: firmware
  2.1 `swipe left|right` → `KnobSync.Swiped`). The box gets everything in picture 0 (`tshow 0`). BindingWindow's
  `commandTargets` gives Show screen its screen list. `ShownPages[profile] = {index, -1}`. Tried in DaisysDev (migration
  of old profiles, list, binding window); not on the box/knob. The System profile is ordinary since 4.34.0p.
- **Links per profile (4.34.0w–y):** values "ButtonBox Knob1Right @Profile" (Core 0.79 `BoxInputs`: `Profile` set by
  `BoxEngine`, `LinksOf(input, profile)`, `Unlink`, `RenameProfile`/`DropProfile`). `BoxProfile.LinkNames` (pencil).
- **Binding map:** desktop `BindingMapWidget` (Descriptions only) shows while a profile with `BoxProfile.MapOn`
  (Enable Widget chip, `MapToggle`) is in use (`SyncMap` after every profile change). The screen's Bindings widget
  draws the same words (`TouchSync.DisplayKey`), text at 80% since 4.34.0zg.
- **Face right-click (4.34.0z):** `FillMenu` Copy/Paste/Clear/Make Joystick Buttons. The user wrote "Make Joystick /
  Button"; asked what "Button" means, no answer yet. Not tried in DA.
- **Knob pages (`KnobPage`):** marker (red disc, `DiscR` 20.25 since 4.34.0zh) between 9 and 3 o'clock (`Angle`: 60°
  apart, at most 180° in all); names a word a line (`NameRuns`); the tab's knob follows the real knob's page
  (`KnobSync.Showing`, firmware 2.0 `showing <fn> <i>`; 4.34.0zg fixed `KnobLink` dropping it). Untested on the knob.
- **4.34.0zh:** profile list rows (`ProfileRow`) have the knob icon as a button → `IconPickerWindow`. Game icons:
  `DaisysApp.Controllers/Icons/games.txt` (name, words, 24×24 path; `IconLibrary.Icon.Game`, listed first). Drawn by
  `%TEMP%\bbtest\icongen` (`dotnet run` → icons.txt + icons.png). **Add a game's icon there whenever DA gets support
  for a new game** (single colour, like its logo; the user says if they dislike one). Subtext removed (profiles'
  `KnobCaption`, functions' `Subtext`, and the Press/Press to adjust line). Tried in DaisysDev (list, picker).
- **Plugins (4.35.1h):** `Plugins/BoxPlugins.cs`: `BoxPlugin` (Display = a widget group, or Control), on/off in
  `settings.PluginsOff`, a settings page each; the tab's Profiles / Plugins chips at the top switch pages. Control
  plugins implement Controllers' `IActionPlugin` (`PluginActions`, `ActionKind.Plugin` + `J2KAction.Plugin/Command`,
  run on a Task). Voicemeeter: `Command.Restart = 1` etc. through Core's `VoicemeeterRemote.Send`; `toggle:<param>`
  flips a mute. Elite: journal folder only, widgets next (add them as group "Elite Dangerous"). Untested in DA.
- **DaisysDev testing:** `%TEMP%\bbtest\uia.ps1` (-Path, -Click, -Shot), `dlg.ps1 -Window <title> -Shot`, `wins.ps1`;
  `scripts/mouse.ps1 X Y` for real clicks (the face's push buttons ignore UIA). Copy the built module dll (and
  Controllers dll into every module folder) into `%TEMP%\DaisysDev\modules\...`; the window takes ~15–25 s.

## Next

- The user's tries of 4.35.1h: the Plugins page, Voicemeeter Restart from a box button; then Elite widgets.
- With the box: inputs widgets, binding map lights, page memory, right-click menu, flash box 2.7, `spi 20`/`27`.
- With the knob (2.0): turning updates the tab's knob; the new marker range/size.
- Star Citizen / iRacing widgets in the games.
