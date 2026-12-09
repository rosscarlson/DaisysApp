# Session notes: ButtonBox

Read only when working in this folder. Keep it short.

## Where things stand (2026-12-09)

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
- Next the user wants the touchscreen managed here (later).
