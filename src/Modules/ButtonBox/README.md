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
| Screen | a list of screens of widgets per profile (the System profile: Tools, then All inputs, Switches, Knobs) | |
| 4 big holes | Buttons 1–4, push buttons under the screen | **Press**: ordinary inputs since 4.35.1q (each set to Show screen by default) |
| 2 rows of 4 | Switches 1–8, momentary toggles that spring back to the middle | **Up**, **Down** |
| 2 rows of 4 | Knobs 1–8, encoders that also press in | **Turn left**, **Turn right** (each click a short press), **Press** |
| Round | The round knob: picks the profile (below) | |

Under each control: what each of its inputs does: its **Description** when it has one (4.34.0t, to read as a keymap),
else what it sends (**J1 B5** = joystick 1, button 5).

**Binding map widget** (4.34.0t; the keyboard button right of the gear, or right-click the face → Make Widget): the
switches and knobs laid out as on the box (not the push buttons or the round knob), each with its name and what each
part does in the profile in use, lit as it's used; it follows profile changes by itself and is placed, sized,
see-through and click-through like every widget (right-click it to edit or delete it).

1. **Click a control** to pick it (or press it on the box: with the tab in front nothing is sent, the control lights up
   and is picked). A switch or knob has a **Name** at the top of its details (what it's for in this profile, e.g.
   Throttle; since 4.33.0g): shown under it on the face, on the **Bindings** widget, and on the round knob when it's used
   (a switch with no Name: its up's or down's Description, 4.34.0s). While it's used: a switch shows ▲ or ▼, a knob's pointer turns with it (a click is 30°) and it
   fills while pressed, and the input's line under it (bold blue) and its row on the right light up. Its inputs are listed on the right, each with **Change…** and **×** (clear).
2. **Change…** (or double-click the control) opens Button2Key's window with **Description** at the top (optional:
   shown at the top right of the box's screen for 2 s while it's pressed; empty: nothing) and **Press a joystick
   button** second, after **Press keys** (what a new one starts on): **Joystick** (1, 2…, as many as the box has) and
   **Button** (1–128). Anything else there is as in Button2Key.
3. **Profiles** on the left: **New**, **Copy**, **Delete**, and the arrows (the order, here and on the knob; System
   too). Each has its knob icon beside it: click it to choose one (games DA has widgets for have their own icons, first in
   the list). Picking
   one makes it the profile in use (the box and the knob change with it). Under them, the profile: **Profile** (its
   name, here and on the knob: typing a new one renames it), its
   **Games** (program names, or **Select App**), and **All2Joy** beside it (click twice): every switch and knob a
   button of the box's joystick, in the face's order (1–40), the push buttons left as they are (a new profile
   starts so). The joystick is the box's own USB device, there whenever the box is plugged in (DA only tells it which
   input presses which button, kept on the box). A game starting picks its profile (the setting for that is to move
   elsewhere; it stays on), and once that game stops it's back to **System** (since 4.35.1a; not if you picked a
   profile yourself meanwhile; the house toggle beside Enable Widget on the System profile turns it off). Under them, its page on the round knob: click it for its icon. The tray menu lists the
   profiles too. **Export…** saves every profile and the box's settings (the knob's direction, brightness) to
   one .zip; **Import…** on another PC loads them (a profile of the same name replaced; that PC's ports kept).
4. **System** (always there, anywhere in the list; can't be renamed or deleted) is the box's own profile. Its pages
   are like any profile's; **page 1** is **Tools** (the Brightness widget by default). Its inputs do what's
   set in it (no joystick buttons): by default **knob 1** turns the screen's brightness (5 % a click) and its press
   turns the screen off / on, each said at the top right ("Brightness 55%"); **knob 2** does the same for the round
   knob's screen (Knob brightness widget beside it; off is its backlight off and the panel asleep; knob firmware 1.7,
   since 4.33.0f). Its box commands work even with the tab
   in front. **Pages 2–4** have the **All inputs**, **Switches** and **Knobs** widgets (4.34.0p; fixed pages before):
   the box's inputs lit while they're used, to check the box by. They go on any page of any profile; while a page
   with one is showing, the inputs do nothing else. On Switches or Knobs, move a switch or turn a knob, then press
   **knob 8**: it's inverted in the box itself (its own setting, the only one: firmware 2.5), so it reads
   right in games and without the app too; inverted ones are marked INV.
5. **Linked to another module** (4.33.0b): any module's shortcut window (the joystick button beside a SimEffects
   volume, say) takes a press on the box as itself while it listens, with **ButtonBox only** to ignore keys and other
   controllers: the shortcut is the box's input ("ButtonBox Knob 2 — Turn left"), linked straight through Core, with no
   joystick button or key in between. A linked input does only that: what's set for it here, and its joystick button,
   are left alone. It shows under its control (⇢ and the shortcut's name) and on the right (**Linked: SimEffects ·
   Shaker · Master · Volume Down**), and the screen's header says the shortcut's name when it's pressed. Since 4.34.0y a
   link is in the **profile in use** when it was picked only ("ButtonBox Knob 2 — Turn left (Forza)"), and acts only
   while that profile is in use: for another profile, switch to it and add a second binding (the shortcut's +). × unlinks
   it from that profile only; renaming a profile keeps its links, deleting it drops them. The pencil beside it
   (4.34.0w) sets its **Description**, shown on the knob, the binding map and the screen instead of the shortcut's name.

**ButtonBox** at the top of the tab: **On** / **Off** (Off lets go of the box and the knob: their USB ports are free
for anything else, and both lines say **Off**), ↻ (look for the box again) and the gear (**ButtonBox
connections**: the box's port, **Automatic** or a COM port; the knob's, below; under each, its **Firmware** and two
buttons, see Firmware below). Under them, **Box** and **Knob**:
**Connected: COM3 (2.4)** (the port and its firmware) or **Disconnected** (hover for why).

In Button2Key's window, the last choice is **ButtonBox**: **Does** **Select profile** (and which), or the box's own
**Screen brighter**, **Screen dimmer** (5 % a press since 4.33.0b, 5–100 %) and **Screen off / on** (black while off;
box firmware 2.4; nothing is drawn or sent while it's off). The brightness and on / off are kept and sent when the box
connects. Dimming needs the screen's LED (backlight) pin on GPIO 44 instead of 3V3 (PWM); off works either way (with
the LED on GPIO 44 the backlight goes off too).

A new box gets the profile **Default**: every switch and knob input a button of joystick 1, in the face's order
(Switch 1 up / down = 1 / 2 … Knob 8 = 38–40); Button 1 shows its one screen.

### The screen (widgets)

Since 4.33.0a the 3.5" screen at the top is a **status screen**: each of the profile in use's **screens** is a grid
(**Grid** 1–4 × 1–4, 2 × 2 by default) with **widgets** on it, each filling the cells it covers: on a 2 × 2 page a
1 × 1 widget is a quarter of the screen and the 2 × 2 Dashboard all of it; on a 3 × 3 page a 2 × 2 widget takes 4 of
the 9 cells. Since 4.35.1q the screens are **one list**, in your order: the ButtonBox actions **Next screen** / **Previous
screen** and a **swipe** left / right across the round knob's screen (knob firmware 2.1) go through it, after the last the
first. **Show screen** (the ButtonBox choice when you set what an input does, then the screen) jumps to one; pressed
again it goes on to the next, twice quickly (400 ms) back to its own; the steps go on from where it jumped. The push
buttons are ordinary inputs (any binding; Make Joystick Buttons gives them 41–44): the 4 buttons' pages from before
were put in the list in order (each button's first, then its more; empty ones left out), each button set to Show its
first, so they do what they did. Click the screen on the box's face to set it up: **Screens**, the list (click one to
change it, also shown on the box; drag one by its grip to move it; the bin removes one; **+** adds one after the last;
the inputs that show each beside it), its **Name** (here only, "Screen 3" if none: the screen is
all widgets), **Show Name** (off: no name, line or what's pressed across the top, and the widgets have the whole
screen; since 4.33.0g) and **Grid**. Click an empty cell (dashed) or a widget, then pick the widget with the two
drop-downs (its group, then the widget; since 4.33.0n): picking one puts it in that cell, in place of what was there.
A widget also has its **Size** (across × down from its top left), the arrows to move it, and **Remove**; a widget placed
over others replaces them. The face shows the page live, as the box does. A widget with nothing to show (no game,
SimEffects off…) is a round red error icon on the box, or one icon in the middle when no widget on the page has data
(4.33.0n); a Star Citizen widget while the game runs but has nothing for it (loading, menus, not at a ship's controls)
is a blue standby icon instead, a ring with a dot (4.34.0r). Why is written in red under the screen in the tab. Across the top of every page (since 4.33.0b): its name on the left, and on the
right what's being pressed for 2 s (the binding's **Description**, or a linked shortcut's name; nothing if it has none).

| Widget | Size | Shows |
|---|---|---|
| CPU, GPU, RAM, VRAM | 1 × 1 | the load large (CPU / GPU: clock and temperature; RAM / VRAM: used / total GB) and the last minute's graph |
| CPU cores | 1 × 1 | every core's (thread's) load as a bar |
| Disk | 1 × 1 | the busiest disk's active time; read (cyan) and write (red) MB/s and their graph |
| Network | 1 × 1 | download large, upload under it, both graphed |
| Temps | 1 × 1 | CPU (red) and GPU (green) temperatures and their graph |
| Dashboard | 2 × 2 | shift lights (the game's, where it gives them), the gear, speed, revs, fuel, the pedals, lap, place, last and best laps |
| Relative | 1 × 2 | the cars around yours on track (iRacing), time to you; red a lap ahead (lapping you), blue a lap behind, grey in the pits |
| Position | 1 × 2 | your place (P5 / 22) and the field around you, the leader first, each car's time to you |
| Inputs | 1 × 1 | throttle, brake, clutch as bars and a 5 s trace; the steering |
| G-force | 1 × 1 | a dot in g rings with its last second as a trail; lateral and accel / brake g |
| Tyres | 1 × 1 | each tyre's temperature, blue cold to red hot (Forza, ACC; iRacing doesn't send them while driving) |
| Laps | 1 × 1 | the lap being driven, last and best, last against best |
| Fuel | 1 × 1 | fuel left and laps left at the last laps' use |
| Power | 1 × 1 | power (hp, or kW where metric), torque, boost and a 10 s graph (Forza) |
| iRacing: Dash | 2 × 2 | shift lights, the gear, speed, the time against your best lap and its bar, place, laps or time left, fuel laps, incidents (of the limit), brake bias (4.33.0n) |
| iRacing: Lap timing (F1) | 2 × 2 | the lap being driven, the time against your best, last and best laps, lap, time or laps left, incidents, place, the time of day |
| iRacing: Standings (F2) | 2 × 2 | the field in order (the leader first, yours in the middle): place, number, driver, best lap (purple the fastest), gap to the car ahead |
| iRacing: Relative (F3) | 2 × 2 | the Relative widget, larger |
| iRacing: Fuel (F4) | 2 × 2 | in the tank and its bar, a lap's use, laps left, what's needed to the end, laps to go, what's set to go in at the stop, fast repair |
| iRacing: Tyres (F5) | 2 × 2 | which tyres are changed at the stop (lit green), the pressure each is set to and now (cold), sets left |
| iRacing: Tyre info (F6) | 2 × 2 | each tyre's temperatures across it (left, middle, right) and its tread left |
| iRacing: Pit-stop adjustments (F7) | 2 × 2 | fuel, tyres, tear-off, fast repair, the repairs (required and optional), the car's own pit adjustments |
| iRacing: In-car adjustments (F8) | 2 × 2 | the car's settings that change on track (brake bias first, traction control, ABS, anti-roll bars…) |
| Brightness | 1 × 1 | the screen's brightness (or Off), a bar, and what turns it (Tools; the System profile's Tools page has it) |
| Knob brightness | 1 × 1 | the same for the round knob's screen (Tools; 4.33.0f) |
| All inputs / Switches / Knobs | 2 × 2 | the box's inputs lit while held (red; cyan for a moment when a knob turns), inverted ones marked INV; a page showing one is for checking: the inputs do nothing else (Show / Next / Previous screen still work), knob 8 inverts (Tools; 4.34.0p) |
| Star Citizen: Flight | 2 × 2 | a compass across the top, speed (m/s) and boost, altitude (sea level near a planet, else above the ground) and climb, hydrogen (left edge) and quantum fuel (right), master mode, gear, coupled, G |
| Star Citizen: Shields & hull | 2 × 2 | the ship with its shields round it (one ring, front / back, or four quarters, each by how full), shields and hull %, the HIT / MISL / PROX / SHLD lights, decoys and noise |
| Star Citizen: Systems | 2 × 2 | what's powered (power plant, engines, weapons, coolers, life support, gravity, sensors, shield generators and emitters), the ten warning lights (flashing as the game's), doors, lights, fuel |
| Star Citizen: Quantum | 2 × 2 | the drive's state (ready, spooling, travelling, cooldown), destination, spool, calibration and quantum fuel bars, distance, ETA |
| Star Citizen: Combat | 2 × 2 | the weapons (green ready, yellow not yet, dim unpowered), shields, hull, the preset, master mode, gimbals, decoys, noise |
| Star Citizen: Pilot | 2 × 2 | health, oxygen, food, water, where you are and whose law, the tracked contract, body temperature, heart rate, CrimeStat, aUEC (on foot too) |
| Star Citizen: On foot | 2 × 2 | rings for health, oxygen, food, water; body temperature, heart rate, outside temperature, breathable air (HELMET in red when not); gravity, pressure, radiation, on foot / EVA / seated (or drugged); where you are (4.33.0i) |
| Star Citizen: single readings | 1 × 1 | Speed, Altitude, Heading, Landing gear, Master mode, Flight mode (coupled, cruise, G-safe…), Shields (round the ship), Hull, Ship power, Warnings, Hydrogen, Quantum fuel, Quantum drive, Doors, Lights, Countermeasures, G-force, Health, Oxygen, Food, Water, Body temperature, Air, Radiation (4.33.0i), CrimeStat, Location, aUEC, Contract |
| Bindings | 2 × 2 | the switches and knobs where they sit on the face, each with its **Name** in the profile (dim: not named yet); best on a 2 × 2 page with Show Name off (Tools; 4.33.0g) |

The hardware widgets take Hardware → Performance's figures (it measures once a second anyway; nothing is measured
twice): values ease from one second to the next and graphs slide smoothly, 10 frames a second. The SimEffects ones
take the SimEffects profile in use's game, read only while a page showing one is on the box or the tab (shared with
SimEffects' own tools), at up to 30 frames a second. Temperatures and speeds are as the region shows them (°F and mph
where it isn't metric). Only what changed goes to the box (firmware 2.6), and a frame is drawn only once the box has
drawn the last one, so nothing piles up or flickers; the box draws the whole page's pixels at its SPI clock (10 MHz
for its long wires: a full page about a quarter of a second, `spi <MHz>` on the box makes it faster if the wires take
it). Firmware before 2.6 gets the whole page once a second.

The Star Citizen widgets (4.33.0h) read the game's own telemetry service (RSI's SDK 5.0.4: `sc.game.telemetry.v1` on
127.0.0.1:2942, about 20 frames a second; other tools such as RSI's launcher add-ons can read it at the same time), only
while one is showing, at up to 10 frames a second. In the game turn on Options → Comms, FOIP, VR & Head Tracking →
**Game Telemetry**. The passphrase comes from the game's files (`user.cfg`'s `server.game.telemetry.passphrase`, else
the one it saved in `user\client\0\Profiles\default\attributes.xml`, in the running game's folder or the usual
install places); if it isn't found, copy **Game Telemetry Passphrase** from the game into ButtonBox → Plugins → Star
Citizen (4.35.1h; it was in the connections window). A widget says why it's empty (the game isn't running, telemetry off, wrong passphrase, not at a
ship's controls). Nothing is sent to the game (no game actions). Each profile has its own pages; a profile coming into use
shows its first.

Without the app (nothing heard for 12 s) the box shows its own test screen: the last input (pressed or let go), what's
held, and "Waiting for Daisy's App"; the knob shows an analog clock and ignores turns and presses until the app is back.

A switch or knob reading the wrong way: on a page with the Switches or Knobs widget (the System profile's Button 3 or 4), move it, press knob 8. The
box keeps which way each reads (firmware 2.5: every switch and knob is swapped as wired, and `tinv <n>` / `kinv <n>`
swap one back), for games and the app alike; the app has no setting of its own for it (the Invert boxes went in
4.32.0l).

In the **System** profile the screen's first page is Tools, then pages with the All inputs, Switches and Knobs widgets:
every switch (up / down) and knob (turn right, press, turn left), then the switches alone, then the knobs alone.

Everything on it is drawn here in the knob's look (black, cyan and navy, red) and sent to the box as pictures; it
keeps each page until it's switched off, and gets them again when the app finds it.

### Plugins

(4.35.1h) The tab's **Plugins** page (beside **Profiles** at the top) is the Plugins Manager: every plugin, each on or
off, with a page of its own settings.

- **Display plugins** give the screen its widgets: Star Citizen (its passphrase), Elite Dangerous (its journal folder,
  `Saved Games\Frontier Developments\Elite Dangerous` unless set; widgets to come), iRacing, SimEffects, Hardware, Tools.
  One that's off isn't offered when a widget is picked (ones placed stay).
- **Control plugins** give the buttons and knobs commands: an input's binding → **Plugin command** → the plugin and a
  command. **Voicemeeter** (its Remote API, Core's `VoicemeeterRemote`): Restart audio engine (`Command.Restart = 1`),
  Show, Shut down, Input 1–8 / Bus 1–8 mute on / off, or Custom… (any script line, `Strip[0].Mute = 1; Bus[0].Gain = -6`).
  Its page says whether Voicemeeter is found and tries commands. One that's off does nothing.

The binding window (Button2Key's, shared) offers Plugin command while a control plugin is on, in Button2Key too.

### The round knob

The big knob at the bottom (a 1.28" round screen with its own ESP32-S3, on its own USB cable or WiFi) picks the **profile in use**: each
profile is a page there, in the profiles' order (**Up** / **Down** under the
profiles change it, for the list and the knob). Turn the knob to browse the pages, press to load one: the app makes it
the profile in use, and everything (the buttons, later the touchscreen) changes with it. After 8 s of browsing the knob
goes back to the one in use. A game starting picks its profile on the knob too; one picked on the knob is the one
in the tab, and one picked in the tab is the one on the knob.

**Functions:** once a profile is in use, the knob shows its functions instead (click the round knob on the box's face
to set them): a page each, turned through; **HOME** (touched, at the bottom of the screen) goes back to the profiles.
A function has a **Name**, an icon, and is a **Press** (pressing the
knob does its action) or a **Dial** (pressing starts adjusting: each click of a turn does **Turn left** or **Turn
right**, until it's pressed again). The actions are Button2Key's (keys, macros, the mouse, a program, a profile), sent
while ButtonBox is on and the app isn't the window in front. The arrows order them, the bin removes one.

A page is drawn here in the look designed for the knob (black, the cyan-to-navy ring, a red marker where the page is
among the others, from 9 to 3 o'clock, its icon, its name, a dot per page, PRESS TO LOAD or ACTIVE) and sent to the knob
as a picture; the profile card shows it (click it for its icon: the icon library Button2Key
Remote uses), and the box's face shows the page in use. **Knob** in ButtonBox connections (the gear) is how it's connected:
**USB: Automatic** (the default: every Espressif port in USB-Serial/JTAG mode is asked), a COM port, or **Network
(WiFi)**: its address (`bbknob.local`, or an IP address) and **Search**, which looks for it on this PC's networks (its
name, then every address on port 8271) and uses the one it finds (a menu when there are more). The line under it says
where it's connected, or why not (and the tab's **Knob** line, hovered). **Invert Knob**
(in the same window; on: it browsed backwards as built) is sent to it (firmware 1.3).

**Firmware** (since 4.33.0g; ButtonBox connections, under the box and under the knob): the version it has, and two
buttons. **Download** (↓) gets the latest `box.bin` / `knob.bin` from GitHub (`FirmwareSource` in ButtonBox.json: the
module's `Firmware` folder on the repo's main branch); if that can't be reached, it offers the copy that came with
the app. **From a file** picks a .bin on this PC. Either way the file is checked (an ESP32-S3 app answering
`bbbox <version>` or `bbknob <version>`: the wrong device's is refused), asked about, and flashed over USB by the app
itself (no esptool: the ESP32-S3 ROM bootloader's protocol, `EspFlasher.cs`): the box is restarted into its
bootloader by the 1200-baud touch (its ROM's port is a new one), the knob by DTR / RTS; the app goes to 0x10000,
otadata is erased (so it runs even after a WiFi update), it's checked by MD5 and restarted. The box and knob links
let go of the ports meanwhile. The knob on the network is sent it over WiFi instead (its `/update`).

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
| PC | `tpages <n>` | the screen's pictures (4; since 4.35.1q DA draws the screen showing into the first, `tshow 0`) |
| PC | `timg <i> <bytes>`, `tlit <i> <bytes>` then the bytes | page i, and page i lit: 480 × 320, runs as the knob's |
| PC | `tzones <i> <kind>,<arg>,<x>,<y>,<w>,<h> …` | page i's buttons (`c`, a cell) and lights (`l`, an input); `p` (a tab, before 4.32.0j) still works |
| PC | `tshow <i>` | the page to show (2.6: black until it has one) |
| PC | `tblit <i> <x> <y> <w> <h> <bytes>` then the bytes → `ok` | (2.6, widgets) a rectangle of page i, packed: a byte n, then n + 1 pixels as they are (n < 128) or one pixel for n − 127 of them; RGB565 big-endian, row by row; paced as a picture, `ok` once drawn (the next is sent then) |
| PC | `spi <MHz>` → `spi <MHz>` | (2.6) the screens' SPI clock, kept by the box (10 by default) |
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
| PC | `bright <5-100>`, `screen off` / `screen on` | the backlight in percent (kept on the knob); off: backlight 0 and the panel asleep (1.7: sent only to 1.7 on) |
| PC | `nimg <bytes>` + bytes | a switch or knob of the box was just used: its name (the profile's, else its own) as DA drew it (Segoe UI Light): the letters' coverage over the icon's rectangle (x 40, y 52, 160 × 66) as runs of (count u8, coverage u8); shown at once over the icon, 3 s, faded out (1.9: sent only to 1.9 on; 1.8 had `name <text>`) |
| PC | `mode fn` / `mode home` | its functions (sent when a profile comes into use; home when it has none) or the profiles |
| Knob | `pick <i>` | page i was pressed |
| Knob | `showing <0/1> <i>` | (2.0) the page showing changed (0 profiles, 1 functions), turned to or back to the one in use: the tab's knob shows it too; nothing's picked until a press |
| Knob | `fn <i>`, `turn <i> <-1/1>`, `home` | a function pressed, a dial's click left / right, HOME touched |
| Knob | `swipe left` / `swipe right` | (2.1) a finger swiped across the screen (50 px or more, mostly sideways): the box's next / previous screen |
| Knob | `busy` | (to a second copy of the app, while the first still pings) |
| PC | `ping` every 5 s → `pong` | nothing for 15 s: lost |

The knob keeps the pages in its flash, so they show when it's switched on, before the app connects. Its firmware
comes with the module (`Firmware\knob.bin`, version `KnobSync.BundledFirmware`), posted to the knob's `/update`.

## Files

| File | |
|---|---|
| `%APPDATA%\DaisysApp\ButtonBox.json` | On / off, the profile in use, auto-switching, the knob's way (`KnobOnNetwork`, `KnobPort`: empty = USB Automatic) and address (`KnobHost`), `KnobReverse`, the box's port (`BoxPort`, empty: Automatic), Star Citizen's telemetry passphrase (`ScPassphrase`, empty: the game's files) and port (`ScPort`, 2942), plugins off (`PluginsOff`), Elite's journal folder (`EliteFolder`) |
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
| `ButtonBoxView.cs` | The tab: on / off and the box, the profile (its games), the profiles; the face; the control picked; the Plugins page |
| `Plugins/BoxPlugins.cs` | The plugins (`BoxPlugin`: display or control, its widget group, its settings page) and Voicemeeter's commands (4.35.1h) |
| `PluginActions.cs` (`DaisysApp.Controllers/Actions/`) | Control plugins (`IActionPlugin`) for `ActionKind.Plugin`, run off the runner's thread |
| `BoxLayout.cs` | The face: its controls and their input ids |
| `BindingMap.cs` | An input's words (`Binding.Text`), and the binding map widget (Core's `Widget`) |
| `BoxProfiles.cs` | The settings, the profile format and where profiles are saved |
| `BoxEngine.cs` | The thread: the box's inputs through Button2Key's `ActionRunner` (a knob's click a 40 ms press), the joystick map for the box, a game starting picking its profile |
| `KnobPage.cs` | A knob page drawn (the v3 look), and as runs for the knob |
| `KnobSync.cs` | The knob's pages (profiles, and the profile in use's functions) kept as the profiles are: drawn and sent only when they change; a page picked → the profile in use, a function → its action (`BoxEngine.Fire`); the firmware update |
| `Firmware\knob.bin` | The knob's firmware (the ButtonBox repo's `firmware/knob`, built) |
| `KnobLink.cs` | The knob's connection, USB or TCP (Core's `RetryGuard`); Search |
| `TouchPage.cs` | The screen's sizes, pages' names, pictures as runs (the old pages of buttons) |
| `TouchSync.cs` | The screen's pages kept as the profile in use is: the page showing (a checking page: an inputs widget on it); the widget page to `LiveScreen`; what's pressed (Description, link, a box command done) to its header |
| `Widgets/LiveScreen.cs` | The widget page showing, live: each widget drawn on its own thread at its frame rate, only what changed packed and sent (`tblit`), a frame only once the box took the last; the tab's picture |
| `Widgets/WidgetCatalog.cs` | Every widget (id, group, name, size) and a widget's place on the screen |
| `Widgets/InputWidgets.cs` | All inputs, Switches, Knobs: the box's inputs lit (from the engine), the flips marked |
| `Widgets/WidgetDraw.cs` | `LiveData` (the frame's figures), `LiveWidget`, and the look (`WDraw`: the knob's, dark: tile, title, `Panel`/`Lit` boxes, graph, bars, times) |
| `Widgets/ScFeed.cs`, `Widgets/ScWidgets.cs` | Star Citizen's telemetry (HTTP/2 gRPC by hand, the frame decoded with a small protobuf reader; the passphrase found in the game's files) and its widgets (4.33.0h) |
| `Widgets/IRacingWidgets.cs` | iRacing's dash and a widget for each of its black boxes (F1–F8), from `SimReading.Vars` (iRacing's own variables, passed on by SimEffects; 4.33.0n) |
| `Widgets/HardwareWidgets.cs`, `Widgets/SimWidgets.cs` | The widgets, from Core's `HardwareFeed` (Performance's samples) and `SimFeed` (SimEffects' telemetry: `Telemetry/LiveBridge.cs` there) |
| `IconLibrary.cs`, `IconPickerWindow.cs` (`DaisysApp.Controllers/Icons/`) | The icon library (Button2Key Remote's until 4.29.1b) |
| `BoxLink.cs` | Finding the box and talking to it (Core's `SerialPorts`, moved from SimEffects → Arduino in 4.29.1a) |
| `BindingWindow.cs`, `ActionRunner.cs`, `KeyCatalog.cs`, `KeyPicker.cs` (`DaisysApp.Controllers/Actions/`) | Button2Key's, shared: what an input does, and doing it. The window's `joysticks` adds Press a joystick button (`ActionKind.Joystick`, which `ActionRunner` leaves to the device) |
