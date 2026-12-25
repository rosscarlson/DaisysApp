# ButtonBox

*A module of [Daisy's App](../../../README.md): in Daisy's App it's the **ButtonBox** sub-tab of the
[Gaming](../Gaming/README.md) tab, between Button2Key and ForzaWheel (since 4.29.1a; the round knob since 4.29.1b, its functions since 4.29.1c; the touchscreen since 4.32.0d). Switch Gaming on or off in Settings →
General → Modules. Its code is in this folder; it's installed to `modules\ButtonBox\`.*

Sets up the button box (an ESP32-S3 in a 3D-printed case, on one USB-C cable) as a Stream Deck is set up: a picture
of the box, and each control's job picked by clicking it. Each input is a **joystick button** (the box presses it
itself, so games see a joystick) or anything a Button2Key input can do (keys, a macro, the mouse, a program, a
profile), with a **profile per game**.

## Using it

The box's face is drawn as it's built, top to bottom:

| Row | Controls | Inputs |
|---|---|---|
| Touchscreen | 4 pages of buttons per profile (the System profile: every input, lit) | **Touched** |
| 4 big holes | Buttons 1–4, push buttons under the screen | Each shows its page of the touchscreen (Button 2: page 2); in the System profile, joystick buttons 1–4 |
| 2 rows of 4 | Switches 1–8, momentary toggles that spring back to the middle | **Up**, **Down** |
| 2 rows of 4 | Knobs 1–8, encoders that also press in | **Turn left**, **Turn right** (each click a short press), **Press** |
| Round | The round knob: picks the profile (below) | |

Under each control: what each of its inputs does (**J1 B5** = joystick 1, button 5).

1. **Click a control** to pick it (or press it on the box: with the tab in front nothing is sent, the control lights up
   and is picked). While it's used: a switch shows ▲ or ▼, a knob's pointer turns with it (a click is 30°) and it
   fills while pressed, and the input's line under it (bold blue) and its row on the right light up. Its inputs are listed on the right, each with **Change…** and **×** (clear).
2. **Change…** (or double-click the control) opens Button2Key's window with **Press a joystick button** first:
   **Joystick** (1, 2…, as many as the box has) and **Button** (1–128). Anything else there is as in Button2Key.
3. **Profiles** on the left: **New**, **Copy**, **Delete**, and the arrows (the order, here and on the knob). Picking
   one makes it the profile in use (the box and the knob change with it). Under them, the profile: **Profile** (its
   name, here and on the knob: typing a new one renames it), **Subtext** (the line under the name on the knob), its
   **Games** (program names, or **Select App**): a game starting picks its profile (the setting for that is to move
   elsewhere; it stays on). Under them, its page on the round knob: click it for its icon. The tray menu lists the
   profiles too. **Export…** saves every profile and the box's settings (the knob's direction, brightness) to
   one .zip; **Import…** on another PC loads them (a profile of the same name replaced; that PC's ports kept).
4. **System** (always there, first unless moved; can't be renamed or deleted) is the box's own profile: nothing is set
   in it, its inputs do nothing (they were joystick buttons before 4.32.0m), and the touchscreen shows the box's inputs, lit
   while they're used, to check the box by: all of them (Button 1), the switches (Button 2), the knobs (Button 3). On
   the switches' or knobs' page, move a switch or turn a knob, then press **knob 8**: it's inverted in the box itself
   (its own setting, the only one: firmware 2.5), so it reads right in games and without the app too; inverted ones
   are marked INV.

**ButtonBox** at the top of the tab: **On** / **Off** (Off lets go of the box and the knob: their USB ports are free
for anything else, and both lines say **Off**), ↻ (look for the box again) and the gear (**ButtonBox
connections**: the box's port, **Automatic** or a COM port; the knob's, below). Under them, **Box** and **Knob**:
**Connected: COM3 (2.4)** (the port and its firmware) or **Disconnected** (hover for why).

In Button2Key's window, the last choice is **ButtonBox**: **Does** **Select profile** (and which), or the box's own
**Screen brighter**, **Screen dimmer** (15 % a press, 5–100 %) and **Screen off / on** (black while off; box firmware
2.4). The brightness and on / off are kept and sent when the box connects. Dimming needs the screen's LED (backlight)
pin on GPIO 44 instead of 3V3 (PWM); off works either way.

A new box gets the profile **Default**: every input a button of joystick 1, in the face's order (Button 1–4 = 1–4,
Switch 1 up / down = 5 / 6 … Knob 8 = 42–44).

### The touchscreen

The 3.5" screen at the top shows one of the profile in use's **4 pages of buttons**: the push button under the screen
shows its page (Button 2: page 2), as do the ButtonBox actions **Next page** / **Previous page**. Every page shows
its **Name** across its top (over a line; "Page 2" when it has none). Click the screen on the
box's face to set it up (or a push button on the face: **Page name:**, **Edit this page**): the page (also shown on the
box while it's changed; or click its name on the strip), its **Name**, **Columns** and **Rows** (up to 8 × 6). Click a
button there (double-click: Change…) for its **Name**, **Icon…** and what it does when **Touched** (Button2Key's
window; a touch is a short press). Each profile has its own pages; a profile coming into use shows its first.

Without the app (nothing heard for 12 s) the box shows its own test screen: the last input (pressed or let go), what's
held, and "Waiting for Daisy's App"; the knob shows an analog clock and ignores turns and presses until the app is back.

A switch or knob reading the wrong way: in the System profile, its page (Button 2 or 3), move it, press knob 8. The
box keeps which way each reads (firmware 2.5: every switch and knob is swapped as wired, and `tinv <n>` / `kinv <n>`
swap one back), for games and the app alike; the app has no setting of its own for it (the Invert boxes went in
4.32.0l).

Along the bottom of every page is a strip for the **4 push buttons** under the screen: the pages' names ("Page 2"
when it has none), the page showing marked, each lit red while its button is held. Names reach the box and the knob a
moment after the last key.

In the **System** profile the screen has 3 pages: every switch (up / down) and knob (turn right, press, turn left),
then the switches alone, then the knobs alone, lit red while held (cyan for a moment when a knob turns).

Drawn here in the knob's look (black, cyan and navy, red for what's pressed) and sent to the box as pictures: each page,
the same "lit", and where its buttons and lights are; the box lights them itself. It keeps them until it's
switched off, and gets them again when the app finds it.

### The round knob

The big knob at the bottom (a 1.28" round screen with its own ESP32-S3, on its own USB cable or WiFi) picks the **profile in use**: each
profile is a page there, in the profiles' order (**Up** / **Down** under the
profiles change it, for the list and the knob). Turn the knob to browse the pages, press to load one: the app makes it
the profile in use, and everything (the buttons, later the touchscreen) changes with it. After 8 s of browsing the knob
goes back to the one in use. A game starting picks its profile on the knob too; one picked on the knob is the one
in the tab, and one picked in the tab is the one on the knob.

**Functions:** once a profile is in use, the knob shows its functions instead (click the round knob on the box's face
to set them): a page each, turned through; **HOME** (touched, at the bottom of the screen) goes back to the profiles.
A function has a **Name**, a **Subtext** (empty: Press, or Press to adjust), an icon, and is a **Press** (pressing the
knob does its action) or a **Dial** (pressing starts adjusting: each click of a turn does **Turn left** or **Turn
right**, until it's pressed again). The actions are Button2Key's (keys, macros, the mouse, a program, a profile), sent
while ButtonBox is on and the app isn't the window in front. The arrows order them, the bin removes one.

A page is drawn here in the look designed for the knob (black, the cyan-to-navy ring, a red marker where the page is
among the others, its icon, its name, the line under it, a dot per page, PRESS TO LOAD or IN USE) and sent to the knob
as a picture; the profile card shows it (its name, **Subtext**; click it for its icon: the icon library Button2Key
Remote uses), and the box's face shows the page in use. **Knob** in ButtonBox connections (the gear) is how it's connected:
**USB: Automatic** (the default: every Espressif port in USB-Serial/JTAG mode is asked), a COM port, or **Network
(WiFi)**: its address (`bbknob.local`, or an IP address) and **Search**, which looks for it on this PC's networks (its
name, then every address on port 8271) and uses the one it finds (a menu when there are more). The line under it says
where it's connected, or why not (and the tab's **Knob** line, hovered). **Invert Knob**
(in the same window; on: it browsed backwards as built) is sent to it (firmware 1.3); **Update the knob to …** (when it isn't on the firmware that came with
the app; on the network only) sends that firmware over WiFi, and the knob restarts with it. On USB it's flashed
with esptool (the ButtonBox repo).

**On / off** switches off what the app sends (keys, macros…); joystick buttons are the box's own and keep working.
**⟳** looks for the box again (it's also looked for when any COM port comes or goes). Beside it, the box's port:
**Automatic** (every Espressif port is asked) or one COM port; the line under it says why it isn't connected.

## The box

It's found on its USB serial port (Espressif's vendor id 0x303A; the box's firmware 2.0 is PID 0x8271, "ButtonBox";
not one in the ROM's USB-Serial/JTAG mode, PID 1001: that's the knob, or a board waiting to be flashed), by asking
each one, or on the port set in the tab. The same USB is the box's joystick (128 buttons). Lines at 115200 baud:

| From | Line | |
|---|---|---|
| PC | `hello` | |
| Box | `bbbox <firmware> joy <n>` | it's the box, with n joysticks |
| Box | `d <input>` / `u <input>` | an input pressed / let go (`Button1`, `Toggle3Up`, `Knob2Left`, `Knob2Press`…; a knob's click is `d` then `u`) |
| PC | `map clear`, `map <input> <joystick> <button>` …, `map end` | the profile's joystick buttons, sent on connecting and whenever the profile changes: the box presses those itself and keeps the map (so it works without the app) |
| PC | `tpages <n>` | the touchscreen's pages (the profile's 4, or the System profile's 3) |
| PC | `timg <i> <bytes>`, `tlit <i> <bytes>` then the bytes | page i, and page i lit: 480 × 320, runs as the knob's |
| PC | `tzones <i> <kind>,<arg>,<x>,<y>,<w>,<h> …` | page i's buttons (`c`, a cell) and lights (`l`, an input); `p` (a tab, before 4.32.0j) still works |
| PC | `tshow <i>` | the page to show |
| Box | `tap <page> <cell>`, `tpage <page>` | a button touched (its action is done here), a tab touched (none sent since 4.32.0j) |
| Box | `more` | firmware 2.2 on: send the picture's next 2048 bytes (its USB port drops what comes faster) |
| PC | `ping` → `pong` | every 5 s; 12 s without a line and the box shows its test screen |
| PC | `tinv <n>`, `kinv <n>`, `flips` → `flips <switches> <knobs>` | switch / knob n read the other way (toggled, kept by the box; bit 0 = 1); `flips` asks, on connecting (2.5; `tflip` / `kflip` ignored) |

The firmware is in the ButtonBox repo (`firmware/buttonbox`).

**The knob** is reached over its USB cable (a COM port of Espressif's, PID 1001, firmware 1.4 on; looked for again
when a COM port comes) or the network (a TCP connection to its port 8271), made again after a failure (5 s doubling to
a minute, through Core's `RetryGuard`). The same lines either way; over USB a picture's bytes go 1024 at a time, each
after the knob's `more` (firmware 1.5: its USB port drops what comes faster than it's stored). Lines; its firmware is the ButtonBox repo's `firmware/knob`:

| From | Line | |
|---|---|---|
| PC | `hello` → `bbknob <firmware>` | |
| PC | `pages <n>` | how many pages (the knob deletes the rest) |
| PC | `img <i> <bytes>` then the bytes | page i's picture, 240 × 240, as runs: a count (2 bytes, little-endian) and an RGB565 colour (2 bytes, big-endian); only pages that changed are sent (all of them on connecting) |
| PC | `fpages <n>`, `fimg <i> <kind> <bytes>` then the bytes | the profile in use's function pages (kind 0 a press, 1 a dial) |
| PC | `show <i>` | the page in use (-1: none) |
| PC | `time <seconds>` | the PC's local time as if it were UTC, on connecting and every 10 minutes: the clock shown without the app (1.6) |
| PC | `dir <1/-1>` | which way turning goes (1.3) |
| PC | `mode fn` / `mode home` | its functions (sent when a profile comes into use; home when it has none) or the profiles |
| Knob | `pick <i>` | page i was pressed |
| Knob | `fn <i>`, `turn <i> <-1/1>`, `home` | a function pressed, a dial's click left / right, HOME touched |
| Knob | `busy` | (to a second copy of the app, while the first still pings) |
| PC | `ping` every 5 s → `pong` | nothing for 15 s: lost |

The knob keeps the pages in its flash, so they show when it's switched on, before the app connects. Its firmware
comes with the module (`Firmware\knob.bin`, version `KnobSync.BundledFirmware`), posted to the knob's `/update`.

## Files

| File | |
|---|---|
| `%APPDATA%\DaisysApp\ButtonBox.json` | On / off, the profile in use, auto-switching, the knob's way (`KnobOnNetwork`, `KnobPort`: empty = USB Automatic) and address (`KnobHost`), `KnobReverse`, the box's port (`BoxPort`, empty: Automatic) |
| `%APPDATA%\DaisysApp\ButtonBox\Profiles\<name>.json` | One file per profile: its games and what each input does (Button2Key's action format) |

```json
{
  "Name": "Elite Dangerous",
  "Programs": [ "EliteDangerous64.exe" ],
  "Order": 2, "OnKnob": true, "KnobCaption": "Space flight", "KnobIcon": "rocket-launch",
  "KnobFunctions": [ { "Name": "Power", "Dial": true, "Left": { "Kind": "Keys", "Keys": [ "Left" ], "Mode": "Tap" }, "Right": { "Kind": "Keys", "Keys": [ "Right" ], "Mode": "Tap" } } ],
  "Screens": [ { "Name": "Ship", "Columns": 4, "Rows": 3, "Buttons": { "0": { "Name": "Gear", "Icon": "rocket-launch", "Action": { "Kind": "Keys", "Keys": [ "L" ], "Mode": "Tap" } } } } ],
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
| `KnobPage.cs` | A knob page drawn (the v3 look), and as runs for the knob |
| `KnobSync.cs` | The knob's pages (profiles, and the profile in use's functions) kept as the profiles are: drawn and sent only when they change; a page picked → the profile in use, a function → its action (`BoxEngine.Fire`); the firmware update |
| `Firmware\knob.bin` | The knob's firmware (the ButtonBox repo's `firmware/knob`, built) |
| `KnobLink.cs` | The knob's connection, USB or TCP (Core's `RetryGuard`); Search |
| `TouchPage.cs` | A touchscreen page drawn (a page of buttons, the System profile's; normal and lit, with its zones), and as runs |
| `TouchSync.cs` | The touchscreen's pages kept as the profile in use is: drawn and sent only when they change; a touch → its action |
| `IconLibrary.cs`, `IconPickerWindow.cs` (`DaisysApp.Controllers/Icons/`) | The icon library (Button2Key Remote's until 4.29.1b) |
| `BoxLink.cs` | Finding the box and talking to it (Core's `SerialPorts`, moved from SimEffects → Arduino in 4.29.1a) |
| `BindingWindow.cs`, `ActionRunner.cs`, `KeyCatalog.cs`, `KeyPicker.cs` (`DaisysApp.Controllers/Actions/`) | Button2Key's, shared: what an input does, and doing it. The window's `joysticks` adds Press a joystick button (`ActionKind.Joystick`, which `ActionRunner` leaves to the device) |
