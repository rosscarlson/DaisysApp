# Session notes: ButtonBox

Read only when working in this folder. Keep it short.

## Where things stand (2026-12-22)

- **4.29.1a (new):** the user asked for a Stream Deck-like sub-tab for their ESP32-S3 button box (hardware, firmware and
  wiring: `D:\OneDrive\Code\Windows\ButtonBox`), between Button2Key and ForzaWheel, reusing Button2Key's assignment code
  (moved to Core if it wasn't shared). It already was shared (`DaisysApp.Controllers/Actions`); added `ActionKind.Joystick`
  (`Joystick`, `JoyButton`) and BindingWindow's `joysticks`. Core got SimEffects' `SerialPorts` (with `rts: false`: an
  S3's TinyUSB port reads DTR off + RTS on as "reboot to the bootloader").
- The face follows the user's Blender plate: screen, 4 buttons, 2×4 toggles, 2×4 encoders, the round knob (8 encoders,
  not the 6 of the first plan: 44 contacts, more than the 6×7 matrix).
- Seen in DaisysDev (the face, the window with Press a joystick button). **Not tried with a box:** the firmware doesn't
  speak the protocol yet (README's The box); that's the firmware's stage 2.
- **4.29.1b (the knob):** the user asked for the round knob to pick the profile in use ("pages" = profiles, in an
  order they set, the v3 look). DA draws each page (`KnobPage`, WPF; Segoe UI Black for Nunito) and sends pictures as
  runs over TCP 8271 (`KnobLink`, `KnobSync`); the knob's firmware (ButtonBox repo `firmware/knob`) only shows them,
  browses and sends `pick`. Why pictures: the look lives in one place (here), the firmware stays simple, the tab shows
  the same picture. Icons: Button2Key Remote's library moved to `DaisysApp.Controllers/Icons` (shared).
- Tested in DaisysDev with a stand-in knob (`%LOCALAPPDATA%\Temp\bbtest\fakeknob.py`, KnobHost 127.0.0.1): pages
  arrive (about 25 KB each), a `pick` makes that profile the one in use and only the 2 changed pages go again.
- **4.29.1c:** the user asked: the profile list as Button2Key's (its row style moved to Core: `Ui.ListRow`); one name
  (**Profile** = the name on the knob, as typed; KnobTitle gone; "Line under it" → **Subtext**); the knob kept in step
  both ways; the knob updated from the app over WiFi (`Firmware\knob.bin` + `KnobSync.BundledFirmware`, POST /update);
  and per-profile knob **functions** (Press / Dial, Button2Key actions through `BoxEngine.Fire`), HOME a touch button.
  The knob (firmware 1.2, on the real knob at 192.168.1.51) keeps both page sets in flash and browses locally; DA sends
  `mode fn` when a profile comes into use. Firmware 1.2 turns a second DA away (`busy`) while the first pings: two
  copies stealing the knob from each other otherwise.
- Tested: the whole flow with the stand-in knob (pick → fpages/fimg → mode fn; fn and turn reach the app, logged
  "Knob: <function>"); Update the knob from DaisysDev on the real knob ("Updated to 1.2"). **Not tried:** turning and
  touching the real knob in fn mode (needs the user's DA on 4.29.1c), the HOME touch area (y > 190, x 75–165).
- **4.32.0d (2026-12-21):** the user asked for a connect tool (knob IP + Search, the box's COM port) so changes apply
  live, touchscreen pages per profile (a grid of buttons, size set; 1 to start) plus a STATUS page, in the knob's look,
  and the knob's backwards turning fixed. Done: `TouchPage` (DA draws each page twice, normal and lit, + zones),
  `TouchSync` (sent over the box's serial link, only what changed), `BoxProfile.Screens`, settings `BoxPort`,
  `KnobReverse` (default on; knob 1.3 `dir`), `KnobLink.Search` (mDNS name, then each /24 on 8271). Why pictures + zones:
  the look lives here as for the knob; the box (firmware 2.0, ButtonBox repo `firmware/buttonbox`) lights tabs, taps
  and status itself, so it's instant. Box firmware 2.0 is TinyUSB, PID 0x8271 (the variant's 1001 is skipped here).
- Tested: DaisysDev (tab, port list, page on the face); pages rendered to PNG by reflection
  (`%LOCALAPPDATA%\Temp\bbtest\render`). Not tried: firmware 2.0 on the box (its USB hung after the 1200-baud touch;
  needs a replug), touch calibration, Search on the LAN (the knob had no WiFi: needs the password again).
- **4.32.0e (2026-12-22):** the user asked: the knob on USB instead of WiFi (it's powered by its own cable to the PC),
  touched buttons lit while pressed, edits in sync live both ways, and a strip of the 4 push buttons' names on every
  page, lit while held. Done: `KnobLink` has a `Wire` (TCP or USB; USB Automatic asks PID 1001 ports), settings
  `KnobOnNetwork` / `KnobPort` (default USB Automatic); knob 1.5 paces pictures with `more` (without it the picture
  broke: HWCDC drops on overflow); `BoxProfile.ButtonNames`; fields save 400 ms after the last key. Box firmware 2.1:
  lit while held, MADCTL 0x28 (red/blue were swapped).
- Tested in DaisysDev with the real box and knob (see docs/UNTESTED.md). **Touch reports nothing**: its pins were never
  settled (the AITRIP's 9-pin header has none), so the box → app direction (tabs, taps) is untried.
- **4.32.0g (2026-12-22; built as f, lost a race with Music's f):** the user's box never changed with the real app: its TinyUSB CDC drops bytes when the rx
  queue is full (while it blits a page), then every line after is garbage. Fixed by `more` pacing (2048, box 2.3) and
  a ping. Also: the box's offline test screen (12 s without DA), the knob's clock (1.6, `time` from DA).
- **4.32.0h (2026-12-22):** the user's wording / layout pass: header **ButtonBox** with On, ↻ and a gear (ports moved to
  a **ButtonBox connections** window), Box / Knob lines "Connected: COM3 (2.4)" or "Disconnected" (right-aligned,
  reason in the tooltip); auto-switch checkbox, All joystick buttons, A page on the knob (every profile is on it:
  `OnKnob` ignored) and Pick an icon (click the knob page) removed; "Select App" (renamed in place, Core untouched);
  **Label:**. Button2Key's window: Switch
  profile is **ButtonBox** with a **Does** list (BindingWindow's new `commands`): Select profile, Screen brighter /
  dimmer / off and on, kept as Profile ":brighter" / ":dimmer" / ":screen" (BoxEngine.Command; names can't start with
  ':'); settings `Brightness`, `ScreenOff`, sent with the map. Box 2.4: `bright` (LEDC on GPIO 44, the new screen's LED
  pin once wired there), `screen on|off` (draws black: the panel's own DISPOFF showed white). Note: a changed
  BindingWindow needs every module's copy of DaisysApp.Controllers.dll (the first loaded wins).
- **4.32.0j–l (2026-12-22):** no touchscreen tabs: 4 pages per profile, push buttons 1–4 pick them (`TouchSync` on
  `link.Input`; they're not bound outside System), the page name always as a header (Page N). **System** profile (by
  name, `IsSystem`, created if missing, not renamable / deletable): all joystick 1–44, 3 pages (all, switches, knobs).
  Export / Import .zip in the profiles card. **0l:** directions are the box's alone (firmware 2.5: all swapped as
  wired, `tinv`/`kinv` toggle one back, `flips` → masks for the INV marks; DA's `Flipped*` settings unused, Invert
  boxes removed); knob 8's press on System pages 2/3 sends `tinv`/`kinv` for the switch / knob used last. **Off**
  sets `BoxLink.Off` / `KnobLink.Off`: ports closed, not looked for.
