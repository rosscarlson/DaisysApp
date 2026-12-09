# ButtonBox

*A module of [Daisy's App](../../../README.md): in Daisy's App it's the **ButtonBox** sub-tab of the
[Gaming](../Gaming/README.md) tab, between Button2Key and ForzaWheel (since 4.29.1a). Switch Gaming on or off in Settings →
General → Modules. Its code is in this folder; it's installed to `modules\ButtonBox\`.*

Sets up the button box (an ESP32-S3 in a 3D-printed case, on one USB-C cable) as a Stream Deck is set up: a picture
of the box, and each control's job picked by clicking it. Each input is a **joystick button** (the box presses it
itself, so games see a joystick) or anything a Button2Key input can do (keys, a macro, the mouse, a program, a
profile), with a **profile per game**.

## Using it

The box's face is drawn as it's built, top to bottom:

| Row | Controls | Inputs |
|---|---|---|
| Touchscreen | (set up here later) | |
| 4 big holes | Buttons 1–4, push buttons | **Press** (held while it's held: keys set to **Repeat** press again and again) |
| 2 rows of 4 | Switches 1–8, momentary toggles that spring back to the middle | **Up**, **Down** |
| 2 rows of 4 | Knobs 1–8, encoders that also press in | **Turn left**, **Turn right** (each click a short press), **Press** |
| Round | The round knob display (its own ESP32; later) | |

Under each control: what each of its inputs does (**J1 B5** = joystick 1, button 5).

1. **Click a control** to pick it (or press it on the box: with the tab in front nothing is sent, the control lights up
   and is picked). Its inputs are listed on the right, each with **Change…** and **×** (clear).
2. **Change…** (or double-click the control) opens Button2Key's window with **Press a joystick button** first:
   **Joystick** (1, 2…, as many as the box has) and **Button** (1–128). Anything else there is as in Button2Key.
3. **Profiles** on the left: **New**, **Copy**, **Rename**, **Delete**, and each one's **Games** (program names, or
   **Add a running program…**). With **Switch to a game's profile when the game starts**, a game starting picks its
   profile. The tray menu lists the profiles too.

A new box gets the profile **Default**: every input a button of joystick 1, in the face's order (Button 1–4 = 1–4,
Switch 1 up / down = 5 / 6 … Knob 8 = 42–44). **All joystick buttons** puts a profile back to that.

**On / off** switches off what the app sends (keys, macros…); joystick buttons are the box's own and keep working.
**⟳** looks for the box again (it's also looked for when any COM port comes or goes).

## The box

It's found on its USB serial port (Espressif's vendor id 0x303A; not one in the ROM's USB-Serial/JTAG mode, PID 1001:
that's the knob, or a board waiting to be flashed), by asking each one. Lines at 115200 baud:

| From | Line | |
|---|---|---|
| PC | `hello` | |
| Box | `bbbox <firmware> joy <n>` | it's the box, with n joysticks |
| Box | `d <input>` / `u <input>` | an input pressed / let go (`Button1`, `Toggle3Up`, `Knob2Left`, `Knob2Press`…; a knob's click is `d` then `u`) |
| PC | `map clear`, `map <input> <joystick> <button>` …, `map end` | the profile's joystick buttons, sent on connecting and whenever the profile changes: the box presses those itself and keeps the map (so it works without the app) |

The firmware is in the ButtonBox repo (`firmware/buttonbox`).

## Files

| File | |
|---|---|
| `%APPDATA%\DaisysApp\ButtonBox.json` | On / off, the profile in use, auto-switching |
| `%APPDATA%\DaisysApp\ButtonBox\Profiles\<name>.json` | One file per profile: its games and what each input does (Button2Key's action format) |

```json
{
  "Name": "Elite Dangerous",
  "Programs": [ "EliteDangerous64.exe" ],
  "Inputs": {
    "Button1": { "Kind": "Joystick", "Joystick": 1, "JoyButton": 1 },
    "Toggle1Up": { "Kind": "Keys", "Keys": [ "LCtrl", "X" ], "Mode": "Tap", "PressMs": 50 },
    "Knob1Right": { "Kind": "Keys", "Keys": [ "WheelUp" ], "Mode": "Tap", "PressMs": 50 }
  }
}
```

## Code

| File | |
|---|---|
| `ButtonBoxApplet.cs` | The sub-tab and the tray menu |
| `ButtonBoxView.cs` | The tab: on / off and the box, the profile (its games), the profiles; the face; the control picked |
| `BoxLayout.cs` | The face: its controls and their input ids |
| `BoxProfiles.cs` | The settings, the profile format and where profiles are saved |
| `BoxEngine.cs` | The thread: the box's inputs through Button2Key's `ActionRunner` (a knob's click a 40 ms press), the joystick map for the box, a game starting picking its profile |
| `BoxLink.cs` | Finding the box and talking to it (Core's `SerialPorts`, moved from SimEffects → Arduino in 4.29.1a) |
| `BindingWindow.cs`, `ActionRunner.cs`, `KeyCatalog.cs`, `KeyPicker.cs` (`DaisysApp.Controllers/Actions/`) | Button2Key's, shared: what an input does, and doing it. The window's `joysticks` adds Press a joystick button (`ActionKind.Joystick`, which `ActionRunner` leaves to the device) |
