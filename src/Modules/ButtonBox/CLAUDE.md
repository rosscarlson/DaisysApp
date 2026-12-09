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
- The user wants the touchscreen managed here later, and the round knob.
