# Daisy's App: version history

What changed in each release, newest first. (The [README](README.md) describes the app as it is now, and each
module's guide describes that module.)

**4.36.1**
- **SimEffects → Analysis (FH6):** **The Marathon** (a 47 km sprint) is one of the app's tracks: its races are recorded,
  by name, from now on.

**4.36.0**
- **SimEffects → Analysis (FH6):** the Event Lab track **Yoshimura Circuit** (by MISTERX74) is one of the app's tracks:
  its races are recorded, by name, from now on (they were on "none of the app's tracks", so no lap was kept).
- **AI → DI** (the 🌼 button): an assistant to talk to over a game. Click its crystal daisy, or turn on "Hey Daisy" (or a
  wake word of your own), and ask: it answers aloud in a few words, with the rest on a whiteboard; it keeps the conversation, looks
  things up, copies and pastes for you, and stops at "Daisy, stop". End a request with "reply silently" for no voice.
- **AI → DI and 🎤:** speech is understood by a modern model on your PC (downloaded once, 660 MB), and friends in Discord don't
  hear you talk to it.
- **Gaming → ButtonBox:** **plugins** (Star Citizen, Elite Dangerous, iRacing, SimEffects, Hardware, Tools, and Voicemeeter
  with its commands); the screens are one list with Next / Previous screen and a swipe on the round knob (firmware 2.1);
  the 4 push buttons are ordinary inputs; back to System when a game stops; low food and water flash in Star Citizen.
- **Button2Key, Button2Key Remote, ButtonBox:** **Press a media key**; keys and mouse reach programs run as administrator
  (Star Citizen).
- **Audio → Noise:** your voice no longer drops in and out while a game or music plays; more of the game is gone.
- **Video → Webcam** starts again when another program still has the last one open.

**4.35.1s** (local)
- **Video → Webcam starts again** when Discord or a browser still has the last one open. It said "already in use by another copy of Daisy's App"
  with no other copy there, mostly after the app had restarted for an update, until that program was closed. Now it carries on in the same
  camera, and says so only when another copy really is sending.

**4.35.1r** (local)
- **AI → DI: end a request with "reply silently"** and it says nothing: the answer is on the whiteboard, the clipboard or pasted, as you asked.

**4.35.1q** (local)
- **Gaming → ButtonBox: the screens are one list**, in your order (click the screen on the face: **Screens**; drag to move,
  **+** to add). **Next screen** / **Previous screen** go through it, after the last the first.
- **The 4 push buttons are ordinary inputs:** any binding. **Show screen** (the ButtonBox choice, then the screen) jumps to one;
  pressed again, the next. Your buttons' pages were put in the list in order and each button set to show its first, so they
  work as before.
- **Swipe left / right on the round knob's screen** for the next / previous screen (knob firmware 2.1: gear → Knob → Download).

**4.35.1p** (local)
- **AI → DI says only the answer:** "45.4 kilograms", not your question back in a sentence. The whiteboard has more when it's needed, a few lines
  unless you ask for a long answer.

**4.35.1o** (local)
- **AI → DI: "Daisy, stop"** while it's talking (or just "stop") silences it at once, without the wake word. Only the voice stops: the answer
  still goes on the whiteboard. It works while the wake word is on.
- **The wake word is yours to pick** (the gear → **Wake Word**): "Computer", "Okay Jarvis"… **Train…** has you say it 5 times, for a name that isn't
  said as it's written: DI learns how you say it.
- **Compact** says nothing any more, and its button is gray from the click until your next question.
- A short question said quickly in one go with the wake word is no longer dropped.

**4.35.1n** (local)
- **AI → DI and 🎤: friends no longer hear what you say to it.** Windows can't mute one program's recording, only the whole device, so
  muting Discord on DI's input was undone each time. Now the devices others record are muted whole, DI's input too when your voice comes
  through Audio → Noise, and all of them come back after. If a program can still hear you, the whiteboard names it and its device.
- **DI pastes:** "paste that system name for me" puts it on the clipboard and presses Ctrl+V in the window you're in, never Enter. If you've
  moved to another window, it's only on the clipboard.
- **DI's voice has its own device** (the gear → **Voice Plays On**): Windows' default communications device, unless you pick another.
- **The whiteboard shows the session's size** at the top: tokens in its context, and your plan's 5 hours and week; more in its tooltip.

**4.35.1m** (local)
- **AI → DI: say "Hey Daisy"** instead of clicking, once **Listen for "Hey Daisy"** is on (the gear; off to start with), while DI is open.
  Go straight on ("Hey Daisy, what's…") or wait for the flower to open. It's heard by a small model on this PC, checked by the
  good one: if you didn't say it, DI stops listening within a second or so and sends nothing.
- **DI stops listening by itself** when you've stopped talking for 1.5 seconds (**Stop After a Pause**: Off, or 1 to 3 seconds), so a click
  is enough too. **Listen After an Answer** (off) gives you 5 seconds to go on without the name.

**4.35.1l** (local)
- **Audio → Noise: your voice no longer drops in and out while a game or music plays.** It now subtracts what the speakers play
  (left and right, each by its own way to the mic) instead of turning the mic down while it hears it. In tests with a game as
  loud as the voice, the voice was cut 37% of the time before and 0% now, with more of the game gone. Any gaps go in the log.
- Its sound threads go ahead of a busy game's, and it keeps more sound ready after a gap.
- **AI → DI and 🎤: nobody else hears you while you talk to it.** Noise sends silence on, and other programs recording DI's input
  (Discord) hear silence, until you're done.

**4.35.1k** (local)
- **Gaming → ButtonBox, Star Citizen On foot:** water (and food, health, oxygen) read right when the game sends them
  without a maximum: 3% water showed as a full ring. Low food or water (under 25%) now flashes its ring and the
  status chip says **DRINK!** / **EAT!**; the Food and Water widgets say it under the figure. The vitals the game sends
  go to the log once a minute.

**4.35.1j** (local)
- **AI → DI and 🎤 mute only your speakers while listening:** Windows' default playback device, and nothing else. Before, every
  program on every device was muted. Any program an earlier build left muted is unmuted.
- A recording that failed could leave the sound muted: fixed.

**4.35.1i** (local)
- **AI → DI puts things on your clipboard:** ask it to ("put that on my clipboard", "copy the third one") and paste. Text, a
  table (into Excel's cells) or a picture; the whiteboard shows what went there.

**4.35.1h** (local)
- **Gaming → ButtonBox: plugins.** The tab has two pages, **Profiles** and **Plugins**. The Plugins Manager lists
  display plugins (Star Citizen, Elite Dangerous, iRacing, SimEffects, Hardware, Tools: where widgets' figures come
  from) and control plugins (Voicemeeter), each on or off with a page of its own settings. Star Citizen's passphrase
  moved there from the connections window; Elite Dangerous has its journal folder (its widgets are next).
- **Voicemeeter plugin:** an input set to **Plugin command → Voicemeeter** restarts its audio engine
  (`Command.Restart = 1`, as the Stream Deck plugin sends), shows or shuts Voicemeeter down, mutes an input or bus on and
  off, or sends any script line (Custom…). Its page tries commands and script lines.
- **Plugin command** is a new choice in every binding window (Button2Key's too) while a control plugin is on.

**4.35.1g** (local)
- **AI → DI and 🎤 hear you through Audio → Noise again:** muting other sounds while listening also muted the cleaned
  microphone Noise sends on. What Noise sends is now left alone.

**4.35.1f** (local)
- **AI → DI is a session you talk to:** it keeps what you've told it (also after closing and opening DI) until you say
  "**new session**"; "**compact**" compacts it and "**stop**" stops it. It no longer assumes you're in a game. It has the tools a tab
  has, and asks before using any but the web: click Allow or say yes or no.
- **The whiteboard is the conversation**, as a chat: what you said, and each answer in full under the sentence that was read out, with
  tables and lists to select and copy (Copy: the selection or the last reply; right-click: a line, link, picture or reply).
  Under it, what DI is doing, and a box to type or paste text and pictures in.
- **While it listens (DI and 🎤), every other sound on the PC is muted**, and comes back as you stop.
- **The widget is only the flower**, smaller, with no words on it. Amber means it's asking you something.

**4.35.1e** (local)
- **AI → DI and 🎤 understand you:** what you say is now turned into text by a modern speech model (NVIDIA's Parakeet) instead
  of Windows' old dictation. It still runs on this PC, so nothing you say is uploaded. It's downloaded once, the first time DI is
  opened or 🎤 is held (660 MB), and takes about 0.8 GB of memory while in use (unloaded after 10 minutes without). English
  only: with Windows in another language, Windows' dictation is used as before.
- **AI → DI** shows the microphone it's listening to, and says so when no sound came from it.

**4.35.1d** (local)
- **Button2Key, Button2Key Remote, ButtonBox:** **Press a media key** in What it does: Play / pause, Stop, Next and
  Previous track, Volume up and down, Mute (they were only in the keys box's right-click menu).
- **Gaming → ButtonBox:** a new assignment starts on **Press keys**; Press a joystick button is second in the list.

**4.35.1c** (local)
- **AI → DI** (the 🌼 button between Auto-Compact and Search): an assistant to talk to over a game or anything else. A
  see-through crystal daisy on the desktop (a widget) that opens, bends and spins with what it's doing: click it to talk,
  again to stop. It uses the AI and account of the session showing, looks things up on the web, answers aloud in a
  sentence or two and puts what's worth copying (lists, links, tables, pictures) on a small whiteboard window. A gear on it sets
  keys or controller buttons for Talk / Mute, Push to Talk, Push to Mute and the whiteboard. It never opens by itself.

**4.35.1b** (local)
- **Keys to programs run as administrator** (Star Citizen): everything that presses keys or the mouse (Button2Key,
  Button2Key Remote, ButtonBox, Tools → Keyboard…) now reaches them without starting Daisy's App as administrator. A
  small helper with administrator rights sends them while such a program is in front; it starts by itself (a task
  beside the Update one, no question from Windows) and closes with the app.

**4.35.1a** (local)
- **Gaming → ButtonBox:** when the game that picked a profile stops, the box goes back to **System** (unless you
  picked a profile yourself meanwhile). The toggle for it is beside Enable Widget on the System profile (on at first).

**4.35.1**
- **Gaming → ButtonBox:** a green **ButtonBox** bubble in the title bar while it's on.
- **Title bar bubbles** are in alphabetical order.
- **Gaming → ButtonBox:** new icons for Forza Horizon (a checkered flag) and Elite Dangerous (an eagle).

**4.35.0**
- **Gaming → ButtonBox:** a **binding map widget** on your monitor (the switches and knobs as on the box, each part's
  Description, lit as they're used), shown only for the profiles you turn it on for (the 4 × 4 grid icon beside
  All2Joy); the box's screen **Bindings** widget drawn the same way, live.
- **Gaming → ButtonBox:** box inputs linked from other modules' shortcuts belong to one profile (unlinking takes them
  off that profile only), with a pencil for their Description; a **+** on any shortcut adds another key or button
  (Core 0.78–0.79).
- **Gaming → ButtonBox:** right-click a switch or knob on the face to **Copy**, **Paste**, **Clear** or make it
  joystick buttons; each profile comes back on the screen page it showed last; push buttons wrap round their pages;
  the System profile's input pages are widgets and the profile can be moved.
- **Gaming → ButtonBox:** the round knob: the tab's knob follows the page the real knob is turned to (knob firmware
  2.0), names a word a line, a bigger marker between 9 and 3 o'clock, positions kept, and each profile's icon picked in
  the Profiles list, with icons for iRacing, Forza Horizon, Elite Dangerous, Star Citizen, GTA VI, Cyberpunk 2077 and
  Overwatch. Subtext is gone.
- **Gaming → ButtonBox:** box firmware 2.7 (no knob turns lost while the screen is drawn), firmware checks in the
  gear's window, flashing fixes; Star Citizen standby icon, On foot's air check, temperatures in °C.
- **Gaming → Devices:** **Restore** and **Force** put shuffled devices back (joystick numbers and DirectInput's order),
  wheels moved with all their parts, a picture of what changed, profiles to compare against, **Restart** for programs
  closed to force an order.
- **Audio → Noise:** **Keep my voice** (your voice no longer cuts out over a loud game), a one-sided mic no longer
  halved, Voicemeeter's outputs named by their bus.

**4.34.0zh** (local)
- **Gaming → ButtonBox:** the knob's red marker for the profile pages stays between 9 and 3 o'clock (it went most of
  the way round), and it's half as big again. Each profile in the list has its knob icon beside it: click it to choose
  one; the icon picker starts with new icons for iRacing, Forza Horizon, Elite Dangerous, Star Citizen, GTA VI, Cyberpunk
  2077 and Overwatch. The knob's Subtext (profiles' and functions') is gone, and with it the line under the name.

**4.34.0zg** (local)
- **Gaming → ButtonBox:** the tab's round knob follows the real knob's page as it's turned (4.34.0zf's never got the
  knob's word for it), and the screen's Bindings widget's text is a little smaller.

**4.34.0zf** (local)
- **Gaming → ButtonBox:** **Enable Widget** works as it should: the binding map shows only while a profile with it on
  is in use, however the profile changes (a game, the knob, the list); off at first for every profile (turn it on for
  the ones you want it in). Making the widget turns it on for the profile in use.
- **Gaming → ButtonBox:** the round knob in the tab shows the page the real knob is turned to, as the knob does; the
  profile only changes when the knob is pressed (knob firmware **2.0**, bundled: gear → Knob → Download).

**4.34.0ze** (local)
- **Gaming → ButtonBox:** the binding map widget and the screen's Bindings widget have less room around the text, so
  the text is larger in the same boxes (on the screen: as large as the most lines in a box allow).

**4.34.0zd** (local)
- **Gaming → ButtonBox:** the screen's **Bindings** widget is drawn like the desktop binding map: each switch and knob
  a box with your name for it (if any) and what each part does (its Description, or a linked shortcut's words; "—"),
  lit live as it's used. It follows links made or removed in other modules.

**4.34.0zc** (local)
- **Gaming → ButtonBox:** the binding map's per-profile switch is an icon (a 4 × 4 grid, "Enable Widget"), green while
  on, in the app's chip style; the System profile's long note is gone.

**4.34.0zb** (local)
- **Gaming → ButtonBox:** **Map widget** beside All2Joy (in the System profile, beside its name): the binding map
  widget shows while that profile is in use, or not (on at first).
- **Gaming → ButtonBox:** a push button under the screen pressed on its last page goes back to its first (it stayed on
  the last).

**4.34.0za** (local)
- **Gaming → ButtonBox:** a name shown on the round knob puts each word on a line of its own, each centred.
- **Updates:** LAN builds go on after z with za, zb, zc… (a build from before takes 4.34.0za as 4.34.0z built later,
  so it's still offered).

**4.34.0z** (local)
- **Gaming → ButtonBox:** each profile's screen comes back on the page it showed last (Star Citizen's On foot page
  after DA starts again, or when the profile comes back into use), not its first.
- **Gaming → ButtonBox:** the binding map widget has no title and no "Switch 1" / "Knob 1" (only names you gave), and
  is narrower for its height.
- **Gaming → ButtonBox:** right-click a switch or knob on the face: **Copy**, **Paste** onto one of the same kind
  (everything comes over: what each part does, its name, Descriptions, links to other modules' shortcuts), **Clear…**
  (asks first) and **Make Joystick Buttons** (each part its own button of the box's joystick, as All2Joy numbers them).
- **Core 0.79:** `BoxInputs.Link(hotkey, input, profile)`.

**4.34.0y** (local)
- **Gaming → ButtonBox:** a box input picked in another module's shortcut window (SimEffects → Shaker's volume, say) is
  linked in the box's **profile in use** only, and acts only while that profile is in use; for another profile, switch
  to it and add a second binding (the shortcut's +). Unlinking (the × in the box's tab) takes it off that profile only.
  A renamed profile keeps its links; a deleted one's go. Links made before this belong to the profile in use when DA
  starts. The shortcut window shows the profile: "ButtonBox Knob 1 — Turn right (Forza)".
- **Core 0.79:** `BoxInputs` per profile (`Profile`, `Value(input, profile)`, `ProfileOf`, `LinksOf(input, profile)`,
  `Unlink`, `RenameProfile`, `DropProfile`); `Hotkey.Unbind(value)` takes one value off a binding.

**4.34.0x** (local)
- **Gaming → Devices:** **Update** *profile* is there too when a wheel's parts are mixed up: it accepts them as they are,
  for every profile, and Force keeps them so. If Windows changes them again, the card says so.

**4.34.0w** (local)
- **Gaming → ButtonBox:** an input linked to another module's shortcut has a pencil beside its link: its
  **Description**, shown on the round knob, the binding map widget and the screen's header in place of the
  shortcut's own name (empty: that name). Kept in the profile.

**4.34.0v** (local)
- **Gaming → ButtonBox:** the binding map widget shows only each part's Description ("—" without one; no arrows or
  joystick buttons), each block centred.

**4.34.0u** (local)
- **Gaming → ButtonBox:** Star Citizen's On foot widget: Air shows a big green check when the air is breathable (HELMET
  in red when it isn't), and Status says WALK for on foot.

**4.34.0t** (local)
- **Gaming → ButtonBox:** the face shows each input's **Description** when it has one (else what it does), a size
  larger, to read as a keymap. New **binding map widget** (the button right of the gear, or right-click the face →
  Make Widget): the switches and knobs laid out as on the box (not the push buttons or the round knob), each with its
  name and what each part does in the profile in use, lit as they're used; it follows profile changes by itself, and is
  placed, sized, see-through and click-through like every widget.

**4.34.0s** (local)
- **Gaming → ButtonBox:** a switch with no name of its own shows its up's or down's **Description** on the round knob
  when it's moved (its own name, "Switch 3", only when that's empty too).

**4.34.0r** (local)
- **Gaming → ButtonBox:** a Star Citizen widget with nothing to show while the game is running (loading, in the
  menus, not at a ship's controls) shows a blue standby icon (a ring with a dot) instead of the red error icon; red
  is kept for the game not running or not reachable. Why is still shown in the tab.

**4.34.0q** (local)
- **Gaming → Devices:** programs closed to force an order have a **Restart** button each, and **Restart All**: started
  again as they were (the same options and folder, as administrator only if they were). × leaves them closed. A Windows
  service, a Store app or part of a program that's still running is greyed, and its tooltip says why.
- **Gaming → Devices:** Force moves a wheel with all its parts. Moved without its third, the Fanatec got another joystick
  number and another id, so games could lose it, and some orders couldn't be made ("Windows kept its own order"). A wheel
  mixed up this way is shown, and Force puts it and the profiles right.

**4.34.0p** (local)
- **Gaming → ButtonBox:** the System profile's pages of inputs are widgets now: **All inputs**, **Switches** and
  **Knobs** (2 × 2, under Tools), so they go on any page of any profile, and the System profile's pages are ordinary
  pages (more than one per push button too). Its pages are made into these once, so it looks and works as before.
  While a page with one of them is showing, the inputs only light it (on Switches or Knobs, knob 8's press inverts the
  switch or knob used last). The System profile can be moved anywhere in the list.

**4.34.0o** (local)
- **Gaming → ButtonBox:** the Hardware widgets (CPU, GPU, Temps) show temperatures in °C always.

**4.34.0n** (local)
- **Gaming → Devices:** **Force** no longer stops at a Fanatec wheel because Daisy's App itself has it open: the app
  kept the wheel's force-feedback driver running, also with ForzaWheel and SimEffects off. If other programs have a
  device open, the message names all of them.
- **Gaming → Devices:** a device's joystick number that went to another part of a wheel while the device was being moved
  is given back to it (older games couldn't see the device).

**4.34.0m** (local)
- **Gaming → Devices:** pick any profile in the card on top to see how what's plugged in now differs from it, and **Force**
  its order. The one that fits is picked by itself. A profile with a device that isn't plugged in is greyed, and its
  tooltip says which.
- **Gaming → Devices:** Windows' two numberings each have their own picture (**Joystick Numbers**, **DirectInput Order**),
  both sides counted from 1 with arrows to where a device belongs. One that's all right is just a line.

**4.34.0l** (local)
- **Shortcuts:** a **+** beside a shortcut's × adds another key or button that does the same, in a row of its own
  under it (its × removes it). Clearing the shortcut itself puts its first extra in its place. (Core 0.78:
  `Hotkey.Extras`, kept by Core in Shortcuts.json, so every module's shortcuts have it.)
- **Gaming → ButtonBox:** each knob's position (its pointer in the tab) is kept, so it still matches the real knob when
  the app starts again. Reset Position puts it right if a knob was turned while the app was closed.

**4.34.0k** (local)
- **Gaming → Devices:** the picture of what changed is in the order of the joystick numbers, on both sides. A device that
  moved in DirectInput's order has its place in it beside its name.

**4.34.0j** (local)
- **Audio → Noise: Keep my voice** (Off, **Balanced**, Most): your voice no longer cuts out when you talk over a loud
  game or music. More of it lets more of the game through. Noise suppression Off keeps the voice best.

**4.34.0i** (local)
- **Gaming → ButtonBox:** a knob's settings have a **Reset Position** button beside its name: turn the real knob to
  its 0, click it, and the knob's pointer on the picture goes back to the top to match.

**4.34.0h** (local)
- **Gaming → ButtonBox: round knob firmware 1.9.** The name of what you just pressed shows at once (no fade in), in a
  thin font (Segoe UI Light, the profile name's family), smaller and lower, halfway between the top and the profile's
  name. The knob's profile pages no longer say PROFILES on top, and the profile in use says ACTIVE (was IN USE).

**4.34.0g** (local)
- **Gaming → ButtonBox: round knob firmware 1.8.** Using a switch or knob on the box shows its name (the one you gave
  it in the profile, else "Knob 3") on the round knob, in place of the page's icon: it fades in, stays 3 seconds and
  fades out. Flash it from the gear (Knob → Download).

**4.34.0f** (local)
- **Gaming → Devices → Restore:** when a restart or another USB port has shuffled your devices, one button puts them back
  as the profile has them: DirectInput's order as well as the joystick numbers. Every profile's row has it too.
- **Gaming → Devices:** the list of changes is now a picture: what's plugged in now beside the profile, an arrow from each
  device that moved to where it belongs. Only the ones that really moved are marked, and it's compared with the profile
  that has the same devices (it was the last one used, so racing gear was held against Flight).
- **Gaming → Devices:** a new profile is saved with the **+** beside Profiles; **Keep This Order** makes the order as it is
  now the profile's.

**4.34.0e** (local)
- **Audio → Noise:** a mic plugged into one input of an audio interface (sound on the left only) is no longer halved:
  the empty side is left out, so the cleaned mic is 6 dB louder. Turn **Level** down if you had turned it up for this.
- **Audio → Noise:** Voicemeeter's outputs are listed with their bus (B1, B2, B3), as its buttons call them.

**4.34.0d** (local)
- **Gaming → ButtonBox:** flashing the box no longer stops with "COMx isn't there": the box restarting into its
  bootloader as soon as its port is opened is what should happen, and flashing now carries on with it.

**4.34.0c** (local)
- **Gaming → ButtonBox:** flashing the box no longer fails with "COMx is in use by another program" while a live
  widget is on its screen (the app now lets go of the box's port straight away, and the flasher waits for it).

**4.34.0b** (local)
- **Gaming → ButtonBox:** the gear's window checks for new box and knob firmware when it opens ("2.7 available" /
  "up to date" next to each), and a new button checks again. Download now flashes the newest firmware: GitHub's, or
  the copy that came with Daisy's App if that one's newer.

**4.34.0a** (local)
- **Gaming → ButtonBox: box firmware 2.7.** Knob turns and presses are no longer lost while the box's screen is
  being drawn (its switches and knobs are read on their own, every millisecond). Flash it from the gear.
- **Gaming → ButtonBox:** the gear's window opens again after the first time (it showed "Something went wrong").

**4.34.0**
- **Gaming → ButtonBox: the box's screen is a status screen of widgets.** Each profile's pages (as many as you like on
  each push button: pressed again, the next; twice quickly, the first) hold widgets picked from drop-downs: system,
  sim racing, **iRacing** (a dash and one for each black box, F1–F8) and **Star Citizen** (ship, Pilot vitals, On
  foot…), all in the round knob's dark look. A widget without its data shows a red icon; why is written in the tab.
- **Gaming → ButtonBox:** the box's and the knob's firmware from the app (the gear), the knob's screen dimmed or turned
  off, **All2Joy**, names for the switches and knobs with a Bindings widget, and inputs linked straight to other
  modules' shortcuts.
- **Status overlay:** shortcuts picked one by one.
- The details are in the local builds since 4.33.0 (4.33.0a–n, below).

**4.33.0n** (local)
- **Gaming → ButtonBox: a red error icon when a widget has nothing to show.** A widget without its data (the game
  not running, SimEffects off…) is only a round red icon in its middle on the box, or one in the middle of the screen
  when nothing on the page has data; why is written in red under the screen in the tab, not on the box.
- **Gaming → ButtonBox: picking a widget is two drop-downs** (its group, then the widget) instead of a button for
  every widget; picking another one replaces the widget in that cell.
- **Gaming → ButtonBox: iRacing widgets** (a new group): iRacing's dash (gear, speed, the time against your best lap
  and its bar, place, laps or time left, fuel laps, incidents, brake bias), and one 2 × 2 widget for each of iRacing's
  black boxes: Lap timing (F1), Standings (F2), Relative (F3), Fuel (F4: in the tank, a lap's use, laps left, what's
  needed to the end, what's set to go in, fast repair), Tyres (F5: which are changed at the stop, the pressures set and
  now, sets left), Tyre info (F6: temperatures across each tyre and tread left), Pit-stop adjustments (F7) and In-car
  adjustments (F8: brake bias, traction control, ABS… whatever the car has). Display only: nothing is sent to iRacing.
  (SimEffects now passes iRacing's own figures on; Core 0.77.)

**4.33.0m** (local)
- **Gaming → ButtonBox: the widgets in the knob's look, much darker.** The boxes (Body, Heart, Outside, the lap and
  position cells, the contract…) are black with a thin blue outline instead of solid blue; bars, rings and dials are
  thin outlines on a dark track, the filled part only a dark shade of its colour; warning and power lights are dark
  until lit, and lit ones are outlined in their colour.

**4.33.0l** (local)
- **Gaming → ButtonBox: every widget on a black background** (dark mode), each with a faint grey outline so they
  stay apart; the dark blue tiles are gone.

**4.33.0k** (local)
- **Gaming → ButtonBox: as many screen pages as you like on each push button.** Pressed again, a button goes to its
  next page (it stays on the last); pressed twice quickly, back to its first. Click a push button on the face for its
  pages: click one to change it, drag one by its grip to move it, the bin to remove it; the pencil edits the page and
  **+** adds one. The panel's title is the page's own name (or Page 1, Page 1.2…), and so is the line under the button
  on the face (with which of how many). Next page / Previous page go through every button's pages in turn.

**4.33.0j** (local)
- **Gaming → ButtonBox: Star Citizen colours follow the readings everywhere.** Fuel and quantum fuel turn yellow
  under 30% and red under 15% (bars, chips and single readings); the Pilot dashboard's oxygen, food and water bars
  turn yellow under 25% and red under 10% like the On foot rings; the On foot rings' numbers take the warning colour
  too; body temperature, heart rate, outside temperature and pressure have a yellow step before red.

**4.33.0i** (local)
- **Gaming → ButtonBox: a Star Citizen On foot dashboard** (2 × 2) for when you're out of the ship: rings for health,
  oxygen, food and water, then body temperature, heart rate, the temperature outside and whether the air is
  breathable, then gravity, pressure, radiation and what you're doing (on foot, EVA, seated, or drugged); where you
  are at the top right. New single readings: Food, Water, Body temperature, Air, Radiation.

**4.33.0h** (local)
- **Gaming → ButtonBox: Star Citizen widgets.** The screen's widgets read Star Citizen's own telemetry (the game's
  local service that RSI's tools use; turn on **Game Telemetry** in the game's Options → Comms, FOIP, VR & Head
  Tracking). Six whole-screen dashboards (2 × 2): **Flight** (compass, speed, altitude and climb, fuel, boost, mode,
  gear, coupled, G), **Shields & hull** (the shields round the ship, hit / missile / proximity warnings,
  countermeasures), **Systems** (what's powered, the ten warning lights, doors, lights, fuel), **Quantum** (state,
  destination, spool, calibration, distance, ETA), **Combat** (weapons ready, preset, gimbals, shields, hull) and
  **Pilot** (health, oxygen, food, water, location, CrimeStat, aUEC, the tracked contract); and 23 single readings
  (1 × 1: speed, altitude, landing gear, master mode, shields, hull, warnings, ship power, quantum and more). The
  passphrase is read from the game's files, or pasted in ButtonBox connections. Read only: nothing is sent to the game.

**4.33.0g** (local)
- **Gaming → ButtonBox: firmware from the app.** ButtonBox connections (the gear) shows the box's and the knob's
  firmware with two buttons each: **Download** (the latest from GitHub, or the copy that came with the app when GitHub
  can't be reached) and **From a file**. The app flashes it over USB itself (no esptool), checking it's the right
  device's and that it was written right; the knob on WiFi is sent it over the network.
- **Names for the switches and knobs, and a Bindings widget.** Each switch and knob has a Name in the profile
  (Throttle, Landing gear), shown under it on the face; the new **Bindings** widget (2 × 2) shows them all where they
  sit on the box. A page's **Show Name** off leaves out its name and line at the top, so the widgets get the whole
  screen. (Core 0.76: `SerialLink.SetDtr` / `SetRts`.)

**4.33.0f** (local)
- **Gaming → ButtonBox: the round knob's screen can be dimmed, brightened and turned off.** The ButtonBox choices in
  the binding window add Knob screen brighter / dimmer / off and on, and the System profile's Tools page has them on
  knob 2 by default (where knob 2 had nothing), with a Knob brightness widget beside the screen's. Off turns the
  knob's backlight fully off and puts its panel to sleep. Needs knob firmware 1.7 (bundled).

**4.33.0e** (local)
- **Gaming → ButtonBox: All2Joy**, right of Select App (click twice to confirm): every switch and knob of the profile
  becomes a button of the box's joystick, in the face's order (1–40), in place of what it did. The Page buttons stay
  the screen's pages. A new profile starts this way too (before, the Page buttons took 1–4 and the rest 5–44).

**4.33.0d** (local)
- **Shortcuts on the Status overlay are now picked one by one.** Every shortcut box has a checkbox to the right of its
  × (a bell above the column, in Settings → Shortcuts and the small shortcut windows): ticked, that shortcut's press
  shows on the overlay. All are unticked at first, so nothing a module binds shows until you tick it. The volume and
  media keys, and what modules show themselves (a volume's level, Noise on / off), show as before. (Core 0.75:
  `Hotkey.Notify`.)

**4.33.0c** (local)
- **Gaming → ButtonBox: each screen page keeps its own widgets in the tab.** Clicking a page's push button on the face
  now shows that page to edit, and adding a widget no longer jumps back to page 1 with no box connected. The push
  buttons are called Page 1–4.

**4.33.0b** (local)
- **Gaming → ButtonBox: the System profile's first page is Tools** (Button 1; the pages of inputs move to Buttons
  2–4): widgets, and the inputs do what's set there. By default knob 1 turns the screen's brightness (5 % a click) and
  its press turns the screen off / on. The System profile is always last, in the list and on the knob.
- **The box's buttons, switches and knobs link straight to other modules' shortcuts** (a SimEffects volume, say): in a
  shortcut window, press it on the box (**ButtonBox only** ignores everything else). It works without a joystick
  button or key in between, and the box's tab shows what each input is linked to.
- **The box's screen shows each page's name at the top left, and what's being pressed at the top right**: the new
  **Description** in the binding window, or a linked shortcut's name.

**4.33.0a** (local)
- **Gaming → ButtonBox: the screen is a status screen of widgets** (no touch buttons). Each of a profile's 4 pages is
  a grid (1–4 × 1–4) of widgets, each filling the cells it covers. **Hardware:** CPU, GPU, RAM, VRAM, CPU cores,
  Disk, Network, Temps, each a big figure and the last minute's graph moving smoothly. **SimEffects:** Dashboard
  (the whole screen: shift lights, gear, speed, revs, pedals, lap, place, laps), Relative (the cars around you on
  track, iRacing), Position, Inputs, G-force, Tyres, Laps, Fuel, Power. The face in the tab shows the page live; click
  a cell to add a widget, a widget to size, move or remove it.
- Hardware → Performance's figures and SimEffects' telemetry are shared with other modules (nothing is measured or
  read twice; SimEffects reads the game for the box only while a page of its widgets is showing). The box (firmware
  2.6) is sent only what changed, and the next frame only once it has drawn the last.

**4.32.0n** (local)
- **Gaming → ButtonBox shows what's used on the box live:** a switch's hole shows ▲ or ▼ while it's held, a knob has a
  pointer that turns with it (a click at a time) and fills while pressed, and the binding being used is lit: bold blue
  under its control, and its row in the list on the right.

**4.33.0**
- **Tools → Downloader** (new): paste a YouTube address (a video, a playlist or a channel) and save it as files, in the
  best quality or up to a size you pick, as whatever codec is best or an MP4 that plays everywhere, or **Audio only**
  (as it is, M4A, MP3 or WAV). **Versions** lists every version YouTube has of a video, to take exactly that one. A
  playlist's videos are listed to tick, download two at a time with their progress, and go in a folder of its name
  (numbered if you like); what's already there is skipped. Private videos with YouTube's sign-in from Firefox or a
  cookies file. yt-dlp and what it needs are downloaded when it's first used.
- Also in this release, from the local builds since 4.31.1 (4.31.1a–d and 4.32.0a–m, below): **Music → Tracker**,
  **Audio → Noise**, the Status Overlay's styles and texts, and **Gaming → ButtonBox**'s touchscreen and knob.

**4.32.0m** (local)
- **Gaming → ButtonBox:** the System profile's inputs do nothing (they were all joystick buttons; its file is cleared
  once). **Invert Knob** (which way the round knob goes through its pages) moved to the gear's window.

**4.32.0l** (local)
- **Gaming → ButtonBox: which way the switches and knobs read is the box's alone.** Its firmware 2.5 swaps every
  switch and knob as wired (they all read backwards); one still wrong is fixed on the System profile's switches' or
  knobs' page (move it, press knob 8), kept in the box. The Invert boxes are gone (the app doesn't send its own any
  more).
- **Off** (top left) lets go of the box and the knob: both USB ports are free; On finds them again.

**4.32.0k** (local)
- **Gaming → ButtonBox: every touchscreen page has its name across the top** ("Page 2" when it has none).
- **The System profile has 3 pages** (Buttons 1–3): all inputs, the switches, the knobs. On the switches' or knobs'
  page, move a switch or turn a knob, then press knob 8: that one is inverted in the box itself (as Invert), so it reads
  right in games, here and without the app; inverted ones are marked INV.

**4.32.0j** (local)
- **Gaming → ButtonBox: no tabs on the touchscreen.** Each profile has 4 pages of buttons, one for each push button
  under the screen: Button 2 shows page 2 (outside the System profile they do nothing else). A page's optional name
  shows across its top over a line (none: the buttons use the whole screen), and on the strip along the bottom, where
  the page showing is marked. On the box's face, a push button has **Page name:** and **Edit this page**; Button2Key's
  window's ButtonBox has **Next page** / **Previous page** too.
- **The System profile** (always there, first; can't be renamed or deleted): nothing is set in it, every input is its
  own joystick button (1–44), and the touchscreen shows every button, switch and knob, lit while it's used.
- **Export…** / **Import…** under the profiles: every profile and the box's settings in one .zip, for another PC (a
  profile of the same name replaced; that PC's ports kept).

**4.32.0i** (local)
- **Music → Tracker: sheet music.** A ♪ button by each instrument (all but Drums) writes out what it plays: its notes
  found by Spotify's Basic Pitch (a small model that comes with the module, ~5–10 s a song on one core at low
  priority, kept with the song) on the song's beats (tempo, 3 or 4 beats a bar, where bar 1 starts), spelled in the
  song's key, as sheet music on the tab: clef, key, time, beams, ties, rests, triplets; piano and Other on two staves.
- **Written for** Concert, Alto sax (E♭), Tenor sax (B♭), Soprano sax (B♭) or Baritone sax (E♭), and Practice's Key
  moves it too. **Key**, **Time** (4/4, 3/4, 2/4), **Beat** (half or twice as fast), bar 1 a beat earlier or later and
  **Notes** (eighths, swing eighths, sixteenths, triplets) when what's found isn't right; **One note at a time** (on for
  Sax, Vocals and Bass).
- **Bars:** click one (it plays from there) or drag across several, then **Try again** reads them another way each
  click (more notes, fewer notes, held notes, as first heard), **Loop them**, or **Save…** them (or the whole part) as
  MusicXML for MuseScore and the like. The bar playing is lit, with a line where the song is, and the page follows it.

**4.32.0h** (local)
- **Gaming → ButtonBox, tidied:** the card is **ButtonBox** with On, ↻ and a gear: the box's and the knob's ports
  moved to a small **ButtonBox connections** window. **Box** and **Knob** show **Connected: COM3 (2.4)** or
  **Disconnected**. Gone: Switch to a game's profile (it stays on; its setting moves elsewhere), All joystick buttons,
  A page on the knob (every profile is), Pick an icon (click the knob page). **Select App**, **Label:**.
- **Invert** for switches and now knobs too (box firmware 2.4 swaps a knob's Left and Right).
- **ButtonBox actions:** Button2Key's window's last choice is **ButtonBox**: Select profile, or **Screen brighter**,
  **Screen dimmer**, **Screen off / on** for the box's touchscreen (firmware 2.4; dimming once the screen's backlight
  pin is on GPIO 44).

**4.32.0g** (local)
- **Gaming → ButtonBox: the touchscreen kept in step.** The box's USB port dropped what came while it drew a page, and
  everything after was lost: nothing changed on it, pressed buttons didn't light. Pictures now go 2048 bytes at a time,
  each after the box's "more" (box firmware 2.3), and the app pings the box every 5 s.
- **Without the app** (nothing heard for 12 s), the box shows its own test screen: the last input, pressed or let go,
  what's held, a count, and "Waiting for Daisy's App" small at the bottom; the knob shows an analog clock (the app
  sends it the time; knob firmware 1.6) and ignores turns and presses until the app is back.
- **Switches fitted upside down:** click a switch on the box's face, **Fitted upside down (swap Up and Down)**. The box
  swaps them itself (it keeps the setting), so games, the app and its screens all see them the right way.

**4.32.0f** (local)
- **Music → Tracker: a Sax lane.** The model has no sax, so a sax was in **Other** (with strings, synths, pads) and
  partly in **Guitar**. Now the lead line is followed through the song (Other's strongest steady pitch: one note at a time,
  as a sax plays) and its harmonics are lifted out of both into **Sax**, at the top of
  the mixer: mute it to play the part yourself, solo it to learn it. What's left stays in Other and Guitar, and all
  of them still add up to the song. About 5 s a minute of song, on one core, after the split; songs split before are
  done when they're opened (**Finding the sax**). Where something else leads (a trumpet, a synth solo), that's in Sax
  too. Splits (on the CPU too) and this run at below-normal priority, so the PC stays usable.

**4.32.0e** (local)
- **Gaming → ButtonBox: the knob on USB.** The knob's line has a way to connect: **USB: Automatic** (the default:
  every Espressif port in USB-Serial/JTAG mode is asked), a COM port, or **Network (WiFi)** with its address and
  **Search** as before. Knob firmware 1.5 (with the module) takes the same lines over its cable; a picture's bytes go
  1024 at a time, each after the knob's "more" (its USB port dropped what came faster: the picture broke).
- **The 4 push buttons on the touchscreen:** a strip along the bottom of every page (STATUS too) with their names,
  each lit red while it's held. Click a button on the box's face for its **Name on the touchscreen** (empty: "Button 1").
  STATUS no longer has its own row of buttons.
- **As it's typed:** names (a page's, a touchscreen button's, a push button's) reach the box and the knob a moment
  after the last key, not when the field is left.
- The box's firmware 2.1 (the ButtonBox repo): a touched button stays lit while it's held; the 3.5" panel's colours
  (red and blue were swapped).

**4.32.0d** (local)
- **Gaming → ButtonBox: the touchscreen.** Each profile has pages of buttons on the box's 3.5" touchscreen (one to
  start with): click the screen on the box's face, pick a page (it shows on the box too), its **Name**, **Columns** and
  **Rows**, **Add a page** / **Remove this page**; click a button for its **Name**, **Icon…** and what it does when
  **Touched** (Button2Key's actions). After them, **STATUS**: the profile in use and every button, switch and knob, lit
  while it's used. Tabs along the top change page. Drawn in the round knob's look and sent to the box as pictures; the
  box lights what's pressed itself.
- **Connecting:** the box's port (**Automatic**, or a COM port) beside ⟳, and why it isn't connected; the knob's
  **Search** finds it on this PC's networks (its name, then every address on port 8271); **Turn the knob the other
  way** (on by default: it browsed backwards). Changes reach the box and the knob as they're made.
- The knob's firmware 1.3 (which way it turns), with the module: **Update the knob to 1.3**. The box's firmware 2.0
  (the ButtonBox repo): a USB joystick of 128 buttons, the knobs' turns, the touchscreen's pages.

**4.32.0c** (local)
- **Music → Tracker** plays the song as it is: every instrument buzzed (each sound-card buffer was mixed over 3/4 of
  the last one's). Splits from 4.32.0a are fine and play as they are.

**4.32.0b** (local)
- **Audio → Noise** (new sub-tab): the game's sound taken out of your mic, so Discord hears you (and anyone in the
  room) but not the game's dialogue from the speakers. What the PC plays is the reference: WebRTC's echo canceller
  (AEC3, as in Chrome and Discord) on the CPU, about 0.3–1% of one core on the 14900K, no graphics card. **Microphone**,
  **Take out** (where the game plays: a playback device's loopback, or a recording device such as a Voicemeeter Out B
  bus), **Send to** (where the cleaned mic goes: a Voicemeeter virtual input routed only to a B bus, or a virtual
  cable; Discord listens on its other end), noise suppression (off to very high), auto level, level ±12 dB. **Live**:
  the mic's, the game's and the cleaned levels, how much it's taking out while the game plays, its CPU time;
  **Bypass** to compare, **Listen** on the app's output. Nothing on the system changes (no default device, no
  Voicemeeter setting). Remembered on or off and started with the app, tried again every 5 s while a device is missing;
  a **Noise** bubble in the title bar; shortcuts **Noise on / off** and **Noise bypass on / off** (on the Status Overlay).

**4.32.0a** (local)
- **Music** (new module), its first tool **Tracker**: open or drop a song and it's split into **vocals, guitar,
  piano, bass, drums** and **other** (horns and sax, strings, synths…). Each has a mute, a solo, a volume and a lane
  showing how loud it is along the song; click a lane to play from there, drag across them to loop a part. **Practice**:
  speed 50–150% in the same key, key ±12 semitones, tune ±50 cents, the output. Space plays and pauses; shortcuts for
  play / pause, back and forward 5 s, loop and vocals. Each song keeps its mix; the songs split before are listed.
- Songs are split by HT-Demucs (6 instruments) in ONNX Runtime: on the CPU (a 2:43 song in about 2 minutes on an
  i7-8600K), or on an NVIDIA graphics card, GeForce 10 or newer, with the **NVIDIA GPU pack** (Settings → Music →
  Tracker → Download, 1.7 GB: about 8× faster). The model (136 MB) downloads the first time.
- With 4.31.1d (below).

**4.31.1d** (local)
- **Status Overlay: styles.** Its card (Settings → General) has six, each shown as it looks: **Standard** (as it was),
  **Glass** (a sheet of glass, the icon on a coloured disc, a thick bar with a knob), **Pill** (a capsule that fills up
  behind the text), **Ring** (a round gauge, the value large beside it), **Neon** (cut corners, narrow capitals, a bar
  of glowing segments) and **Minimal** (no box, a large thin value over a hairline). Each has its own font, icons and
  bar. Background, opacity, text and bar colours are still yours to change, and each style keeps its own. In the new
  ones the bar glides to its new level and goes grey when muted.

**4.31.1c** (local)
- **Status Overlay: your own texts.** Its card (Settings → General) has two columns: its settings at the left, and at
  the right, in a list that scrolls, every text the overlay has shown since this version (*Volume*, a shortcut's key
  and what it did, a device and its buttons and axes), newest first. Click one to edit it in place: Enter keeps it, Esc
  doesn't; the red button, or nothing typed, puts the app's own back. Numbers (42%, dB) stay. Buttons held together on a
  device show each one's text (*Button 1 · Button 3*).

**4.31.1b** (local)
- **Status Overlay with Voicemeeter:** when Voicemeeter has the keyboard's volume keys (its gain and mute, Windows'
  volume left at 100%), the overlay shows the strip or bus that moved (its label, else *Voicemeeter A1*, *In 1*,
  *VAIO*…), its gain in dB with a bar (−60 to +12 dB) or *Muted*. It showed *Volume 100%* every time. At the end of its
  range (nothing moves) the last one shown shows again.

**4.31.1a** (local)
- **Status Overlay: shortcuts.** Any shortcut pressed (every module's, from Settings → Shortcuts; a controller button
  too) shows its key and what it did. **Shortcuts** in the overlay's card switches it off.
- **Gaming → Devices → Inputs on Status Overlay** (new): a button left of Refresh, green while on, shows every
  device's input on the Status Overlay: its name, the axis or button (*Button 5*, *X Axis 42%*, *Hat ↗*) and the
  Device Widget's drawing (its main control, the axes, buttons and hat as they're used). The Device Widgets are gone:
  this is where they went (one left open turns it on). The overlay's box is now only as big as what it shows, scaled
  into the widget.
- **Gaming → Devices: rename with a right-click** on a device's name; while renaming, a red button puts Windows' name
  back. A renamed device shows Windows' name after its own, in brackets, at the top of the right side.

**4.31.1**
- **Status Overlay** is made as any widget is: **Make Widget** in its card (Settings → General) makes it and opens it
  to be placed; its trash can (on the widget while it's edited, or in the card) deletes it, and Make Widget makes it
  again. In 4.31.0 it was on without ever having been placed, so it couldn't be seen until something showed in it.

**4.31.0**
- **Status Overlay** (new, Settings → General, under Audio): a small rounded box on screen that shows what just changed,
  fading in, staying 3 seconds (1–15, in its settings) and fading out. To begin with: the keyboard's **volume** keys (a
  bar and the level, or *Muted*), **mute**, **play / pause**, **next**, **previous** and **stop** (a volume knob's too).
  It's a widget like the others: **Edit** (or a right-click while it shows) moves and stretches it, its background,
  text and bar colours and its background's opacity are in the card, and **Test** shows the volume. Clicks go through it.
  Every module can show its own status in it (Core's `StatusOverlay`), so more will use it as they're worked on.
- Also in this release, from 4.30.0a's local builds:
- **Hardware → Performance → Temps' history: thermal throttling.** Each time the CPU or GPU was throttled for heat is
  marked on its graph's timeline (a strip along the top in the CPU's or GPU's colour, shaded below; pointing at it says
  why), and a box in the graph's header between its title and legend says, for each, how often, how long, when last and
  why, with the peak temperature: the CPU's core at TjMax (Intel, from LibreHardwareMonitor), its 95 °C limit (AMD) or
  Windows' thermal zone; the GPU's hardware or driver thermal slowdown (NVIDIA). Logged with the rest, so it's there for
  past days too (from now on). The graph is **CPU & GPU Temps**, its lines **CPU** and **GPU**.
- **AI → Conversation Mode:** the line under the conversation that says what it's doing now has a clock at its right:
  the time since your request was sent, until it's answered (as *Responded in* counts).

**4.30.0**
- **Shortcuts on a controller stay with it** when Windows numbers the controllers differently. They were meant to since
  3.37.15, but asking Windows which controller has which number failed on every real one, so they were kept by number
  ("Controller 5 Button 21"). They're kept by the device's ID now, and old ones move onto the controller that has their
  number at the app's first start, also those that are only on at times (the Shaker's Level Wizard's).
- **Settings → Shortcuts → Controllers** (new): the controllers your shortcuts are on, how many each has and whether
  it's plugged in. **Move…** gives them all to the same buttons on another controller: for an old number no controller
  has any more, or a replaced device.
- **Gaming → Devices:** **Apply Order**'s first step (asking DirectInput, no administrator rights) had the same fault
  and never ran; now it does.

**4.29.2**
- **Gaming → ButtonBox** (new, between Button2Key and ForzaWheel): the button box and its round knob, set up as a
  Stream Deck is. Until now only in local builds; what it does is in 4.29.1a–c below.

**4.29.1c** (local)
- **Gaming → ButtonBox:** the round knob's **functions**: click the knob on the box's face to give the profile its own
  pages on the knob (a name, subtext and icon each), a **Press** (pressing the knob does its action) or a **Dial**
  (pressing starts adjusting; each click of a turn does Turn left or Turn right). Pick a profile on the knob and its
  functions show; **HOME**, a touch button at the bottom of the knob's screen, goes back to the profiles. The knob and
  the tab stay on the same profile both ways. **Update the knob** sends it the firmware that comes with the app, over
  WiFi. One name per profile: **Profile** is its name here and on the knob (type to rename it); the line under it is
  **Subtext**. The profile list looks like Button2Key's, and sits above the profile.

**4.29.1b** (local)
- **Gaming → ButtonBox: the round knob picks the profile.** Each profile with **A page on the knob** is a page on the
  box's round knob, in the profiles' order (**Up** / **Down**), drawn in the knob's own look (the ring, the red marker
  where it is among the pages, an icon, its name, a line under it). Turn the knob to browse, press to load: that
  profile is the one in use, and the buttons change with it; a game starting shows its page. The profile card sets the
  page's name, line and icon (Button2Key Remote's icon library, now shared) and shows it; the knob's address is under
  the on / off switch. The knob's firmware for it is in the ButtonBox project.

**4.29.1a** (local)
- **Gaming → ButtonBox** (new, between Button2Key and ForzaWheel): the button box (an ESP32-S3 on one USB-C cable) set
  up as a Stream Deck is, on a picture of the box: the touchscreen, a row of 4 buttons, 2 rows of 4 switches (up,
  down), 2 rows of 4 knobs (turn left, turn right, press) and the round knob. Click a control (or press it on the box)
  and **Change…** what each input does: **Press a joystick button** (joystick and button; the box presses it itself,
  so games see a joystick) or anything Button2Key does (keys held, tapped, repeated or toggled, a long press, macros,
  the mouse, a program, a profile), with Button2Key's own window. A profile per game, switched when its game starts;
  **Default** makes every input a joystick button (1–44). The box's firmware for it comes next.

**4.29.1**
- **Gaming → Devices:** a profile can be renamed (the pencil beside its trash can, or a double-click on its name;
  Enter keeps it, Esc doesn't), so Normal can become Racing, Flight or FPS. A name another profile has isn't taken.

**4.29.0**
- **Gaming → Devices: profiles** in place of Set as Normal. A profile is a set of game controllers with their numbers
  and DirectInput order. When what's plugged in matches one, that profile is in use and nothing alerts, whichever was in
  use before. When it matches none, the alert shows a name and **Save as Profile**, so that state matches from then on
  (a name that's taken replaces that profile). The profiles are listed above the devices: the one in use is ticked, its
  devices are in its tooltip, and the trash can deletes it. The old normal order becomes the profile **Normal**.

**4.28.4**
- **SimEffects → Analysis** (Forza Horizon): Time Attack laps are recorded. The game sends no lap number, lap time or
  place there (its race clock just runs), so a lap ends where the car crosses the line it started from again, a whole
  lap on, timed by the race clock between the crossings; on the track whose road it drove (Yukimi Circuit). A restart
  breaks the lap being driven, and the next starts at the line. Before, a run was taken for one sprint with a wrong time,
  or dropped.

**4.28.3**
- **SimEffects → Analysis** (Forza Horizon 6): the event at Edamame Circuit's grid by the stadium is Yukimi Circuit
  now (a 1.6 km lap, its road from the rig's race on 2026-12-06); the races kept there are Yukimi Circuit's.

**4.28.2**
- **Hardware → GPU Assign**: a program kept on a GPU takes its helpers along (the other programs in its numbered
  folder): Discord's stream is encoded by `gpu_encoder_helper.exe` (in `app-1.0.…\modules\discord_voice-1\`), which
  started with each stream on Windows' default GPU while Discord stayed on the one picked. Its value is written with
  Discord's (and an update's as it lands); a helper on another card shows the program as **On GPU *n*: restart it**
  (the tooltip names the helper), and **Restart** ends the helpers too.

**4.28.1**
- **Hardware → GPU Assign**: **Add…** also lists every other running program (**Other running programs**: helpers
  without a window, such as Discord's `discord_clips.exe`, which starts with a stream) and takes a typed name (**Type
  a name…**), found in the folders of the programs already kept when it isn't running. A program's copies are found
  anywhere below its numbered folder (Discord's helpers are in `app-1.0.…\modules\…`), and an update moved into
  place as a whole folder is caught too.

**4.28.0**
- **Hardware → GPU Assign** (new): programs kept on the graphics card you pick, on a PC with more than one, even a
  program that updates into a new folder each time, as Discord does (which then starts on Windows' default card again
  after each update, whatever Windows' Graphics settings say). The choice is kept by the program's name and Windows'
  own setting is written for each new copy as soon as an update puts it there, before it starts; any card can be
  picked (Windows' Specific GPU), not only "power saving" or "high performance". While one runs on another card than
  its own, an amber **GPU: Discord** bubble shows in the title bar; a click opens the tab, where **Restart** starts it
  again on its own card. Performance's **Restart on GPU** (its process list's right-click menu) offers every card and
  shares the same list.

**4.27.3**
- **SimEffects → Shaker**: a device whose playback device Windows gave a new id (after a restart, a USB port, a
  driver), which then said *Not connected* and had to be removed and added again, losing its levels in the effects,
  is found again by the device's name (Windows' "2-" in front of it, or the driver's name after it, aside) and keeps
  its levels, volume shortcuts and settings. Opened, a device has a **Name** of its own (its device's name until it's
  renamed) and **Hardware**, the playback device it plays on, to pick another by hand.

**4.27.2**
- **Video → Recording**: with **Record overlays** off, the app's overlays (widgets such as SimEffects' overlays, the
  FPS overlay, Mini Mirror's mirrors) are left out of the recorded file only: Discord's stream, screenshots and the
  virtual webcam show them again. The recorder records the window under them on its own (the program being recorded,
  or the game filling the screen or area; Windows 11); with no such window it records the screen as it is, overlays
  in it.

**4.27.1**
- **SimEffects → Wheel** (Moza): connecting to a Moza base no longer stops its force feedback (from ForzaWheel or a
  game) until the game and the app are restarted. The base answers every message, and only a little of that was read,
  once a second, while the LEDs were sent every frame: now everything it says is read before each update, and the
  LEDs are sent at most 20 times a second. The Wheel's **Refresh** only looks for the wheel again, rather than listing
  every game controller again for every module.

**4.27.0**
- **Game controllers are read once** for the whole app: each controller is opened once and read on one thread, and
  ForzaWheel's emulator, Button2Key, SimEffects' Overlays, Gaming → Devices (its pictures and Device Widgets) and every
  Set button read from that. Before, each of them opened the controller itself and read it on a thread of its own,
  all waiting their turn for DirectInput beside the game's force feedback, so with a game running for hours the
  Devices tab's wheel turned in jumps. A controller is read as often as the quickest of them needs (ForzaWheel's
  emulator: every millisecond) and not at all once none is looking. Devices' Calibration no longer holds up the window
  while the game's force feedback has DirectInput.
- **SimEffects → Analysis** (FH5; in the 4.26.9a LAN build): the roads of 30 tracks a driver confirmed in the Track
  Manager, and the starts and laps of 16 of them, so a finished race is put on the track whose road it drove even when the track it was taken for
  at its start has no road yet: Copper Canyon Cross Country (taken for Lookout Circuit), Las Granjas Cross Country
  (for Cordillera Trail) and Panoramica Sprint (for Urban Cross Country Circuit).

**4.26.9**
- **SimEffects → Analysis**: Forza Horizon 5's Lab event **Festival High Speed Circuit** (2 laps of 5963 m) is one
  of the app's tracks. It starts on Reservorio Sprint's grid and drives its road, so its races were kept as
  Reservorio Sprint. Now a race taken for a sprint that starts a second lap moves to the circuit on the same grid, or
  to a new track to name in the Track Manager. Checked by replaying GAMER11's 2026-11-30 race: kept as Festival High
  Speed Circuit, 2 laps, 4:25.262, 1st of 11.
- A race on none of the app's tracks (FH4, FH5) is never dropped: finished, it's kept on a new track with no name;
  left before its finish, **Delete Incomplete Sessions** no longer deletes it. Its session and video are kept and
  uploaded, and the Track Manager names it and sets its type.

**4.26.8**
- **SimEffects → Analysis**: Forza Horizon 5's **Estadio Cross Country** has its own grid (3 laps of 5954 m, entered
  at the same marker as Estadio Circuit, whose grid is 82 m on): its races were taken for Estadio Circuit, or for no
  track when the event wasn't entered at its marker. Checked by replaying GAMER11's 2026-11-30 race through the
  tracker: kept as Estadio Cross Country, 3 laps, 3:59.594, 4th of 12.

**4.26.7**
- **SimEffects → Analysis**: a race is kept when the game's data stops for a few seconds mid-race and comes back with
  the car up to 400 m back along the route (was 100 m): Forza Horizon 5's Estadio Cross Country (3.6 s, 235 m back,
  33 s in, the race driven straight through) was taken as ended there, so neither the race nor its video was kept.

**4.26.6**
- **SimEffects → Analysis → Share Manager → Account**: signed in, it shows who as and **Sign Out** only (no Server,
  User or Password boxes). In SimEffects Analysis, the account's card is titled "Forza Leader Boards".

**4.26.5**
- For SimEffects Analysis 0.6.2 (nothing changes in Daisy's App): Recording's settings card can take Record's options
  and Analysis' race video options ("Video Recording"), and Analysis' tab there is only Uploads.

**4.26.4**
- **Video → Recording**: Record's third choice reads **App** (was "A game or program").
- **SimEffects → Analysis** (Settings): **Delete Incomplete Sessions** (was "Delete Incomplete Race").
- For SimEffects Analysis 0.6.1: a product's tab can have its own title, Recording's Record options can go on its
  Analysis tab (Video Recording, with YouTube's Sign In beside Upload until signed in, and **Delete after upload** in
  place of "Keep the video file"), and a sub-tab made but not shown keeps its card in the product's Settings.

**4.26.3**
- **SimEffects → Analysis**: a race is kept through Forza's car reset (a few seconds away, the race clock run on, the
  car put back near where it was): Forza Horizon 5's The Gauntlet was dropped at its first reset. FH5's The Gauntlet
  and Horizon Baja Scramble have their starts (from the developer's rig).
- **Track Manager**: a race renamed off a track takes back the start, length and laps it had taught that track, so
  the next race there isn't found on it (renames made before, at the next start).

**4.26.2**
- **SimEffects → Analysis**: Forza Horizon 5's Estadio Circuit has its own start (its races were taken for Estadio
  Cross Country, entered at the same marker); where two events are entered at one marker, the race is on the one
  starting nearest it. From the Track Manager export of the developer's rig (its other 23 changes confirm tracks
  4.26.1 already has).

**4.26.1**
- **SimEffects → Analysis → Track Manager**: the last race's track is picked out in whichever side it's in (a track
  already confirmed stays in Done, so a second drive of it was easy to miss); Last Race says when its track was
  done; Done shows how many times each track was raced.
- **SimEffects → Analysis**: every PC gets the starts, lengths, laps and racers the developer's rig learned for nine
  more Forza Horizon 5 tracks (El Bosque, El Pipila Scramble, Fuera Del Camino Trail, Llanuras Sprint, Senda de
  Montana, Tierra Prospera Circuit, Bajio and Barranca Trails, Sierra Verde Sprint).

**4.26.0**
- **SimEffects → Analysis → Output** (new, in the playback bar after Next lap): a race played back in Analysis is sent
  to every SimEffects tool as if you were driving it, so the Shaker, shift lights and overlays react to the race while
  you watch its video and data. It follows the playback's speed; paused or going back, the tools go quiet. The race's
  game's profile is used, and put back when Output goes off. While Output is on, playback carries on when you leave
  the tab, so you can tune the Shaker as it plays.
- **SimEffects → Analysis**: every frame of each race is now kept beside its log, so a race plays to the Shaker with
  everything (slip, kerbs, ABS…). Races from before this version play from their log (speed, pedals, engine, gears,
  g-forces and bumps).
- **SimEffects → Recordings** lists Analysis' races with the recordings (marked "Race"; "log only" for older ones).
  **Play in Analysis** (or a double-click) opens the race in Analysis and plays it with Output on.

**4.25.1**
- **SimEffects → Analysis → Track Manager**: two sides under Last Race. **To Drive**: Forza Horizon 4's and 5's tracks
  not confirmed yet (by game and map, the ones raced on at the top, how many times); pick one, drive it, then
  **Confirm**. **Done**: the tracks confirmed, renamed or added, and when; **Undo** puts one back. Replaces the Races
  and Tracks lists.

**4.25.0**
- **SimEffects → Analysis**: every PC's tracks are now the developer's rig's. Forza Horizon 6: all 83 tracks
  recognised by their road (the last six added: Legend Island, Cherry Field Trail, Hirosaki, Horizon Stadium, Sotoyama
  and Sunflower Scramble), races kept before checked again (a Horizon Stadium Scramble race kept as Cherry Field Trail
  moves back; Cherry Field Trail is a sprint). Forza Horizon 5: the starts and laps of 13 more tracks (Aerodromo,
  Descansar Dorado, Gran Pantano, Rocosa Pro, Sierra Verde and Valle Del Rio Sprints, Arch of Mulege, Cathedral and
  Playa Azul Circuits, Bajio, Barranca, Cascada and Desierto Trails, Teotihuacan Scramble), and the race counts.

**4.24.0**
- **SimEffects → Analysis → Track Manager** (new: the icon beside Share at the top right of the Session card; on
  SimEffects Analysis' Uploads card). It lists every track with its details (game, map, type, laps, racers, races,
  start, when found), the Forza Horizon 4 and 5 races kept from this version on, and the last race raced:
  - **Rename** the last race's track: to another of the game's tracks (the race goes on it), or to a new name (a track
    of the driver's at its start). Only the last race, until the next one is raced.
  - **Add**: a race on none of the app's tracks is now kept in FH4 and FH5 (it wasn't), and the app says so with a
    sound and a notification, the Track Manager opened behind the game, to name it.
  - **Correct**: any of those races marked right, any time.
  - **Export** saves the changes to a file to send to the developer; **Import** reads another driver's (their new
    tracks added). `tools/track_reports.py` puts them in the app's tracks. Forza Horizon 6's tracks can't be changed
    (they're being finished).
- **SimEffects → Analysis**, Forza Horizon 6's tracks (4.23.1b–4.23.1i, on the LAN): a race's track is decided at the
  finish by the road it drove (the roads of 77 tracks), races kept before checked again whenever the roads change; a
  lap race keeps its whole laps whatever their number (laps no longer tell tracks apart). Shimanoyama Sprint, City
  Docks Cross Country Circuit, Taiyaki Scramble, Nukabira Trail, Mt. Haruna and Norikura Skyline at their own grids
  (each was kept as a neighbour's), their races moved onto them; Edogawa Cross Country Circuit's grid set.
  Shirakawa Circuit at its own grid (the app had it on Oka Cross Country Circuit's, so its races weren't kept), and
  the roads of ten more: Shinjuku Gyoen Cross Country, Shimanoyama Charge (a Shinjuku Gyoen race kept as it moves
  back), Airfield Trail, Hokubu Trail and Circuit, Sunflower Charge, Daikoku Chase, Rainbow Bridge Descent, Narai-Juku
  Circuit and Shirakawa Circuit.

**4.23.1i** (local)
- **SimEffects → Analysis**: Norikura Skyline recognised in FH6 at its own grid in the north (a point-to-point race;
  since 4.23.1h it had no start, so its races weren't kept), its road added.

**4.23.1h** (local)
- **SimEffects → Analysis**: Mt. Haruna recognised in FH6 at its own grid (point to point, against one car; the app
  had it as Norikura Skyline's grid and road, so Mt. Haruna races were kept as Norikura Skyline). Those races go on Mt.
  Haruna; Norikura Skyline is off the list until it's driven.

**4.23.1g** (local)
- **SimEffects → Analysis**: Nukabira Trail recognised in FH6 at its own grid (point to point; the app had it as Mt.
  Haruna's grid and road, so Nukabira Trail races were kept as Mt. Haruna). Those races go on Nukabira Trail; Mt. Haruna
  is off the list until it's driven.

**4.23.1f** (local)
- **SimEffects → Analysis**: Taiyaki Scramble recognised in FH6 at its own grid (a lap race; the app had it as Nukabira
  Trail's grid and road, so Taiyaki Scramble races were kept as Nukabira Trail). Those races go on Taiyaki Scramble;
  Nukabira Trail is off the list until it's driven.

**4.23.1e** (local)
- **SimEffects → Analysis**: City Docks Cross Country Circuit recognised in FH6 at its own grid (a lap race; the app
  had its grid and road as Taiyaki Scramble's, so City Docks races were kept as Taiyaki Scramble, and Edogawa Cross
  Country Circuit's grid as City Docks'). The races kept as Taiyaki Scramble go on City Docks, the one kept as City
  Docks on Edogawa. Taiyaki Scramble is off the list until it's driven (its start isn't known).

**4.23.1d** (local)
- **SimEffects → Analysis**: Shimanoyama Sprint recognised in FH6 at its own grid in the south-west (a point-to-point
  race; since 4.21.15 the app had it on Shimanoyama Circuit's grid, so the Sprint wasn't kept and the Circuit was kept
  as the Sprint); its road added. Races kept are checked against the roads again whenever they change: the Circuit's
  races kept as the Sprint go back on the Circuit.

**4.23.1c** (local)
- **SimEffects → Analysis**: a lap race's number of laps isn't taken as fixed: an event's laps change with its kind
  (a seasonal event's) or the driver's choice. Tracks starting together are no longer told apart by their laps or race
  time (only by the road driven, then the nearest start); a lap race left after any number of whole laps keeps them
  (one that had driven the laps known before was dropped as a finish missed); the Lap box shows the lap without a
  total in Forza. A track's laps now only say lap race (2 or more) or sprint (1).

**4.23.1b** (local)
- **SimEffects → Analysis**: a Forza Horizon race's track is decided at the finish by the road it drove (the roads of
  67 of FH6's tracks, from the rig's races): a race taken for a track at its start whose road it hardly drove goes on
  the one whose road it did (The Goliath, kept as Legend Island Trail 61 m away); tracks on one road (Shimanoyama
  Circuit and Sprint) are still told apart by their laps. Once, races kept before are put right from their logs (the
  rig: The Goliath's, a Nukabira Trail and an Irokawa Circuit race). Edo Circuit 3 laps and Highway Circuit 2, as
  their events with others. A race left with no whole lap (a sprint not finished) can't be shared by hand either; a
  circuit left after a whole lap is, its whole laps in the leaderboards.

**4.23.1a** (local)
- **Local releases have a letter**: a build from the LAN is 4.23.1a, 4.23.1b, 4.23.1c… (the next letter picked by
  `build.ps1 -Lan`), shown in the title bar, Settings and the update banner, so a local release is told from a GitHub
  one (numbers only). 4.23.1 < 4.23.1a < 4.23.1b < 4.23.2.

**4.23.1**
- The first LAN build (from the share, not GitHub): the test of 4.23.0's updates from the LAN.

**4.23.0**
- **Updates from the LAN**: between releases, a build can go on the share (`\\PLEX\Array\Temp\build`, from
  `build.ps1 -Lan`) instead of GitHub. The update check reads it beside GitHub's latest release and offers whichever is
  newer with the same banner and Update button (*Version … is available on the LAN (2 files, 138 MB)*; What's new lists
  its commits). Installing one copies only the files that differ, and the Update task checks them against the build's
  signed list, swaps them in (putting the old ones back if one fails) and starts the app again, in seconds, with no
  installer. A PC that can't reach the share gets GitHub's releases as before.
- Builds are deterministic and the modules carry the minor version only (4.23.0 for every 4.23.x), so a module that
  hasn't changed is the same file from one build to the next.

**4.22.0**
- **SimEffects → Analysis**: Forza Horizon 6's tracks as driven on every one of them: The Colossus' and The Gauntlet's
  starts set to their grids, with their laps; Stadium Cross Country Circuit's laps (3) and racers; each race's time
  (two tracks on one grid told apart by it). The app's tracks now set every track's laps as well (a count learnt from
  a race kept on the wrong track is put back), so every copy has the same Forza Horizon 6 tracks.

**4.21.16**
- **SimEffects → Analysis**: The Goliath in Forza Horizon 6 is recognised (it was kept and shared as Legend Island
  Trail, whose grid is 61 m away on the same road, one lap each): two tracks on one grid with as many laps are told
  apart at the finish by how long their race takes (26 minutes against 2:18). The app's tracks: The Goliath's start
  set to its grid, its lap and where its event is entered; The Goliath's and Legend Island Trail's race times.

**4.21.15**
- **SimEffects → Analysis**: Forza Horizon 6 races that start on the same grid as another track's are told apart by
  their laps: Shimanoyama Sprint (2 laps) and Shimanoyama Circuit (3), Edogawa Cross Country Circuit (3) and City Docks
  Cross Country Circuit (1), Ine Scramble (3) and Ito Trail (1), Shirakawa Circuit (4) and Oka Cross Country Circuit
  (3). Until now such a race was kept as whichever was nearer; Shimanoyama Sprint's was kept as the Circuit.
- **SimEffects → Analysis**: the starts of 14 Forza Horizon 6 tracks are where their races start (they were guesses,
  up to 610 m off, so they could be taken for a nearby track on another PC): Bandai Asuma, Cedar Run, Edogawa Cross
  Country Circuit, Electric Town Circuit, Nangan, Norikura Descent, Ruriko-ji, Shikisai Sprint, Shinjuku Gyoen,
  Takashiro Cross Country, Soni Circuit, Takashiro Trail, The Titan and Yahikoyama. Four second copies of tracks are
  gone (Kinkaku-ji Trail and Oyashirazu Trail, their laps moved onto the track; a Takashiro Trail and a Sekibe Scramble
  that were no event's).

**4.21.14**
- **SimEffects → Analysis**: Naruto Cross Country Circuit is recognised in Forza Horizon 6. The app had its start in
  the wrong place, so its races were kept and shared as Airfield Trail, whose start is nearby. Sessions already shared
  keep their old name.

**4.21.13**
- **SimEffects → Analysis**: Stadium Cross Country Circuit is named right in Forza Horizon 6. Since 4.21.3 its races
  were kept and shared as Takashiro Cross Country. Laps and races already kept are now under Stadium Cross Country
  Circuit. Takashiro Cross Country is back at its own start. Sessions already shared keep their old name.

**4.21.12**
- **SimEffects → Analysis**: Soni Highlands Cross Country is named right in Forza Horizon 6. Its race was kept and
  shared as Stadium Cross Country Circuit (when the event was entered at its marker) or Snow Forest Cross Country
  Circuit (when it wasn't). The place wrongly named Soni Highlands is gone too. Laps and races already kept under those
  names are moved onto Soni Highlands. Sessions already shared keep their old name.

**4.21.11**
- **Video → Recording**: **Record overlays** (Settings → Video → Recording; on to start). Off, a recording is the
  screen alone: the app's widgets (SimEffects' overlays, Performance's graphs…), the FPS overlay and Mini Mirror's
  mirrors are left out while it records (SimEffects → Analysis' race videos too), and back in screenshots and screen
  shares when it ends. Windows leaves them out as it builds the picture, so it costs games and the recording nothing.

**4.21.10**
- **SimEffects → Analysis**: a Forza sprint's time matches the results screen again. When the game sent frames
  after the finish with the clock as it was, the app lost the finish's last frame and kept the time a frame short
  (Festival Sprint's 2:03.540 was kept as 2:03.529). A dropped frame no longer makes it a few milliseconds long.
  Sprints already kept are put right once, from their race logs. Sessions already shared keep their old time.

**4.21.9**
- **SimEffects → Analysis**: for now, a race the app doesn't keep (no track fits it, or it's left before a whole lap)
  keeps its race log and video in their folders instead of deleting them, so one recorded wrong can be put right
  without driving it again. Its video isn't uploaded.

**4.21.8**
- **SimEffects → Analysis**: a Forza Horizon race on a track whose lap length is known is no longer thrown away when
  its run is a little longer or shorter. Horizon's distance counts progress (about 5,950 m any whole lap or sprint, but
  5,400–6,100 m seen), so the length tells nothing apart; Festival Sprint's run of 5,734 m didn't fit the 5,399 m
  learnt and was dropped. In Horizon any whole run on the track starting there is its.

**4.21.7**
- **SimEffects → Analysis**: a Forza Horizon event picked from the map isn't taken for the one whose marker the car
  was at. The app matches the place the car last was in free roam with where each event is entered; Edo Circuit,
  picked at The Gauntlet's marker 12 km away, was kept as The Gauntlet's first race. Now only a track starting within
  2 km of the race's start is matched that way, and an entry learnt further from its track's start is ignored.
- **The app's Forza Horizon tracks**: Edo Circuit's lap added; The Gauntlet back to its own place (a start learnt
  where another track starts is learnt again); 5 entries learnt kilometres from their tracks' starts dropped.

**4.21.6**
- **SimEffects → Analysis**: a race left before its finish with a whole lap driven (two laps of three, then quit) is
  kept and shared, marked not finished, with only its whole laps' times: the server shows it on the driver's page and
  its laps in the leaderboards. Before, it was deleted (Delete Incomplete Race, on by default), or kept and never
  shared, and taken off the server if it had been. Delete Incomplete Race now deletes only a race left with no whole
  lap.

**4.21.5**
- **SimEffects → Analysis**: a Forza Horizon race that ends on a results screen is kept again. 4.21.3 stopped ending a
  race when its data came back after a gap with the race clock run on (the app had missed frames while busy), but the
  results screen does the same: the game sends frames not driving, then the clock comes back on, and the race (Bandai
  Asuma) was thrown away as unfinished. A gap the game filled with frames not driving, or one after a whole sprint, now
  ends the race again.

**4.21.4**
- **SimEffects → Analysis**: a Forza Horizon race on a track not raced yet is found again when the Start radius setting
  is small. The app's Horizon tracks are placed at the events' markers, and a race can start a few hundred metres
  away, so with the radius set to 50 m no track was found and the race, its log and its video were thrown away (six
  on the rig in one afternoon, Bandai Asuma among them). In Horizon a track's start is now looked for at least 500 m
  away, and a track not raced yet 750 m away.

**4.21.3**
- **SimEffects → Analysis**: a Forza Horizon run restarted or quit partway is no longer kept as a finished race. The
  game puts the car back at the start with the race clock as it was, which looked like a finish; the run (half a lap)
  was kept and shared, its track's lap set from it, and the whole run after it then fitted no track and was thrown
  away. Horizon's distance counts progress, about 5,950 m for any whole lap or sprint, so a run short of 5,000 m is no
  longer a finish, and a lap learnt shorter than that is learnt again. A race isn't ended when the app misses its
  data for a few seconds (busy) while the race clock runs on: a two-lap race was kept as 50 seconds of its first lap.
- **The app's Forza Horizon tracks**: Takashiro Cross Country and Stadium Cross Country Circuit had each other's
  start (Soni Highlands Cross Country moved to the one left); 24 lap lengths too short to be whole ones dropped, to be
  learnt again; 32 Horizon 6 lap lengths learnt on the rig added.

**4.21.2**
- **SimEffects → Analysis**: Forza Horizon's and Motorsport's race times are now the game's own, to the millisecond. A
  sprint's time, and a circuit's last lap, were up to 0.17 s short: Forza stops sending at the finish line, and the
  time was taken from the last of the 10 frames a second the lap tracker looked at (up to 0.1 s before the last one
  sent), and the frame that crosses the line is never sent at all. Now every frame is followed, and the time is the
  last one's plus a frame (Wind Farm Cross Country: 2:06.945 kept, the game's 2:07.056, now 2:07.056). Laps and races
  kept before are mended once from their race logs. The **lap box** (Compare's Session 1 and 2) showed some laps far
  longer than they were (2:37.000 for that race): the pause after the finish and the next race's loading counted as
  part of the lap; each lap now ends at its last row, and shows the time kept for it. A race's other laps read from a
  log (someone else's) are the game's too (a frame was missing). Times show to the nearest millisecond (2:07.056 read 2:07.055).

**4.21.1**
- **Tools → Keyboard** (new): any key made to send another. **Add…** opens a small window: press the key (nothing
  reaches Windows meanwhile), see what it sends, then keep it or pick what it sends instead: a key from the list or
  pressed, with Win, Ctrl, Alt or Shift held with it, or nothing. It goes by what the key sends, so the **Copilot key**
  (Win + Shift + F23) can be **Right Ctrl** and never open Copilot, and an F key that a keyboard's F Lock turns into a
  media key can be F2 (Rename) again. The tab lists the remaps, each with a box to switch it off, Edit and Delete, and
  On / Off for them all.

**4.21.0**
- **Plex → Streams** (new): why a stream stops to buffer. Each video stream's last 5 minutes: what Plex sent the
  player each second (red where it buffered, the file's bit rate dashed) and a ping to the player; each stall listed
  with what was sent before and during it, the pings, and its likely cause (the player's Wi-Fi, the player's app, not
  enough bandwidth, a transcode too slow, or the player itself), also in the log. **Watch in background** keeps it
  recording on other tabs.

**4.20.3**
- **SimEffects → Analysis, YouTube uploads:** when YouTube won't take more for now (the channel's own upload limit:
  an unverified channel gets only a few a day, until it's verified at youtube.com/verify; or the day's quota), the
  rest wait instead of each failing in turn: an amber **YT: limit** bubble and a notification say why, and they're
  tried again each hour. Before, it said signed in and nothing went.
- **Sessions shared:** one taken off the server isn't sent again every 10 minutes (its video link); it's forgotten.

**4.20.2**
- **SimEffects → Analysis, sessions shared (ForzaLeaderBoard):** only a whole race is shared. A race still being
  driven isn't, however long its log has been still (paused over a minute, or the game closed mid-race: it was shared
  then, part of it); a race left before its finish isn't, by itself or by hand (*Incomplete race*); one shared and
  then left is taken off the server. The first race on a track, quit, now counts as left (its own laps made it look
  as if it had driven all of the track's), and the app closing in a race ends it as the data stopping would. A share
  says whether its finish was seen (`finished`).

**4.20.1**
- **SimEffects → Overlays → Radar** (iRacing): the other cars move smoothly to the side. iRacing doesn't send where a
  car is across the track, only each car's steering and its spotter's *car left / right* once it overlaps yours: a
  car pulling out, or you moving over, is now followed from its steering and yours against what cars usually steer at
  that place, learned as they drive (from the second lap), and it drifts back in line over a few seconds once past. Before, it
  stayed in line, jumped a lane as the spotter called it, and was pushed a car's length off while in line.
- **Radar:** cars past the 64th are shown (iRacing now has 72).

**4.20.0**
- **SimEffects → Recordings** (new): record a session as you play and play it back as if the game were running, to
  tune the Shaker, lights and overlays while watching. **Record** (right of Play, with its own shortcut) records every
  frame of the game's telemetry and a video (Video → Recording, as it's set up); not while a race's video is being
  recorded, and a race with **Record each race** on ends it. The **Recordings** tab lists them with the video beside:
  play, pause, along it, loop, volume, sync, pop out (to watch on the Shaker's tab). While one plays every tool
  reads it, with its profile in use; nothing is logged or learned from it. Stopped, the profile is as it was.
- **Sub-tabs** (every module's) that don't fit go on to a second line; they were cut off.

**4.19.1**
- **SimEffects → Overlays → Radar** (iRacing): red zones ahead, behind, left and right of your car, stronger the
  closer the nearest car on that side, fading out as it moves away (**Zones**, on by default). They take the place of
  the red edge for a car alongside.
- **SimEffects → Overlays:** the boxes three across and three down.

**4.19.0**
- **Widgets and overlays** (every module's): one with **Click through** on (every new one) can be right-clicked
  to edit, move and stretch it or take Click through off; every other click still goes to what's under it. Before, a
  right-click went through too unless Ctrl+Shift was held. Over a game that hides the mouse pointer the right button
  stays the game's (Ctrl+Shift and a right-click still works there).

**4.18.14**
- **SimEffects → Overlays → Radar** (new, iRacing): the cars round yours from above, yours in the middle and ahead up.
  It fades in as a car comes within its range (20–60 m ahead and behind) and out once none is (or **Always show**). A
  car beside you is red and the disc's edge glows on that side, one close amber, the rest white. iRacing says where
  each car is on the lap and which side its spotter sees one on, not how far across: a car alongside goes in that
  lane and stays in it as it drops back or pulls ahead. Its own shortcut, Background and place, as the Dash's.

**4.18.13**
- **AI**: links in the conversation open with a click: web addresses written out (not only Markdown links), in
  `<…>` or backticks, inside bold or italic text; a link to a file or folder on this PC shows it in Explorer.
- **AI**: a queued message's **✕** puts it back in the box (its images and files too) to change or send again; Ctrl+Z
  takes it out.

**4.18.12**
- **Settings → Video → Recording**'s quality profiles: under the Profile line, the profile's settings are folded away
  in **Edit**, opened to change them. Changes wait for **Save** at the bottom (picking another profile drops them);
  **Reset** (High, Medium and Low as they came) is beside it.

**4.18.11**
- **Copy and Cut** (Tools → Notepad, every Copy in the app) no longer freeze the window for 10-20 s while Chrome Remote
  Desktop (or another program that reads each copy) is running: the text goes on the clipboard at once. When another
  program does hold the clipboard, the log names it.

**4.18.10**
- **Widgets** (every module's): a new widget starts with Click through on. Hardware → Performance's and Zabbix's
  new widgets started with it off.

**4.18.9**
- **SimEffects → Analysis**' Forza Horizon tracks are the app's own, the same on every PC: the 333 it comes with (FH4
  98, FH5 147, FH6 88, as they are on the developer's rig). Each start puts a renamed, moved or deleted one back and
  takes off any the list hasn't got (their laps keep their times, under "Unknown track"). Tracks can't be named,
  added or deleted any more: Current Location's name box only shows the track (Save and Add New went), Known Tracks is
  read-only (no renaming, map picking or Delete), and a Forza Horizon race on none of them isn't kept (no "Track n").

**4.18.8**
- **Widgets** (every module's): near the bottom of the screen, a widget being edited has its controls (Background, On
  top, Click through, Done, Delete) above it instead of below, so it can be put right at the bottom; they move back
  below as it's dragged up again.
- **Settings → General**'s Translation files is a folder icon; **Video → Recording**'s settings wrap when the window is
  narrow; **SimEffects → Analysis**' Left Foot Braking is on by default.

**4.18.7**
- **SimEffects → Shaker**'s meters (and their widget): while the Master is muted (by its button or shortcut) every
  device's column shows muted; each column's volume marker is on its right now, and a red marker left of the first
  device shows the Master's volume.

**4.18.6**
- **SimEffects → Analysis** comes with the developer's Forza Horizon tracks as they are now: 333 (Horizon 4's 98, 5's
  147, 6's 88), 10 new; 15 starts and event entrances corrected (Arzate Sprint, Canyon Trail, Cordillera Trail, Lago
  Azulado, Quarry Trail, Switchback Run, The Narrows, Villa de Pozas, Chiheisen Scramble and the Cross Country
  races among them) and La Cantera's start moved. Tracks an earlier version added are brought up to date, their races
  kept.

**4.18.5**
- **YouTube** (SimEffects → Analysis): **Sign In** with just your Google account works again: the app's own Google
  client wasn't read since 4.15.1 (it was stored with a hidden byte order mark), so the YouTube window asked for an
  OAuth client ID and secret of your own. Those boxes are folded under **Your own OAuth client** again.

**4.18.4**
- **Video → Recording** records a monitor Mini Mirror is mirroring (it failed with *The parameter is incorrect*,
  0x80070057: Windows gives a program one capture of a monitor, and the mirrors had it). The mirrors now take their
  pictures from the recording's capture while it runs, and their own again after; the same for the virtual webcam and
  SimEffects → Analysis' race videos.
- **Video → Recording**'s monitors are numbered as Windows numbers them (Monitor 1 is Windows' 1); they were numbered
  left to right, top to bottom, so two stacked monitors came out the other way round.
- **Mini Mirror with overlays over a game:** the mirrors, widgets (SimEffects' overlays…), the FPS overlay and the
  title bar's bubbles are drawn in software. On the graphics card each change of a see-through window was copied back
  from it behind the game, holding every one of the app's windows up (mirrors and overlays at a few frames a second
  with Forza running). Mini Mirror's and Video's captures ask the graphics card for high priority.
- **Mini Mirror** tries the monitor's fast capture again when the displays change: a monitor switched off overnight
  left it on its slow fallback (GDI, a few frames a second) until the app restarted.

**4.18.3**
- **SimEffects → Analysis → Shared Session Manager → Account** has a **Port** box beside the Server, filled with
  38901, ForzaLeaderBoard's port now (38900 reached another server from outside, so sign-in failed with *Can't reach
  ForzaLeaderBoard*).

**4.18.2**
- **SimEffects → Analysis → Shared Session Manager → Account** has a **Server** box, filled with
  www.forzaleaderboard.com: another address (such as the server's LAN address) for testing, `host:port` for another
  port; ForzaLeaderBoard's key is still checked whatever the address. Signing in with no user and password connects to
  another server anonymously.

**4.18.1**
- **SimEffects → Analysis → Shared Session Manager → Account** asks only for your ForzaLeaderBoard user and password:
  the Server section (address, port and server key) is gone, and a problem with the server's key reads *Can't reach
  ForzaLeaderBoard*.

**4.18.0**
- **SimEffects → Analysis → Shared Session Manager** shares on **ForzaLeaderBoard** (www.forzaleaderboard.com), which
  makes leaderboards of the sessions shared, not on Daisy's Server: a connection of its own, with the server's key built
  in. Notepad and Process Analyzer stay on Daisy's Server. The sessions shared before were moved there and are still
  this install's.
- **Account** (the person icon, bottom right): sign in with a ForzaLeaderBoard account (**Sign up** opens the website)
  so your shares are filed under it, or leave it empty to share anonymously as before; **Server** sets another address,
  port and key (testing, or your own copy), **Default** goes back.
- **View on ForzaLeaderBoard** (the globe): the session picked on the website. After a share: *Shared. It'll be on the
  leaderboards in a few minutes.*
- **Open in Daisy's App** on the website opens the session in Analysis → Compare as Session 1 (a `daisysapp://` link,
  registered by the installer and the app; handed to the running copy). A session on a server you haven't used asks
  first.
- A share also sends each lap's time, the car's PI, the app's version and, in Forza, the car's number, drivetrain and
  (Motorsport) track number, for the leaderboards.

**4.17.28**
- Nothing in the app tries to connect again for ever, fast: every module that reconnects by itself waits longer after
  each failure, warns in its log when it keeps failing, and the worst cases stop and say so (Core's `RetryGuard`).
- **Daisy's Server**: every connection try, from any module, goes through one limit: after a failure (or a connection
  the server closes at once) 5 s, doubled each time up to 5 minutes; after 30 tries in 10 minutes the app stops
  trying, with a notification, until **Connect** in Settings → General. Notepad's and Process Analyzer's
  channels wait longer each time a channel is lost too (5 s up to 5 minutes).
- **Zabbix**: while it can't be read, its refreshes wait 30 s, doubled up to 10 minutes (not a new sign-in every
  refresh); **Refresh** tries at once.
- **Home Assistant**: tries again up to every 5 minutes (was every minute, for ever); a connection it closes at once
  waits longer each time.
- **Plex → Now Playing**: while Plex doesn't answer, asked again after 10 s, doubled up to 2 minutes (was every 5 s).
- **AI** (its own agent): a rate limit or busy server is waited for 8 times at most (about an hour), then it stops
  with the error.
- **Button2Key Remote**: its listener for phones finding the PC no longer loops without a pause on a network error.

**4.17.27**
- **Daisy's Server 0.3.0**: no more tokens. Settings → General → Daisy's Server has no Token row: the app keeps the
  server's key from the first connection (the **Server key** row, with **Forget** for a reinstalled server) and
  connects only to the server that has it. User and password are optional: without them the app connects without
  signing in, which **Share Session** (SimEffects → Analysis) can use; your shares are still yours to edit and delete,
  shown by your PC's name, and others' anonymous shares say *(anonymous)*. Notepad and Process Analyzer need you signed
  in. Needs Daisy's Server 0.3.0 (an older one says to update it).
- When the server couldn't be reached (or turned the app away), Notepad and Process Analyzer tried again at once,
  waking each other, hundreds of times a second, until the PC ran out of network ports; now each waits as it should.

**4.17.26**
- **Gaming → Devices**: the device's picture stays at its full size, the axes beside it taking the rest of the width.
- **Device Widget**: much larger text, the button numbers largest; buttons held together have a dot between them (3 · 12,
  not 312). Its button is now the pop-out icon; **Make Widget** (the widget of the picture) is gone, and a right-click
  of the picture makes the Device Widget.

**4.17.25**
- **Gaming → Devices**: a throttle's, joystick's, HOTAS's and wheel's axes can be a **Thruster** (left / right, up /
  down), for the small analog stick many have, drawn as a small stick in the picture (a throttle's Rx and Ry take it
  by themselves; the others only when picked).
- The device's picture takes the left third, its axes the right two thirds beside it; Calibration comes next, then
  the buttons, each part split by a thin line.
- A drop-down after the buttons sets how many the device really has (Windows often says 128 for 32), kept for it:
  the tab, the picture and the Device Widget show only those.

**4.17.24**
- **ForzaWheel**: the app no longer freezes when the wheel base stops taking force feedback, which 4.17.19 didn't
  fully fix (it froze again on the rig in FH4). Every force sent to the wheel's driver is now given up on after half a
  second, where only the commands were before: a stuck force held the controllers' lock for ever. The wheel's input
  is still read; its forces come back by themselves once it's switched off and on. Stop and the tab never wait on
  the emulator's thread for more than a second.
- **SimEffects → Wheel**: a Fanatec base that stopped taking reports is no longer closed (closing it waited on the
  stuck write) or written to again every 30 s; it's looked for again once it's switched off and on. After its first
  failure, the report that can't time out isn't used.

**4.17.23**
- **SimEffects → Analysis → Compare**: the chart's readout at the mouse is on its left, so what's coming isn't
  covered (on its right only at the chart's left edge, where there's no room).

**4.17.22**
- **SimEffects → Analysis → Compare**: comparing two sessions, the **Tips** take the right half of the row under
  the chart (Brake Point, Brake Release, Throttle and Shifting the left half); one session as before.
- Session 1's and 2's drop-downs (and the session's title) show the car's class before its name: "[A] 2009 …".
- The module names no app or server: **Share to Server**, **Delete from Server**, "The server isn't set up"; YouTube
  uploads no longer add "Recorded with Daisy's App" or its tag; Export Tracks suggests `Tracks-<date>.json`.

**4.17.21**
- **SimEffects → Analysis → Shared Session Manager**: **Driver** is who shared it by their display name on Daisy's
  Server (looked up when listed, so a new display name shows everywhere; sessions are shared with the user name only,
  Analysis' Driver name no longer sent). Needs Daisy's Server 0.2.4; with an older one it's the user name.
- A double-click (or Enter) on a shared session puts it in **Session 1** and empties **Session 2**, whose list is
  then that track's sessions, or "-- No Matches --" (it went into Session 2, Session 1 left as it was).
- **Every table's column filter** (right-click a header): with more than 5 choices, a small search box at the right of
  Clear narrows the list as you type. (The filter is now Core's, for every module's tables.)

**4.17.20**
- **SimEffects → Profiles**: no checkbox on the blocks any more; every game always has its profile. **Activate** at
  the top right of a block uses and plays it; the one in use says **Active** and has the blue edge. A game's own
  processes starting (with its Auto Start on) makes its profile active as before, now for every game.
- Processes: more than 3 scroll in a list 3 tall; clicking in the box drops down the running programs (typing
  narrows them, a click or ↓ and Enter adds one) in place of **Add a running program…**. **Defaults** went.

**4.17.19**
- **Gaming → ForzaWheel**: the app no longer freezes when the wheel base stops taking force feedback (on the rig, a
  Fanatec base in Forza Horizon 4: the forces stuck where they were, hard right once, while steering still worked,
  and Stop then hung the window). Commands to the wheel's driver are given up on after a second; the base's driver
  can't be cleared from the app, so ForzaWheel says to switch the base off and on, and reads the wheel without forces
  until the next Start.
- **SimEffects → Wheel** (Fanatec): the rev LEDs and display are sent at most 20 times a second, and a report the
  base doesn't take within a quarter of a second stops the sending ("switch it off and on"; looked for again every
  30 s) instead of holding up every light. Both hangs had the Wheel's write and Fanatec's force-feedback driver
  stuck on the base together, starting the day the Wheel was first switched on with ForzaWheel running.

**4.17.18**
- **SimEffects** has one bubble in the title bar while a profile's tools run: the profile's short name, then each
  running, a line between them (e.g. **FH: Shaker | Overlay | Wheel**; click it for Profiles). The Shaker, Overlays,
  AmbiLight and Arduino had a bubble each before; the Wheel's is new. **Profiles**: each game's **Short Name** (FH,
  FM, IR, ACC, AC, ACE, and Desktop) in its Options, to change, and first in its line.
- **SimEffects → Analysis**: the scores are one tile again, a line between each (Overall, Consistency, Brake,
  Throttle, Impacts / Crashes). **Delta** is always at the bottom of Channels, greyed out without a Session 2 to
  compare with.

**4.17.17**
- **SimEffects → Profiles** is a block per game (Forza Horizon, Forza Motorsport, iRacing, ACC, Assetto Corsa,
  AC EVO, and Desktop for no game), 3 or 4 across as fits, in place of the Profile and Auto Start Modules cards. A
  checkbox at the top left switches a game on (its profile made with the game's port and processes the first time) or
  off (left out of the Profile drop-down and Auto Start; the one in use gives way to the first one on, stopped). Each
  shows a line of what it's set to, then **Options** (Version, UDP Port, Auto Start, Processes, **Defaults**: the
  game's own port and processes) and **Modules** (a chip per sub-module, their names on the line while folded), each
  folding away. **Use** picks a game's profile; the one in use has the accent's edge. Units are above the blocks.
  Edit, New and Delete went (a profile per game). A new Forza Horizon profile's port is 8001 and its processes include
  fm4.exe and azimuth.exe, as the defaults have them.

**4.17.16**
- **SimEffects → Analysis → Shared Session Manager** (Share Session before): the sessions to share are ticked in a
  drop-down (Shift-click ticks every one between), then **Share** sends them one after the other, the title bar
  saying which ("2 of 5") and how far. Each goes as its track: no **Title** or **Description** to type (the server
  keeps the fields), and no Title column. Every button is at the bottom (**Share**, **Import** with a new icon,
  **Compare**, **Open on YouTube**, **Delete**, **Refresh**; **Auto** and **Close** at the right); **Remove** (the
  same as Delete) and **Export to a file** went.
- **Session Manager**: **Share** opens the Shared Session Manager with the sessions picked ticked; a right-click on a
  session has **Load**, **Share**, **Upload to YouTube**, **Open on YouTube**, **Show in Folder**, **Show Video in
  Folder**, **Delete Video Files** and **Delete**.
- A session shared before its race video was on YouTube gets the video's link once it's there, so others can watch it
  (shared without one, the link stays empty).
- **Playback**: **To the start** goes to the start of the lap the cursor's in, and pressed again within 3 seconds to
  the lap before's, and so on (in lap 1, the start). **Rewind 4×** went. The readout at the cursor is always on its
  left, so what's coming isn't covered, and isn't shown until there's room.
- **Scores**: comparing two laps of the same race shows its scores once (4.17.14 showed the same scores twice).
- **Delta** in Channels highlights like the others. The Session card's **Export** icon went.

**4.17.15**
- **Back and forward through the AI tab's sessions too**, and Notepad's and Terminal's tabs and Logs' (4.17.13 left
  out tabs that can be closed). A tab that's been closed since is passed over.

**4.17.14**
- **SimEffects → Analysis**: one **Channels** drop-down for both sessions (Session 2's went): a channel shown,
  hidden or highlighted in both, and **Delta** in it (on at first; a chip in Session 2's row before). **Combine** is
  in Session 2's row where its Channels was. The two laps' times are in a block before the scores (in Session 1's row
  before): S1's, S2's, and the difference under them, red when S2's slower, green when it's faster.
- **Scores**: Session 2's show too when it's the same race (another lap), so S1 and S2 highlighted each show their
  own session's (only another race's did).
- **Brake Point**, **Brake Release**, **Throttle** and **Shifting** two by two, the **Tips** beside them as high as
  both rows (five across before).

**4.17.13**
- **Back and forward through every level of tabs**: each sub-tab opened is a step of its own, not only the module
  (SimEffects → Shaker → Overlays, then Video → Mini Mirror: back goes Video, Overlays, Shaker, SimEffects). Every
  row of tabs counts, at any depth: modules' sub-tabs, Audio's (Volume, Levels, Delay) and Settings' pages. Tabs that
  can be closed (Notepad's, Terminal's, AI's sessions, Logs) aren't steps.

**4.17.12**
- **SimEffects → Overlays**: the boxes stay after a profile plays, stops or changes (all but Dash went, and Dash's tick
  showed off: Inputs' Read From was put in its new box while still in the last one).

**4.17.11**
- **SimEffects → Analysis**: a race's last lap counts as a whole lap (it showed "Lap 3 (part)": the log stops as the
  line's crossed at the finish) when the game recorded it, or (someone else's) when it's as long as a whole lap.
  The race drop-downs show the fastest lap and how many, "(2/3)", for a race of more than one lap. Session 1's list
  is sorted by name (the track, then the car), the title row's by date; the three use the same code. **Import…** at
  the bottom of Session 1's and Session 2's lists opens Share Session searched for Session 1's track ("No shared
  sessions for …" when there are none); a double-click (or Import from a file) puts the session in that slot.
- **Scores** in four tiles: **Overall** and **Consistency** in one, **Brake** (application / release), **Throttle**
  (application / release), **Impacts / Crashes**, each number its colour. Consistency is now two numbers, **brake /
  throttle**: how alike the brake points and throttle applications are lap to lap, each corner's spread in metres
  (two laps or more; the laps' times in 4.17.8). With a Session 2 (another race) both sessions' scores and time
  splits are side by side; S1 or S2 highlighted shows only that one's.
- **Playback**: no 8× rewind or fast forward; **To the start** (|<) first and **Next lap** (>|) last, greyed out
  with no lap after the cursor. Session 2's Channels drop-down is at the right of its row, as Session 1's.

**4.17.10**
- **Back and forward through the tabs**: the mouse's back and forward buttons (and a keyboard's Browser Back /
  Forward keys) go back through the tabs and sub-tabs in the order they were opened, and forward again, as in a
  browser (SimEffects → Analysis, then Video → Recording: back goes to Analysis). Opening another tab while back drops
  the ones ahead. Two shortcuts, **Back** and **Forward**, in Settings → Shortcuts (unbound to start with).
- **Tools → Screen**: beside each shortcut's button, what it's bound to, or **Unbound**.

**4.17.9**
- **SimEffects → Overlays**: no list. A box for each of the 8 overlays, four across and two down (Dash, Inputs,
  Performance, Tires, Track Map, Position, Timing, Leaderboard), each with a picture of it, all its settings (Inputs'
  overlay, speed and Read From in its one box) and a tick at its top left that switches it on. One switched off has no
  window and nothing reading for it; its shortcut, the eye beside it (show / hide) and **Edit** work only while it's
  on. Inputs has its own shortcut too.
- **Dash**: a **speedometer** right of the tach (the speed large in the middle; its scale grows with the car), either
  dial can be off, and a **Digital** look: one low strip with a bar of lights for the RPM and its number, the gear,
  the speed and the TCS and ABS lights. Its window takes the new shape, as wide per dial as before. Analysis' exported
  videos keep the round tach.

**4.17.8**
- **SimEffects → Analysis**: no Session box. Its race picker (200 px wide; its list as wide as its races) and icons
  are at the top right of the card below (Share still last), now titled **Session:** the track and the lap's time
  (the best lap for the whole race; the race's line is its tooltip). The scores sit between Session 1 and 2's rows
  and the Channels, as high as the two rows, with the time split under them, its names and shares on the colours.
  The key numbers under it (Brake peak…) are hidden.
- **Scores**: no **Steering** (off-road, or holding a car on the limit, takes many small corrections: a quick lap
  scored 0). **Consistency** is how alike the laps' times are (two laps or more, a standing start's first lap left
  out; how alike the brake zones were before, which differ corner to corner anyway). **Impacts** (lighter hits, other
  cars mostly) and **Crashes** (3.5 g or more, walls mostly) have tiles: Impacts orange from 1, red from 4; Crashes
  orange at 1, red from 2.

**4.17.7**
- **Video → Mini Mirror and SimEffects → Overlays:** the logs say how fast the app really puts its windows on screen,
  for a PC where mirrors and overlays lag only while both show: the app draws all its windows on one thread, and
  see-through ones (mirrors, overlays) cost it a copy back from the graphics card each time they change. A mirror's
  lines in the Video log (15 s in, then each minute) add the frames a second the app drew over 3 s and the see-through
  windows showing, with their sizes; "WPF behind" (under 30 a second) counts as slow, so it's logged at Info. While an
  overlay is drawing a game, the SimEffects log has its readings a second, how many it drew, the app's frames a second
  and the see-through windows showing (15 s in, then each minute it's behind; each minute on Debug logging).

**4.17.6**
- **SimEffects → Analysis → Share Session**: a share shows in the title bar while it goes, as **Analysis: Preparing**
  and **Analysis: Uploading n%** (blue), then **Analysis: Share Complete** (green) or **Analysis: Share Failed** (red)
  for 10 seconds; with Share each session automatically on, **Analysis: Waiting for YouTube** while a race to share
  waits for its video. Clicking it opens Analysis.
- **SimEffects → Analysis → Compare**: the **Channels** drop-down stays open while channels are shown, hidden or
  highlighted, so several can be changed at once; a click on its button closes it (or leaving the window).

**4.17.5**
- **SimEffects → Shaker**: every effect's column in the meters (and the meters' widget) shows its volume marker all
  the time, like the devices', so each effect's volume can be seen at a glance; grey while the effect (or device) is
  muted. (4.17.3 showed it only for 5 seconds after a shortcut.)

**4.17.4**
- **SimEffects → Analysis → Share Session**, laid out again:
  - **Session** (new) is a drop-down of every session of yours (Session 1 at first); picking one fills its **Title**
    and **Description**, which now sit side by side (Session and Title on the left, Description on the right). The
    "This session" line went.
  - A session is shared once: **Share** goes once it's shared, and **Remove** is there instead. **Export** saves the
    session picked (Session 1's lap picked, as before).
  - **Share each session automatically** is a button at the bottom right, between Refresh and Close: blue while it's on.
  - **All Shared Sessions** (was On Daisy's Server): the **Search** box is at the top right and starts empty; the "n of
    n shown" count went.
  - A double-click (or Enter) on a shared session puts it in Compare and closes the window.

**4.17.3**
- **SimEffects → Shaker:** turning one effect up or down with a shortcut (its own **Volume Up** / **Down**, or **Effect +** /
  **-**) shows its volume in the meters (and the meters' widget) as the devices' is: the small marker beside its column,
  for 5 seconds after the last press, then fading.

**4.17.2**
- **SimEffects → Shaker:** **Curbs**, **Impacts** and **Crashes** play at a device's **Big Effects** frequency (a new
  slider in the device's settings; Off: their own Hz), held there, with a curb's bumps at least two waves long. The
  **Dayton Audio BST-300EX**'s is **32 Hz**: where it was felt hardest on the rig (the Engine's tone at low revs in
  Forza Horizon 6, recorded from the device: a steady 30–33.5 Hz), now also its Test tone (was 40 Hz).

**4.17.1**
- **SimEffects → Shaker → Effect Shortcuts**, now in the order **Next Effect**, **Previous Effect**, **Highlight**,
  **Mute**, **Effect +** and **Effect -**:
  - **Highlight** (was Isolate on / off; its shortcut kept): on / off for the picked effect, several at once. While
    any are highlighted only those play; turning the last one off puts every effect's mute back as it was.
  - **Effect +** / **Effect -** (new): the picked effect's volume up or down 5%.
- **The meters (and widget):** a muted column has a thin grey line from top to bottom; a highlighted effect's column
  is outlined.

**4.17.0**
- **SimEffects → Analysis → Share Session** (new; the share icon at the top right of the Analysis card, where Import
  was): sessions shared on your Daisy's Server (Settings → General), for everyone who uses it.
  - **This session** (Session 1): a **Title** and **Description** to edit (the track, car, best lap and so on at
    first), **Share** (once shared, it sends them again), **Remove**, and **Export** to a file and **Import** from one
    as before.
  - **Share each session automatically**: each race kept from then on is shared by itself; when its video is going to
    YouTube, it waits until it's there, so it's shared with the video's link.
  - **On Daisy's Server**: every session shared there, in a table (date, driver, game, track, car, class, laps, best,
    video, title, who shared it and when). The search looks in every column as you type, and starts with Session 1's
    track; a right-click on a header filters it, a click sorts. **Compare** downloads the one picked and puts it in
    Session 2; **Open on YouTube**; **Delete** takes one of yours off. The list updates as others share.
  - Everything goes over the app's connection to Daisy's Server, encrypted with its token. Needs a Daisy's Server
    with the new sessions module.
- **SimEffects → Analysis:** the Analysis Manager is the **Session Manager** again, with a **Server** column (Shared,
  Sharing, Waiting for YouTube or Failed).

**4.16.3**
- **Video → Mini Mirror:** a mirror no longer waits for the app's UI thread to draw each picture: it hands over its
  newest and carries on, and the window draws it at WPF's own drawing priority, so a busy app can't hold the mirrors
  back and many mirrors can't hold up the app's window and its clicks. Mirrors set above 64 a second can reach it
  (Windows' 1 ms timer while one runs).
- **Video → Mini Mirror:** the Video log says where a slow mirror's time goes, for a PC where mirrors crawl: when one
  is shown (its window, region and rate, and whether the app draws on the graphics card or in software), 15 s in, and
  each minute it's slow (each minute on Debug logging): pictures captured a second and what each cost the capture
  (8-bit, HDR to SDR or GDI), composed and how long that took, the real waits between frames, pictures drawn and
  skipped, and how long the UI thread took to get to each. A capture refused while Video's recording, virtual webcam
  or SimEffects → Analysis' race video holds the same monitor says so (Windows allows a program one capture of it).

**4.16.2**
- **SimEffects → Shaker:** the meters (and their widget) show a column per device on the left, set apart by a faint
  line: what it's playing, with a small marker at the volume it's set to (red while it's muted).
- **SimEffects → Shaker:** Reset Effects, Level Wizard and Add Effect are icons, and **Effect Shortcuts** (beside them)
  binds **Previous Effect**, **Next Effect**, **Isolate on / off** (only that effect plays; again, every effect's
  mute as it was) and **Mute on / off** (that effect alone). The picked effect is outlined in the list and bright in
  the meters, as the Level Wizard's step is.

**4.16.1**
- **SimEffects → Analysis → Compare:** each Session row's channels (Speed, Throttle, Brake, Steering, Clutch, RPM,
  Gear) are all in one **Channels** drop-down, a box, colour and name each as before, with a dot on the button in the
  colour of each one shown; the Video timeline's too.
- **SimEffects → Analysis:** **Video** is dimmed as **ON** is while the profile is stopped (or Analysis is off).

**4.16.0**
- **Plex → Scanner** (a new sub-tab): tools that look through the libraries' files, in three parts.
  - **Duplicates:** titles with more than one file (a 720p and a 1080p of the same movie, say), from Plex's own list,
    or **Across libraries** for the same title in two libraries too. Each title's files are under it with the best
    one ticked (highest resolution, then bit rate), its version, bit rate, size, library, when it was added and its
    path; every column sorts and a box searches. **Pick All But the Best** or **Pick All But the Smallest**, then
    **Delete Files** deletes them from the disk (never a title's last file) and has Plex look at those folders again.
  - **Space:** what each show (and each of its seasons) or movie takes: files, size, size per episode, resolutions,
    codecs, bit rate and hours, and roughly what it would take after a transcode with a video profile, and what that
    saves. Picked shows, seasons or movies go to Transcode's queue.
  - **Transcode:** makes whole shows, seasons or movies smaller with FFmpeg on the graphics card (NVIDIA, Intel or
    AMD's encoder), one file at a time below normal priority: to one of the app's video profiles (its codec, height,
    bit rates and quality), keeping every audio track, subtitle and chapter, and 10-bit and HDR10 pictures as they
    are. Each new file is checked (as long as the original, and smaller) before it replaces the original, or goes
    beside it as another version; Plex then looks at the folder again. **Get FFmpeg** downloads FFmpeg 7.1 (later
    builds need an NVIDIA driver GTX 10-series cards never got).
- **Video profiles are the app's:** Video → Recording's quality profiles are now one list in the app's core
  (`VideoProfiles.json`, read from your Recording settings the first time), shared by Recording and Plex → Scanner.
  Two new ones: **1080p** (HEVC, 4–6 Mbit/s) and **720p** (HEVC, 1–2 Mbit/s).

**4.15.5**
- **SimEffects → Analysis** comes with the developer's tracks as they are now: 324, Forza Horizon 4's (92, new) as well
  as Horizon 5's (144) and 6's (88), with the names, maps and starts brought up to date. Added once, as before: a
  track you've deleted stays gone, and yours keep their names.

**4.15.4**
- **SimEffects → Analysis → Compare:** the friction circle is smoothed: each dot is the g averaged over a moment
  round it (a quarter of a second at first; **Smooth:** off, 0.1, 0.25, 0.5 or 1 s beside its Brake and Throttle), so a
  bumpy corner no longer scatters it. What's recorded doesn't change, only how it's drawn.
- **Compare's chart:** **RPM** and **Gear** can be drawn too (each its own lane, or on the combined timeline), from a
  **More** drop-down at the end of each Session row: a box, colour and name for each, as the others, and a dot in its
  colour on the button for each shown. The readout shows them.
- **S1 and S2:** a click highlights that session on the chart (every line of it in white, the other's faded; again:
  not); a right-click opens the window to find a session, as a click did.
- **The race videos:** a click on a video (YouTube's too) plays or pauses Compare, everything with it; it used to
  reach YouTube's player, which played a moment and was paused again to keep in step. Two videos side by side now
  have the same room above them and a black frame round the picture, whether they play from the file or YouTube.
- "By time (no distance in the telemetry)" is no longer shown above the chart.

**4.15.3**
- **SimEffects → Analysis → Compare:** a race video played from YouTube no longer stutters as it plays. It was played
  again from its place each time the app asked YouTube where it was while it was still loading, so it started loading
  again, and again. Now a YouTube video is loaded and its start buffered as soon as the session's shown (played a
  moment muted, then paused), before you press Play; while it plays, it's only put right when it's half a second off
  (measured where it is now, not where it was last heard); and if YouTube has to wait for more of the video, Compare's
  playback waits with it (the cursor, map and the other video), so they stay together.

**4.15.2**
- **SimEffects → Analysis → Compare:** playing a session no longer stutters the whole app, or freezes it with two
  sessions' videos: as it played, every chart (Compare's, the Video's timeline, the strip under it, the Track Map and,
  since 4.14.1, the friction circle) was drawn again each frame of the screen, which took all of the app's time. Now
  only the cursor, the dots and the readout move; the charts under them stay as they were. A video's frames also reuse
  their memory rather than taking a new 3.7 MB each. The readout's time along the distance showed "Â·" for "·".
- **Widgets:** SimEffects' overlays (Inputs, Dash, Analysis' blocks such as the Track Map, the Shaker's meters) catch
  a right-click all over, as every other widget does, so it opens the edit strip; before, only where they drew
  something (a right-click on the rest went to what was under them). One set to **Click through** still needs
  Ctrl+Shift held, as every widget does.

**4.15.1**
- **SimEffects → Analysis → YouTube:** sign in with just your Google account: the app has its own Google OAuth
  client now, so **Sign In** opens Google's page in the browser and that's all (your own client is still there, folded
  under **Your own OAuth client**). While a video uploads the title bar shows it: **YT: 24%, 4.5Mb/s, 1:24** (done,
  speed, time left), the video's name when you point at it; clicking it opens Analysis. The upload's progress moves as
  it goes rather than every 8 MB.
- Core 0.63: YouTube.AppClient (the release builds the client in from a GitHub secret: it isn't in the source).

**4.15.0**
- **SimEffects → Analysis → YouTube** (new): the YouTube mark in the Analysis Manager (left of the Event Shortcuts
  button) signs in to YouTube with your own Google OAuth client (a Desktop app client with the YouTube Data API on)
  and sets what happens to race videos: **Upload each race's video** as it's saved, **Upload as** Unlisted, Private or
  Public, and **Delete the video file once it's uploaded**. Each is named from its session (track, car, best lap,
  game). The Manager has a **YouTube** column (on YouTube, uploading n%, waiting, failed) and, for the rows picked,
  **Upload to YouTube**, **Delete Video Files (kept on YouTube)** and **Open on YouTube**. A race whose file is gone
  plays from YouTube in Compare, in step as before. An exported session carries its YouTube link, so an imported one
  plays its video too. The YouTube account and upload are Core's (any module can use them); the player is Shared's.
- **Compare**: when Session 1 and Session 2 both have a video, they play side by side (S1 left, S2 right, each named,
  each with its own volume and Mute; S2 muted at first), Session 2's at the same place along the chart; the Track Map
  and friction circle make way, here and popped out.
- **Compare**: the chart's axis along the distance has Session 1's time under each distance, and the readout the time
  at the mouse (both sessions'); the popped-out Video's timeline too.
- **Compare**: Session 2 can be Session 1's own session when it has two laps or more, to compare its laps, even on a
  track with only that session.

**4.14.1**
- **SimEffects → Analysis → Compare**: a pause in a session (the game paused: no data for a second or more) is marked
  above the chart with an icon and how long it was, and starts hidden: cut out of the chart's time, the clock and
  Delta, and playback jumps over it, the race video with it, so the video keeps up with the data. A click on its icon
  shows it again (shaded; the video plays through it), another hides it.
- The **friction circle** under the chart has a large white dot at the cursor, moving with playback (and with the
  mouse on the chart).

**4.14.0**
- **Plex** (new module, its own tab): admin tools for a Plex Media Server. The setup wizard asks how to connect: this
  PC's Plex (its token from the registry), a plex.tv sign-in in the browser and a server of the account, or an
  address and token; and Tautulli's address and API key (filled in from its settings on this PC). Five sub-tabs:
  - **Now Playing**: every stream, who, what, on which player, local or remote, how it plays (Direct Play, Direct
    Stream, Transcode, hardware or not, audio transcode, burned-in subtitles, relayed), bandwidth and progress, and
    **Stop**; what the server is busy with; Tautulli's recent plays.
  - **Server**: its version and update, plex.tv sign-in, remote access; **Checks** of what's wrong (remote access,
    an update, Plex's backup or optimisation switched off, unmatched items, a big write-ahead log, low disk space,
    an old backup, leftovers of past repairs, errors in its log, Tautulli's server identity); libraries with Scan,
    Refresh Metadata, Analyze, Empty Trash; Plex's maintenance jobs; on its own PC its folders' sizes, Clear Photo
    Cache, Restart Plex, the leftovers with Delete, and the last day's log errors grouped by message.
  - **Database** (on the server's PC, with Plex SQLite): Check and Quick Check while Plex runs; **Repair** (Plex
    closed, a copy kept: compact and reindex, or rebuild a damaged one from a dump); **Back Up Now**, and backups on a
    schedule, daily or weekly, by a task in Task Scheduler that runs a script without the app (a consistent copy
    while Plex runs, checked, with Plex's settings; the newest N kept); every backup (and Plex's own) with **Restore**.
  - **Posters**: a library's 4K, HDR and Dolby Vision titles ticked, and a banner ("4K", "4K HDR", "4K DOLBY
    VISION", text and look set here, previewed) put on all their posters at once, or taken off (the poster before
    selected again).
  - **Tautulli**: its statistics for 7 to 365 days, and every user.

**4.13.6**
- **SimEffects → Analysis**: a Forza Horizon race is found on the track (or place) whose event was entered, after the
  event's intro. Horizon runs the intro, with the car high over the start, as a race of its own and then loads; the
  real race starts on the grid, which can be farther from the event than the start radius, so Tunnel Run was a new
  track. An intro (nothing driven) now hands its entry to the race that starts just after it.

**4.13.5**
- **SimEffects → Shaker**: Road Feel is felt on a rough road, not only seen on its meter. About a third of Forza
  Horizon's packets repeat the last one's suspension, and were read as no movement at all, so every bump was chopped
  into a stutter (35% of the frames on a dirt road read 0 m/s): such a packet keeps the last speeds, which Impacts and
  Analysis' suspension read too. Road Feel holds each wheel's bump for about a tenth of a second (a steady rumble, not
  one switched on and off with every frame); a device for several wheels feels the busiest of them, not their average
  (a device for all four got a quarter of a bump; Off-Road too); the rumble wanders from 70% to full strength (it was
  45%); and hits turn the rest down to 50% (it was 30%, which left a road of many bumps quiet under them). Every 30 s
  while it plays, the log (Support → Logs, SimEffects) has a line per device: how strongly each effect played on it
  and how much the limiter turned it all down.

**4.13.4**
- **SimEffects → Analysis** finds Forza Horizon's tracks on the right map. A race that starts where none of the map
  set's tracks or tagged places do is looked for on the game's other maps (FH5's Mexico, Sierra Nueva, Hot Wheels
  Park; FH4's), and the map with the nearest is switched to, so a race there is on its track, not a new "Track n". In
  free roam, right on top of another map's track or tagged place (30 m), with none of the map set's near, that map is
  switched to. While a race's track is known, the ground no longer switches the map (it switched to Mexico halfway
  round Sierra Nueva's Cadcada Fuerte, and the races after were new tracks).

**4.13.3**
- **SimEffects → Analysis:** the video's **volume** slider and **Mute** work, under the video and popped out. The gaps
  between the **Video**, **Track Map** and **friction circle** are grips: drag one to resize them, and they stay as you
  leave them.
- **Analysis card:** the values along the chart's axis are twice as far apart. Three small buttons sit at the top right
  of the chart, in the marks' row: a filter to pick which kinds of mark show (only crashes, no impacts…), **Previous
  Event** and **Next Event**, which move the cursor to the next mark, the video and map with it, and show its tooltip.
- **Analysis Manager** (the Session Manager renamed): a controller icon binds Previous Event and Next Event to a key or
  a controller button.
- **Settings → SimEffects → Analysis → Left Foot Braking:** throttle and brake together only count when both are over
  40%.

**4.13.2**
- **SimEffects → Analysis:** the words Current Location are a compass icon now, and the folder icon is gone from the
  Session card. **Laps and Races** is called **All Sessions**, and clicking one of its rows loads that session above while
  the table stays where it is. The **Map** card is hidden for now.
- **Racing Statistics:** **Last races** is always one line of whole circles, as many as fit the block, reaching its
  right edge and changing with its width.
- **Analysis card:** **S1** and **S2** in a blue outline in place of Session 1 and Session 2; the session box is twice as
  wide and the lap box half.
- **Session Manager:** the buttons are icons (their names in their tooltips). The totals are tiles at the top right, with
  the free disk space as a percentage and a bar. Right-clicking **Track** shows how many sessions a track has when it's
  more than one: Track Name (3). The Session Manager heading is gone (it's in the title).

**4.13.1**
- **SimEffects → Analysis:** the Smoothness card is gone. **Current Location** is a small window now, from the link right
  of the trash can on the Session card's title row. **Racing Statistics** moved to the right of **Discovered Tracks**,
  now called **Known Tracks**. **Session Analysis** is now just **Session**, and **Compare** is **Analysis**.
- **Session Manager:** pick several sessions with Ctrl or Shift and **Delete** takes them all (Load and Show in Folder
  want one). The boxes in the headers are gone: right-click **Date**, **Game**, **Track**, **Car**, **Kind** or
  **Video** for a list to tick, as on the laps table. **Recording Options** takes you to Video → Recording.
- **Classes run X, R, S2, S1, A, B, C, D** top to bottom: in the laps table's sort and filter list, and Best Times'
  Class box.

**4.13.0**
- **SimEffects → Analysis → Compare:** Session 2 no longer lists Session 1's session; with no other session on the
  track it says *-- No Matches --*. Click the words **Session 1** or **Session 2** for a small window to find one: a
  table sorted by any column, searched by track or car, Game, Kind and Video filtered from a right-click on their
  headers; what you pick shows behind straight away (**Select & Close** or **Close** when you're done). The channels
  are twice as far apart, and **Combine** (left of Speed) puts them on one timeline per session. The table of corners
  is gone: the **friction circle** is there instead, with its own Brake and Throttle.
- **Under Compare:** Brake Point, Brake Release, Throttle and Shifting with **Tips** beside them on one row, then
  Smoothness. Brake Analysis and Throttle Analysis are gone.
- **One table** instead of Best Laps, All Laps and Races: the drop-down at its top right picks **All Laps**, **Best
  Laps** or **Races**. No filter boxes over it: right-click the **Game**, **Track**, **Car** or **Class** header for a
  list to tick one or more. Picking a row loads it without scrolling the page up.
- **Session lists:** an icon after a session with a race video, and the date without the year.
- **Widgets moved to SimEffects → Overlays:** Tires, Performance, Timing, Position, Leaderboard and Track Map are all
  in its list to tick, and no longer on the Analysis tab.

**4.12.0**
- **SimEffects → Analysis → Session Manager:** the wrench at the right of Session Analysis' title opens a window of
  every session recorded: date, game, track, car, kind, laps, best, and the disk each takes (its data, its race video
  if it has one, both), with the totals above (sessions, data, videos, total, free space). Sort by any column's header
  (newest first at first), filter with the boxes in the headers; **Load** analyses the session picked in the window
  behind and leaves this one open; **Show in Folder** and **Show Video in Folder** open Explorer with the file picked;
  **Delete** deletes a session and its video.

**4.11.0**
- **SimEffects → Fanatec is now SimEffects → Wheel, for Moza wheels too:** **Make** picks Fanatec or Moza. A Moza
  rim's ten RPM LEDs are shift lights, as Fanatec's: the newer rims (CS V2P, RS V2, GS V2P, KS, FSR V2, TSW…) in the
  colours you pick (first half, next 30%, last 20%, at the shift point, flashing over-rev, as Notify's), the ES in its
  own. Found on the wheelbase's port (close Moza Pit House if it says the port's in use); switched off, the rim's own
  LED mode is put back. Fanatec's settings and on / off carry over.

**4.10.15**
- **SimEffects → Analysis → Compare loops a section:** right-click the chart (or the whole run under it, or the
  Video's timeline) for **Set Start** and **Set End**; the section is tinted on them. The **Loop** button left of
  Play (greyed out until both are set) plays it round from its start, the video and Track Map with it; the other
  speeds keep to it while it loops. **Clear Loop** on the same menu.

**4.10.14**
- **SimEffects → Analysis records a rewound Forza race as one session and one video:** the log and the video were cut
  at the rewind too (only the part before it was kept). What was driven again is left out when the session is read,
  so its charts and laps read as driven, the video still in step. A rewind back over the line is the same race too.
- **Settings → SimEffects → Analysis → Delete Incomplete Race** (on at first): a race left before its finish (quit or
  restarted) has its session and video deleted; off, it's kept, its name in Session Analysis ending "INCOMPLETE".

**4.10.13**
- **SimEffects → Analysis keeps a Horizon race whole when it's rewound:** a rewind (the data stopping, then the race
  clock a few seconds back) was taken for a new race, so the race split in two: a short "sprint" and a new track
  starting where the rewind went back to.
- **A Horizon event's entry is matched on the map, not by height:** the car can be hundreds of metres above its place
  as the event loads (Snow Fields Hazard Circuit: 301 m), so a tagged place wasn't recognised.

**4.10.12**
- **SimEffects → Analysis finds a Horizon race's track by where its event was entered:** the place the car was in
  free roam just before the race, within the start radius of a place you tagged (Horizon puts the car on the grid,
  often hundreds of metres from the event's marker). A track keeps its tagged place after its first race, and a new
  track where it was entered; a tagged place with a track's name becomes where that track is entered.
- **Session Analysis' trash can** (beside the folder icon) deletes the session picked and its race video.

**4.10.11**
- **SimEffects → Analysis comes with every FH5 and FH6 track** as named on the developer's PC: 225, with Sierra
  Nueva's and Hot Wheels Park's on their maps, and the starts where each race begins. Tracks an earlier version
  added are brought up to date (name, map and start), their races kept.

**4.10.10**
- **SimEffects → Analysis in Forza Horizon** no longer starts a race (and its video) where a fast travel lands, nor
  keeps recording in free roam after one: Horizon's race clock runs there too, so a race now needs its distance
  driven (below 0 behind the line, or driven), and ends when it's back to 0.
- **Compare's Video, popped out:** the sync line (Race, the offset and its buttons) and the channels' line are
  centred. **Playback** has Rewind and Fast forward at 4× and 8× too (in Compare as well).

**4.10.9**
- **SimEffects → Analysis → Compare's Video, popped out,** has a timeline under it: Session 1's chart as Compare's (no
  comparing): Speed, Throttle, Brake and Steering, each with a box to show or hide it (Clutch left out), the whole run
  with its frame (drag, click, wheel) and the playback buttons. It's the same playback as Compare's, so a click or
  play in either window moves both. The window opens bigger (1000 px wide) and the video and timeline grow with it.
- **Compare's row under the chart:** the Video first, half the width and half as high again, then the Track Map (half
  as wide as before, so taller than wide), then Corners.
- **Video volume:** a slider and Mute under the video (popped out, beside its time), kept.

**4.10.8**
- **SimEffects → Analysis knows Forza Horizon's maps apart:** Forza Horizon 5's Mexico, Sierra Nueva (Rally Adventure)
  and Hot Wheels Park (and Horizon 4's Britain, Fortune Island and LEGO Valley) use the same coordinates, so a race on
  one could be taken for a track on another that starts at the same place. Each track is now on one map, and only the
  map you're on is searched (races, Name Track, Current Location, the Map card, Discovered Tracks' Nearest).
- **Which map you're on:** Forza doesn't say, so the map is picked in Current Location (a box under the track's name),
  and from then on Analysis learns each map's ground as you drive and switches by itself when you drive onto ground
  that's another map's (a notification says so). Pick the map once the first time you drive each expansion.
- **Discovered Tracks' Map column** moves a track to another map (the tracks you named before this release are all on
  the main map). The Map card has an image and dots for each map ("FH5 · Hot Wheels Park").

**4.10.7**
- **The tray icon:** while anything in the app records (Video → Recording, SimEffects → Analysis' race videos; not the
  virtual webcam), the flower's centre slowly turns red and a little larger; the background keeps its colour (the AI's
  orange, purple…), and the centre turns back when the recording stops.

**4.10.6**
- **Tools → Screen:** each feature in a card of its own with its settings (On / Off, shortcut), side by side, up to 5
  in a row and then evenly in rows.
- **Black screens → All screens:** untick it to see the monitors as they're laid out and click the ones that go black.

**4.10.5**
- **Tools → Screen → Black screens:** On / Off now switches the feature on (as Spacebar Drag's and Always on top's do,
  and kept across starts) instead of blacking the monitors, so they're blacked only by its shortcut and never with no
  way back; Off also brings them back.

**4.10.4**
- **Tools → Screen → Black screens:** a shortcut (a key or a controller / wheel / button box button) that turns every
  monitor black, nothing on them (no wallpaper, taskbar or pointer), for OLED displays; pressed again, they're back.
  On / Off on Screen's card does the same, and a double-click on a black screen ends it.

**4.10.3**
- **SimEffects → Analysis → Compare's timeline:** under the chart the whole run is drawn small with a frame round the
  part you're zoomed into (it follows the wheel); drag the frame to move along, click elsewhere to jump there. A click
  on the chart puts the white cursor there; moving the mouse still shows the data and video live, and off the chart
  they go back to the cursor. A brake zone is now picked by clicking its number; a line is highlighted from its name.
- **Playback controls** under it: rewind (2×), slow motion back (½×), play / pause, slow motion (½×) and fast forward
  (2×). The cursor, readout, Track Map and race video move with it at that speed, and the chart pages along as it
  plays. The sound plays at normal speed only.

**4.10.2**
- **SimEffects → Analysis' race videos:** a race that begins right as the last one ends (Forza's drive to the start,
  then the race itself) is recorded too. Its video started while the last one's was still being saved, so it was
  skipped as "busy" and the race itself had no video. 4.10.1's capture fix works: the drive to the start was recorded.

**4.10.1**
- **Video → Recording works while the virtual webcam shows the same monitor:** both now share one capture of it
  (Windows lets a program capture a monitor only once; the second one failed with "The parameter is incorrect"). That
  was why **SimEffects → Analysis' race videos** never started on the rig, so a race had no video to link.
- **SimEffects → Analysis → Compare:** the channel boxes (Speed, Throttle, Brake, Steering, Clutch) sit at the right
  of the Session 1 and Session 2 rows.

**4.10.0**
- **SimEffects → Analysis works in every game:** Forza Horizon 4, 5 and 6, Forza Motorsport 7 and 2023, iRacing,
  Assetto Corsa, Assetto Corsa Competizione and (new to SimEffects) Assetto Corsa EVO. Each game's tracks, laps, races
  and statistics are its own; the blocks, overlays, Racing Statistics, Best Times, Session Analysis, Compare and the
  race videos follow them all.
- **Tracks the game names:** iRacing and the Assetto Corsas say which track it is (and its layout and length), so a
  track is added as you drive it, with its name; Forza Motorsport (2023) sends its number (named the first time).
  Forza Horizon's are found as before, by where their races start.
- **Their sessions followed:** in iRacing and the Assetto Corsas a run on track (out of the pits until back in, in one
  session) is one race log; a lap is kept when the game counts it, with the game's time, if it was a whole lap from
  the line (not the out lap or the grid) and not cut (ACC and AC EVO say); a race's result when a lap ends under the
  chequered flag, with where you started and finished. Practice and qualifying laps are kept too.
- **Their cars and classes by name:** iRacing's cars and classes, the Assetto Corsas' models spelt out ("BMW M4 GT3"),
  ACC's classes (GT3, GT4, Cup…); Forza Motorsport's classes read D to X (Horizon's letters before).
- **iRacing's line:** iRacing sends no place in the world, so the Track Map and Compare's map draw its line from the
  car's speed and heading, starting again at the line each lap; its tracks sit on the Map where they are on Earth.
- **Assetto Corsa and AC EVO profiles** (SimEffects → Profiles → New); Analysis starts on in every game's profile.

**4.9.0**
- **SimEffects → Analysis → Compare's Video exports an onboard video:** an **Export** icon in its pop-out window saves
  the race video with the telemetry drawn on, lined up as it's synced: one block at the bottom in the middle (the
  Dash dial with the rpm, gear and speed, and the Inputs trace as Overlays → Inputs is set: pedals, their bars,
  speeds, wheel) and the lap and its time at the top right. H.264 MP4 with the sound; the icon stops it while it goes.

**4.8.1**
- **SimEffects → Analysis → Compare's Video plays with sound:** the race video's own sound (the recording always had
  it; 4.8.0's player showed only the picture), on the app's output (Settings → General → Audio), while it plays.

**4.8.0**
- **SimEffects → Analysis records each race on video:** a green **Video** button beside ON (the shortcut button now
  after it) records every race with Video → Recording's settings (its monitor, region or game, quality and sound; a
  region is the one picked last, not asked for), from the race clock starting to the race ending, and deletes the
  video with the race's log when the race isn't kept. Greyed out while Video → Recording is switched off.
- **Compare's Video:** Session 1's race as recorded, at the moment the mouse is at on the chart (or a zone, corner or
  move picked). It lines up by itself (the video knows when its first frame was, the log when the race started).
  Popped out, its window has the tools: play (a white line follows on the chart, a dot on the Track Map), a slider
  along the video, the race's own clock and lap time at the frame shown, the race moved earlier or later by a second,
  a tenth or a frame, **Race starts here** and **Auto** (as recorded). The video is read with Media Foundation, so AV1
  and HEVC recordings play (no sound).
- **Best Times** has a **Game** box: All games, or one game's tracks.
- Core 0.60: `Shell/ScreenRecordings` (Video → Recording's recorder offered to other modules).

**4.7.0**
- **SimEffects → Analysis, Trace and Compare are one chart:** the Trace card went into Compare. With Session 2 at
  None it's the session's trace (its brake zones shaded and numbered, a click picks one; laps' starts; what's worth a
  look marked at the top, with its tooltip; Clutch a line of its own); with a Session 2 the two runs over each other,
  as before. A brake zone, throttle move or gear change picked in Brake Point, Brake Release, Throttle, Shifting,
  Smoothness or the analysis tables shows there (Session 1 switched to the lap it's in), with a line where it is; so
  does a row of the corner table.
- **Compare's top:** This and With are **Session 1** and **Session 2**: the session box 100 px wide (its lines whole
  when it's open), the lap box a fixed width, and on the same row the channels' boxes (Speed, Throttle, Brake,
  Steering, Clutch), lined up on both rows; the "This: …" and "With: …" lines went. Session 2's boxes and Delta show
  only while there's a Session 2. Session 1 is the session analysed (the Session Analysis box follows it, and the other
  way round). The Driver box went (an export carries the name set before, else your Windows name); Import is an icon,
  Export an icon beside the session's box in Session Analysis.
- **Under the chart:** the corner table (always there, empty with nothing to compare), a place for the lap's video (to
  come) and the Track Map, a half and a quarter each; the video and the map each pop out (the icon at their top right)
  into a window of their own, moved and sized anywhere, and go back when it closes.
- **Shifting in rpm:** the axis is the car's rpm, from just under its lowest change to its maximum; each gear's window
  to shift in is a green band from its best point (a line, its rpm beside it) to just short of the limiter, a red band
  named Limiter. No share beside the title; a dot says "3→4 at 7,240 rpm · early".
- **Tips:** contact is orange for one crash (a hard hit: a wall, mostly) or less and three impacts (a car, mostly) or
  less; red for two crashes or four impacts or more.
- **Smoothness:** the chart and the friction circle as tall as the Tips beside them (the circle 25% larger, growing
  with them).
- **Layout:** Racing Statistics right of Current Location (its tiles two thirds of it, Finishes a third); the Widgets
  card just above the Map. A row of cards side by side has a blue chevron after the last one's own: it folds the whole
  row, or opens it.

**4.6.10**
- **SimEffects → Analysis → Shifting:** a new card right of Throttle (the four a quarter of the row each): every gear
  change as a dot at its rpm, a row per gear, green at the right rpm, amber early, red held on the rev limiter, with
  the car's best upshift point (from its own power curve and gear ratios) as a green band and the limiter as a red
  one; downshifts that hit the limiter in red. Beside the title, the share of upshifts at the right rpm and the time on
  the limiter; the mouse over a dot says what it was, a click zooms the trace there. Shifting tips (sitting on the
  limiter, early upshifts, over-revving downshifts, the limiter in top gear) are in Tips with the others.
- Race logs now keep the rpm, the gear and the power (races logged before show no gears).

**4.6.9**
- **SimEffects → Analysis → Compare:** the Track Map is in Compare, under the chart, right of the corners table (a
  quarter of the row), so Compare has the whole width. A scroll bar under the chart shows where the part shown is in
  the whole, its thumb shorter as the wheel zooms in; drag it to move along.

**4.6.8**
- **Widgets (every module's):** a new widget starts with **Click through** on. Its edit strip is in rows: **Background**,
  then **On top** and **Click through** (and the module's own options), then **Done** and **Delete** at the bottom right.

**4.6.7**
- **Gaming → Calibration is now part of Gaming → Devices**, and the Calibration sub-tab is gone (updating removes
  `modules\Calibration`; its settings are kept). Under a device's picture, axes and buttons is its **Calibration**:
  click an axis above to calibrate it below (its raw reading, what games get, the graph, min / centre / max with Here
  and Midpoint, Reset, Default, Original). The wizard is **Find Ranges**, in the same block: move each axis end to end
  and its range is found (an axis moving shows blue, one changed green). Nothing goes to Windows until **Apply**
  (green, beside the device's name, while there are changes); **Cancel** (red, then ✕) drops them.

**4.6.6**
- **Tools → Notepad:** paste images (a screenshot, an image copied in a browser, or image files copied in Explorer);
  they show in the note up to 640 × 480 and open full size on a double-click, go to every PC with the note, and undo,
  delete and copy work on them as on text.

**4.6.5**
- **SimEffects → Analysis → Compare:** This is a race of its own: pick any race (yours or another driver's imported
  one), then the whole race or a lap, each with its time and the fastest marked. With lists only races on the same
  track (any car, any driver). The show / hide and highlight chips are right-aligned.
- **Tips:** no more tip about throttle and brake pressed together (left-foot braking).

**4.6.4**
- **SimEffects → Overlays → Inputs:** after a pause or between races the graph starts again empty, instead of straight
  lines across the gap.
- **SimEffects → Analysis:**
  - **Current Location** is a third of the row (Widgets two thirds) and two rows: the track's name only in the box
    (*Unknown*, greyed out out of the game) with Save, Add New and Export as icons; the car's name and Name Car's icon
    under it; where the car is in small type below.
  - **Racing Statistics:** Finishes is as tall as the tiles; a race in Last races opens in Session Analysis when
    clicked.
  - The **Position** block (and overlay) is just Position and Lap: **Done** is gone.
  - **Discovered Tracks** lists the newest first.

**4.6.3**
- **SimEffects → Analysis:**
  - **Racing Statistics** (new, under Current Location and Widgets): your races as tiles (races, wins, podiums and
    top 5s with their share and a bar, average and best finish and start, places gained a race, how often you finished
    ahead of where you started), a bar per finishing place (the podium in gold, silver and bronze) and your last 15
    races' places. Races no longer has its line of numbers.
  - **Track Map** (new): a block and overlay with the track drawn from your best lap's positions on it, the line you're
    driving and your car; and a Track Map card beside Compare with the two runs' lines (this one solid, the other
    dotted) over each other, a dot on each where the mouse is on Compare's chart, a corner picked zoomed to.
  - **Compare:** speed blue, throttle green, brake red, steering white; the run compared with dotted. Each of the 8
    lines has its box to show or hide it and its name to highlight it.
  - **Current Location:** the box, Save and Export on one row; with no place from the game it says *Unknown*, greyed
    out (*No place from the game yet* is gone).
  - **Best Laps**, **All Laps** (was Laps) and **Races** a third of a row each; Best Laps, All Laps and Best Times each
    with their own Track, Car and Class, A to Z (classes fastest first).
  - **Race Analysis** is **Session Analysis**; Open folder is a folder icon. **Braking** is **Brake Point** (no
    drop-down), with **Brake Release** beside it and Throttle, three across. Smoothness and Tips under Compare; the
    Tips in a box per colour, red first, then white, then green, without the small steering corrections tip. The Map is
    just above Discovered Tracks.
  - Brake and Throttle Analysis open a row's window with a double-click (was a click), and the window has **Close**.

**4.6.2**
- **Gaming → Devices → Device Widget:** tiles fade 2.5 seconds after their last change (was 5). Each axis's tile is
  named by its axis (X Axis, Z Rotation…), not its role (Twist, Throttle…). A handbrake shows the tab's lever, small,
  always, with its % and its axis.
- Fixed: **Gaming → Calibration** found no axes on any real controller, so the Wizard said *Every axis is ignored*
  (since 3.10.2: the way it looked each axis up always failed). Axes are now found by their type, as every other module
  does.

**4.6.1**
- **SimEffects → Analysis:** Name Track is in **Current Location**'s card, a quarter of the top row, with Widgets
  beside it. The Trace, Compare's chart, **Braking** and **Throttle** (were Brake zones compared and Throttle
  applications compared), and Brake and Throttle Analysis are shorter; Smoothness takes two thirds of the row (the
  friction circle left of its chart), the Tips the rest. Discovered Tracks: pick several with Ctrl or Shift and Delete
  removes them all.
- Fixed: Laps showed open while folded (its first click did nothing).

**4.6.0**
- **Gaming → Devices → Device Widget** (the controller icon, left of Calibrate): a small widget of the device in use.
  A wheel's wheel, a stick's stick and a throttle's lever always show (a HOTAS: both; pedals and the rest: nothing
  until used); beside it, each other axis that moves gets a bar with its value and name, side by side, the buttons
  pressed show their numbers and the hat its direction, each fading out 5 seconds after it last changed.

**4.5.0**
- **Forza Analysis is now part of SimEffects → Analysis** (the Gaming → Forza Analysis tab is gone; an update removes
  it). Analysis' tab, top to bottom: Name Track and Current Location, then **Widgets**, then the race analysis (all of
  Forza Analysis' cards: scores, Trace, Compare, the zones compared, Brake and Throttle Analysis, Smoothness and Tips),
  then the Map, Best Times, Best Laps and Laps, Races and Discovered Tracks.
  - **Races only:** Analysis now logs each race itself, while the race clock runs, and keeps the log only when the race
    has a lap or its result recorded; driving around and races quit early aren't kept. Each lap and race kept knows its
    log, so the race analysis lists races by track, car and time. Overlays' Inputs overlay no longer logs sessions
    (its **Record a session log while it shows** went); older session files aren't listed, and stay in the folder.
  - **Click a lap** in Laps, a best lap in Best Laps, a race in Races or a time on a Best Times tile: its race opens in
    the race analysis, that lap in Compare's This (a race: its best lap). What's in With stays, so you change your run
    against the one you compare with. Right-click a row: **Analyse** or **Compare With**.
  - **Widgets:** the blocks are in one card that starts folded and remembers; open, they all show (no folding each).
    The **Leaderboard** block left the tab (it's still an overlay, for iRacing). **Position** is blank when you aren't
    in a race (its overlay too).
- Core 0.58: the session recorder can be started and ended by hand.

**4.4.2**
- **ForzaWheel → Hush → Apply FH5 Menu Fix** (new; Steam's Forza Horizon 5 only): FH5 has no menu bindings for a
  wheel it doesn't know, such as ForzaWheel's vJoy wheel, so the paddles didn't change tabs and the d-pad didn't move
  in menus. This adds a default profile for the vJoy wheel to the game's `media\inputmappingprofiles.zip`: in menus
  the paddles are LB / RB, the d-pad moves, and A, B, X, Y, Menu and View work; for driving, ForzaWheel's layout.
  Then pick the default profile in FH5's Settings → Controls → Wheel. A game update or Steam's Verify takes it out
  again (press it again then); the game's own file is kept beside it as `.daisysapp-backup`. The Microsoft Store /
  Game Pass copy's files can't be changed.

**4.4.1**
- **ForzaWheel → Log other input** is gone: it found what was cutting force feedback while driving, so the
  ForzaWheelInput log is no longer written.

**4.4.0**
- **Gaming → Forza Analysis:**
  - **Trace:** the red arrows at the top have a tooltip: point at one and a small bubble under it says what it is.
    Speed is drawn too (a box to hide it), and each lap's start is marked.
  - **Compare** (new): a lap (or the whole session) against another, yours or someone else's: delta, speed, throttle,
    brake and steering in lanes along the lap's distance, each one shown or hidden; either run hidden, or highlighted
    white by clicking its name or line; the lap times and the gap, a warning when it isn't the same track, and a
    corner table (where each braked, peak, entry and slowest speed, time gained or lost). **Export…** saves a lap with
    your name to send; **Import…** adds someone else's, listed and analysed like your own.
  - **Smoothness** (new, beside the Tips): every brake and throttle on and off scored over the session with running
    averages, and a friction circle; Brake, Throttle, On and Off to show or hide.
  - **Tips:** impacts and crashes (from the telemetry, as the shaker feels them), in red when there are too many; each
    tip says about how much time it would save a lap (contact measured against your clean laps), the most first.
  - **Brake Analysis** and **Throttle Analysis** (were Brake zones and Throttle), side by side, without At, Apply,
    Coast and Notes (AppScore and ResScore); a click on a row opens a window with its graph, numbers and notes.
  - The explanations are gone from the page.
- **SimEffects → Input Overlay:** the session log now keeps the game's telemetry (speed, g, laps, distance, place,
  suspension) and the car, for Forza Analysis. Sessions from before have none, so those parts stay empty for them.

**4.3.3**
- **Support → Network Tools → Network Scan** is laid out as HA: the groups pack into one grid with little free space,
  each taking as many cells as it has devices and going on at the start of the next row; the tiles stretch to fill
  each row as the window is resized; a group's title has coloured counts (answering, not answering) and drags it to
  another group's place (the order is kept). Settings → Support → Network Tools → **Network Scan: Display Grid Size**
  (columns, rows), as HA's.

**4.3.2**
- **ForzaWheel → Log other input** (in the Hush card, on by default): while the emulator runs, everything else
  that could reach the game goes to the ForzaWheelInput log: keys and media keys (Play/Pause, volume…) with the device
  that sent them or "sent by a program", mouse buttons and moves, other controllers' buttons, hats and axes, Xbox pads,
  devices coming and going, the window in front, and the game's force-feedback commands (effects, gain, forces back
  after a gap). To find what cuts force feedback while driving.

**4.3.1**
- **Crashes when a controller is switched off:** the app froze and closed (the rig's crashes since 0.6.3). The cause is
  a bug in Windows' DirectInput: when a device goes, it tidies its device list starting one slot past the list's end and
  can wipe memory that isn't its own. The app now mends that code in its own copy of DirectInput at start (only where
  the code is exactly the known one; the log says "DirectInput fix … patched").

**4.3.0**
- **Support → Network Tools → Network Scan:** a device's window shows what **Zabbix** and **Home Assistant** know of it,
  each in a column beside the scan's, when it's there: matched by address or name in Zabbix (status, interfaces,
  groups, CPU, memory, uptime and its problems), by MAC, its own page's address, an entity naming its address or MAC,
  or name in Home Assistant (area, maker, model, version, MAC and its entities' values). **Open in Zabbix** shows the
  host's page; **Open in Home Assistant** opens the device's window. Where it isn't known, the window says so.

**4.2.4**
- **Gaming → Devices:** a controller coming or going (an Xbox pad) no longer flags every device after it in
  DirectInput's list: the order is compared among the devices that are there, as it was. **Alert on Change** in a
  device's details: off, it has no alerts of its own (missing, new, moved) and doesn't count in the others' order; the
  others still warn if their numbers change.

**4.2.3**
- **SimEffects → Overlays → Inputs:** the trace's faster part starts halfway across (three quarters before), so the
  width holds 45% more than History (20% before).

**4.2.2**
- **Network Scan:** a click on a device opens a small window with its details (kind, address, names, model, MAC,
  ping, services, open ports and why), as Port Scan does; a port in it is looked at closer on a click, **Scan Host**
  opens the device in Host Scan, and Open in Browser shows its web page when it has one.

**4.2.1**
- **Device Scan is now Network Scan**, with an **Alexa** group: Echo devices are told apart (Amazon's, ports 55442 and
  55443 open, which Host Scan took for a Yeelight; `amazon-…` names). Fire TVs stay in TV & Media, Fire tablets in
  Phones & Tablets.
- Phones and tablets asleep are found: addresses that don't answer are looked up in the network's DNS, and a name there
  (`Pixel6a`, `Galaxy-Tab-S7-FE-5G`) is shown dimmed as "not answering". Names from DNS lose their domain, a tile's
  tooltip lists its other names, and the search looks in them (a Galaxy Tab calling itself `Android-2`).
- **Host Scan** too: Alexa devices, `…Tablet`/Galaxy Tab names make a tablet rather than a phone, Tapo camera names.

**4.2.0**
- **Support → Network Tools → Device Scan** (new): every device on a subnet (this PC's by default, or one you type, up
  to /20), found by ARP and ping (so ones that ignore pings are found too) and asked what it is the quick ways Host Scan
  asks (names, mDNS, UPnP, telling ports, its maker), then grouped: Network, Computers, Phones & Tablets, TV & Media,
  Smart Home, Cameras, Printers, Servers & Storage, Unknown. A search box finds a device by name, address, MAC, maker,
  model or kind; a click on one opens it in Host Scan with a full scan. The last scan is kept and shown next time.
- **Host Scan** tells more devices apart: their names count (`LGwebOSTV`, `YOGA7X`, `ESP_…`, Tapo models, `pi.hole`),
  more smart-home makers (Bouffalo, Resideo, Sleep Number, TP-Link's smart plugs), a router maker's device with no admin
  page isn't a router, and DNS on a device that isn't your router makes it a server.

**4.1.0**
- **Support → Process Analyzer** (new): every running program (its processes together) checked against a database of
  known programs, with suggestions for the ones that are risky, likely unnecessary or busier than they should be. The
  database starts with about 270 programs (Windows' own, Defender, drivers' helpers, browsers, launchers, remote-control
  tools, adware and miners); one it doesn't know is classified from its file (signature, maker, where it runs from)
  and stored. Findings: a Windows program running from the wrong folder, another publisher's signature, no signature,
  a temporary folder, a renamed risky program, VirusTotal's verdict (with your free API key: only the hash is sent).
  Click a program for its details (what it is, findings, use now, network ports, file, signature, command line, what
  starts it) and its history from Hardware → Performance's log, with a graph; **Edit** classifies it yourself, **Fine
  Here** hides its suggestions, **End** ends it. **Export…** and **Import…** merge databases between PCs, and with
  Daisy's Server set up it keeps the server's master database (once the server has its `processes` module). While the
  tab isn't showing it looks every 5 minutes and notifies about a risky program.

**4.0.0**
- **Less work in the background, one copy of the shared code** (the 2026-11-03 audit of every module but AI; what
  each item was is in `docs/AUDIT-2026-11-03.md`). Nothing should look different; it does the same with less.
- **Games starting and ending:** one look at the running programs for every module, told only when a program starts
  or ends (Button2Key, Button2Key Remote, ForzaWheel, SimEffects' Auto Start, Mini Mirror and the Resizer each had a
  timer of their own). A game added to a list is seen at once. "On when the game starts, off only if the game switched
  it on" is one piece of code (Button2Key keeps its own choice: the game ending switches it off however it was on).
- **Devices plugged in and out:** one notice from Windows for the whole app. Every module's controller list is made
  again a moment after a controller comes or goes (before, only Gaming → Devices did, and the rest waited for
  Refresh). Core's controller shortcuts look again then (a lost controller was asked every 3 s), USB Monitor's safety
  check is every 5 minutes (was 30 s), and an Arduino's port is tried as soon as a COM port arrives (then every 15 s,
  was every 3 s).
- **SimEffects:** the Overlays (Inputs and the Dash) draw only while a game is sending and not paused, and only when
  there's a new reading (they redrew at the monitor's rate, 144–240 times a second, with no game too). The Shaker's
  device volumes are sent as they change, with nothing checked every 100 ms.
- **Video:** the overlay's and recording's ticks stop while nothing needs them (the frame counter off, the overlay
  hidden, the tab elsewhere, nothing recording); the game in front's program isn't opened again each second.
- **Hardware → Performance** sleeps until its next sample (it woke four times a second); its Processes page and
  Support's ping log share the app's process list and day files.
- **Button2Key:** its 4 ms loop no longer sorts the profile's inputs on every pass.
- **Shared code (Core 0.55):** Windows' calls, the 1 ms timer, "once it's quiet" timers and delayed saves, timers that
  run only while a view shows, colours, pens and fonts made once, opening files and copying (which now tries again
  when another program has the clipboard), the game list editor, files a day, web requests (one connection pool),
  Core Audio's devices, a device's volume, the joystick API and Button2Key Remote's frames: each written once, used by
  every module that had its own copy.
- **Settings files** are written whole or not at all (a crash or a full disk mid-save leaves the old file).

**3.38.0**
- **Video → Resizer: Desktop Layouts.** A profile's **Source** can be **Desktop Layout** instead of a program: it takes
  a snapshot of every open window's place (size, position, maximized or minimized), and applying it (its shortcut, a
  group, the tray, a script) puts each of those windows back, as after switching displays off and on. Windows opened
  since are left where they are, and ones that have closed are skipped. **Take snapshot** in its editor takes it again.

**3.37.16**
- **Shortcuts:** every module's shortcut button is the same joystick button (in the accent colour while it's set, its
  tooltip naming it) opening the same shortcut window: Button2Key, ForzaWheel, Button2Key Remote, Tools → Screen,
  AI's Hold to talk, HA's things, Video → Recording's shortcuts, and SimEffects' Profiles, Shaker (on / off and each
  volume), Arduino, AmbiLight, Overlays (and the Dash's and blocks') and Analysis (whose button had lost its icon).
- **Video → Resizer:** a profile's and a group's shortcut is the joystick button on its row (and in its editor once it's
  saved) instead of a box of its own; shown by the controller's name, and a controller button pressed matches the
  profiles and groups on it by its controller.
- **Audio → Volume:** a device's or app's shortcuts are the joystick button on its row (was a click on its name).
- Shortcuts are shown by the controller's name in Shaker's, HA's and Volume's tooltips, Recording's overlay hint and
  Cameras off, and the camera layout (whose cameras sharing a button now match by the controller); Settings → Video
  → Recording's own "already used" line is gone (each box says it); Mini Mirror's region keys (Esc, Enter, R, C, Tab)
  go through Core's key registration.

**3.37.15**
- **Shortcuts:** a controller button is kept by its controller (its DirectInput instance) instead of its number
  ("Controller 2 Button 5"), so it stays with that wheel or button box when Windows numbers them differently; it's
  shown by the controller's name ("MOZA R12 Button 5"). One set before is moved onto the controller that has its
  number the first time that one is plugged in.
- **Video → Mini Mirror:** a mirror's and a group's show / hide shortcut is the standard joystick button (beside
  Re-select region, and beside Show all), opening the same shortcut window as everywhere, instead of a box of its own;
  Settings → Video → Mini Mirror's New mirror shortcut says when it's taken or shared, as the others do.

**3.37.14**
- **Shortcuts:** a button or key that's already bound lists the others under **Also:** a row each, in proper case,
  the action left out when it's the same.

**3.37.13**
- **Support → Network Tools → Events:** **Last Week** and **Last Month** beside Last 24 Hours, counted the same way;
  each shows once the events go back further than a day (the week) or a week (the month).

**3.37.12**
- **AI:** **Ctrl+Shift+1** … **9** shows that session tab (the second with Ctrl+Shift+2). Pause and Stop are icons,
  side by side, with a **Compact** button under them (`/compact`).

**3.37.11**
- **AI:** the box you write in has undo and redo: **Ctrl+Z**, **Ctrl+Y** (or Ctrl+Shift+Z) and its right-click menu,
  with images in it too (undo was off while it held one); after sending, Ctrl+Z brings the message back.

**3.37.10**
- **Video → Recording**: recording a **region** (Record, or its shortcut) asks for the region every time, instead of
  recording the last one; Esc cancels.

**3.37.9**
- **AI:** a conversation carried on after it was compacted starts with one line, *✂ Carried on from an earlier
  conversation ▸*, instead of the whole summary; click it to read the summary.

**3.37.8**
- **AI:** "Compacting the conversation" counts up (*Compacting the conversation 1:03*) until it's compacted, in the
  chat and the dashboard.

**3.37.7**
- **AI → Conversation Mode:** the line saying what the session is doing is one line, ending in … when it's longer
  (the whole of it in its tooltip); a command run without a description says only *Bash* (or *PowerShell*).

**3.37.6**
- **AI → Conversation Mode:** the line saying what the session is doing starts at the left edge, as the replies do.

**3.37.5**
- **AI → Conversation Mode:** while a session works, a line under the conversation says what it's doing now (the
  command it's running and what for, the file it's reading…), changing with each step in the step's colour; it goes
  once the turn is done and the reply is in.

**3.37.4**
- **Gaming → Binder** is now an app of its own, **SimEffects Binder** (its own installer, updates and repository:
  [rosscarlson/Binder](https://github.com/rosscarlson/Binder)), and is no longer in Daisy's App: updating removes
  `modules\Binder`. Its first start copies what Binder had set up here (`Binder.json` and its Binder Sheets, Titles and
  Templates folders); they stay in `%APPDATA%\DaisysApp` until you delete them.

**3.37.3**
- **Gaming → Devices → Apply Order → Force:** ticked, the programs that keep a device from being switched off are
  closed (Windows' own and Daisy's App never are) and it's tried again; the note then says what was closed, to start
  again if you need it.

**3.37.2**
- **Gaming → Devices → Apply Order:** before switching devices off, the whole app lets go of every controller
  (Button2Key, ForzaWheel, the overlays, Binder, controller shortcuts), since Windows won't switch off a device a
  program has open; all of them are checked before any is switched off, so a refusal doesn't shuffle the others; and
  a refusal names the device and the program that has it open (the details go in the Devices log).

**3.37.1**
- **Tools → Screen → Always on top** (off to start with): switched on, every window's title bar menu (right-click its
  title bar, or Alt+Space) has **Always on top**, ticked while the window is; pick it to keep the window above the
  others, and again to let it go. Its joystick sets a shortcut that does the same for the window in front, for programs
  with a title bar menu of their own (Chrome, Edge).

**3.37.0**
- **Video → Recording**: the Record card's buttons are short, each with an icon: **Record** (Stop while recording),
  **Browse**, **Camera**, **Webcam** (start; stop while it runs) and **Mute**.
- **Video → Recording → shortcuts** (the keyboard button): now the app's standard shortcuts window, with a shortcut
  each to start / stop recording the **monitor**, the **region** or the **game or program**, besides the webcam's start /
  stop, mute and cameras off.
- **Video → Recording**: a recording of a **region** opens its folder when it's saved, with the file picked.

**3.36.13**
- **Gaming → ForzaWheel → Force Feedback** (was "Force feedback"): **Test FFB**, while the emulator runs: a pull left, a
  pull right, then a shake, sent to the vJoy device as the game sends them, so they come back through vJoy to your wheel;
  it says whether they did.

**3.36.12**
- **AI → Hold to talk**: the 🎤 did nothing but say it couldn't listen, in every copy since it came (the app loaded the
  speech library's stub for other systems). Now hold it and talk: it records until you let go, and what you said is sent
  as if you'd typed it. **Hold to talk** in Settings → AI (and Settings → Shortcuts) sets a key or controller button for
  it, from any program: it goes to the session showing in the AI tab. Talking stops anything being said.
- **AI → Talkativeness** (Settings → AI): how a message you spoke is answered: **Brief** (one short sentence, unless you
  ask for more) or **Standard** (as long as it needs, in plain speech). Either way the reply is read out when the turn
  is done, with any AI, and on the PC you spoke at for a session on another PC.
- **Shortcuts**: a module can now know when its key or controller button is let go.
- **Audio**: opening a microphone (in any program) no longer makes the app list every sound device again, which held up
  the window for a second or more several times over with Voicemeeter.
- **AI → Narrator's voice on any PC**: Settings → AI has **Install Narrator's Voices** under Voice while Narrator's voice
  can't be used on the PC: it downloads NaturalVoiceSAPIAdapter from GitHub, checks the file, asks Windows for
  administrator rights and registers it; the app then speaks in Narrator's voice. If Narrator has no natural voice
  picked yet, it opens Narrator's settings.

**3.36.11**
- **AI → Auto-Compact**: 🗜 now compacts only after a request that published to GitHub (a push, a release, a pull
  request), not after every reply: talking something over leaves the conversation as it is.

**3.36.10**
- **Gaming → Binder: Apply**: changes are no longer written to the game's files as they're made: a **Status** block
  under Devices says how many changes aren't applied yet, with **Apply** (writes them) and **Discard** (back to what the
  game's files have). A title left with changes keeps them (marked **Not applied** in Titles) until applied or
  discarded. Templates are still saved as they change.
- **Binder: Devices in your order**: drag a device up or down to put them in the order you want, and tick or untick it
  to use it; the ones ticked are numbered in that order on the right, as the game numbers them (Fate of the Galaxy: its
  Joystick 0–3, the first four ticked; Star Citizen: js1, js2…). Written on Apply. A device that's off can't be bound,
  and what's bound to it shows dimmed. Assetto Corsa and Elite Dangerous number or name devices themselves: shown as before.
- **Binder: All** shows every binding, a heading per group, instead of jumping back to the first group.

**3.36.9**
- **AI: Narrator's natural voices**: with [NaturalVoiceSAPIAdapter](https://github.com/gexgd0419/NaturalVoiceSAPIAdapter)
  registered on the PC (not included; Windows doesn't open these voices to other programs), Settings → AI → Voice lists
  them, running on the PC. **Narrator's voice** (in place of Windows' default where it can be used) follows the voice
  Narrator is set to, and the app moves to it once, the first time something is spoken (Off stays off; a voice picked
  after that stays). The adapter's cloud voices aren't listed.

**3.36.8**
- **Gaming → Binder: importing a game's own bindings**: adding a title, pick where it's installed and Binder looks for
  the file the game keeps its bindings in (a few folders down: D:\RSI finds Star Citizen's); **Import its bindings** is
  ticked when it's found, and an **Import** button reads them again later. For now **Assetto Corsa Competizione**
  (controls.json: wheel, pedals, buttons and hats) and **Star Citizen** (actionmaps.xml); the game's actions Binder
  doesn't list come in under **From the game**.
- **Binder: Save as Template**: a title's bindings into your template for its kind (driving or flight), instead of going
  through the wizard. Going through the wizard again starts from what the template had (shown under each action, and
  what Reset goes back to); one cleared stays cleared.
- **Binder: seeing it work as you bind**: while a slot waits, what's pressed or moved is shown beside Cancel (the
  axis moving most with a bar), and a bound key, button or hat lights up green while it's held.

**3.36.7**
- **Gaming → Devices**: dragging a device no longer fails with "Object reference not set to an instance of an object".

**3.36.6**
- **Gaming → Binder: Template Wizard** (the wand on the Devices block, left of Refresh): set up your bindings once for a
  kind of game, **Driving** or **Flight**, a section at a time (Flight: the main axes, the six thruster directions, the
  common buttons, then targeting, weapons, power, views…; Driving: wheel and pedals, shifting, common buttons, then car
  aids, pit and race, views), two bindings each, the usual keys filled in. It's saved as you go, can be renamed and
  reopened where you left it, and is offered first when adding a title or copying into one: the report then lists
  what the game has that your template doesn't, and what your template has that the game doesn't. More kinds (a
  shooter) are a JSON file.
- **Binder: 14 more titles**: Star Citizen, Aces of Thunder, G-Rebels, Microsoft Flight Simulator 2024, Star Wars:
  Squadrons, War Thunder, iRacing, Forza Horizon 4, 5 and 6, Assetto Corsa Competizione, RaceRoom, rFactor 2 and
  Project CARS 2 and 3, with their actions and the defaults that could be checked. Their own files aren't written
  (Xbox's cloud, binary, or not yet known): Binder keeps their bindings, with **Copy List** to set them in the game.

**3.36.5**
- **Gaming → Devices**: change the numbers by dragging a device up or down the list (instead of 3.36.2's menu on the
  number); Apply Order then does it, as before. Devices now comes after **Binder** on the Gaming tab.

**3.36.4**
- **AI**: with the voice on, sessions say as little as they can: a few words, never more than one short
  sentence; the details stay in the written reply.

**3.36.3**
- **AI**: **Auto-Compact**, a 🗜 button by Search: when a session has finished what you asked (its reply and session
  notes too), it compacts the conversation by itself. All you see is one line, "Compacting the conversation…", which
  says when it's done. Kept between runs; for this PC's sessions.
- **AI**: the buttons by the tabs are now 💬 Conversation Mode, 🔊 voice, 🗜 Auto-Compact, then Search.
- **Support → Network Tools → Traceroute**: hops that don't answer no longer fill the table. A run of them is one
  row, "Hiding 25 Lines", with the hops it stands for in the # column (6–30).

**3.36.2**
- **Gaming → Devices**: change the joystick numbers. Click a device's number and pick another: it swaps with the device
  on it. **Apply Order** does it: DirectInput is asked, and if the numbers don't change the devices that have to move
  are switched off and on in order, as administrator (Windows asks; they drop out for a few seconds). The numbers are
  read back, and only if they're right is that the new normal. Tried with pretend devices only so far.

**3.36.1**
- **Binder** moves from SimEffects to the **Gaming** tab, a module of its own (after Devices): Gaming → Binder. Its
  titles, settings and what it writes are as they were; it can be switched off on its own in Settings → General →
  Modules, and the wrapper offers it by itself. Its log is now `Binder-<date>.log`.

**3.36.0**
- **SimEffects → Binder** (new, from FotG Controls): a game's key, mouse and controller bindings set up outside the
  game, for any game a JSON file describes; **Fate of the Galaxy**, **Elite Dangerous** and **Assetto Corsa** so far.
  On the left the **Titles** you've set up (**Add**: the game, its folder, found by itself where it can, with a ✓ per
  file it needs, and whose bindings to start from), the picked one's details (its folder, what was found, Fate of the
  Galaxy's preset and Use Mouse, **Copy from** another title, **Reset All**, **Remove**), and its **Devices** as the
  game sees them (a green dot on input; Fate of the Galaxy's Joystick 0–3, Elite's name for it, Assetto Corsa's JOY).
  On the right an **example device** for the game's kind, a wheel, pedals, handbrake and shifter or a stick, yaw,
  throttle, strafe and fire buttons, with a cap for every other button bound, all moving and lighting with what's
  bound; and the **Bindings** by group, each with the game's default under its name (the keyboard keys to bind by),
  its slots, Invert and back to the default: click a slot and press a key, mouse button, controller button or hat, or
  move an axis. What the game can't take says why. **Changed** and **Conflicts** filters (Elite's ship, SRV, on foot
  and the rest count apart), and search. Bindings are written into the game's own files a moment after a change (only
  what changed; a copy of the file kept the first time). **Copy from** gives each action the other game's binding for
  the same thing (by its role: pitch, fire, gear up…), keeps the game's own keys in the slots left, and lists what
  couldn't come over and why, the axes to check, and what has nothing like it here. A new game is a JSON file
  (`Binder\Titles`, or your own in `%APPDATA%\DaisysApp\Binder Titles`); see SimEffects/Binder/README.md.

**3.35.3**
- **AI**: **Conversation Mode**, a 💬 button left of Search: the feed shows only your messages and the replies, so
  what's said to you is easy to find; thinking, tool cards, the session notes' line and the turn lines go, and come
  back with the button. Errors, Claude's questions and anything asking your permission stay. It's for every tab, and
  kept. The dashboard doesn't change.
- **AI**: a session now says a few words of its own out loud before it takes over the PC you're at, and again when
  you can have it back (from each session's next start). A 🔊 button right of Search mutes the voice completely: what's
  being said stops, and nothing more is spoken on this PC until it's on again.

**3.35.2**
- **Gaming → Devices**: the axis bars go the way the picture does, so a throttle forward or a stick pushed away is a
  full bar (they were the raw reading: a Warthog's Z and Z Rotation, a stick's Y and throttle looked backwards). Invert
  now flips the bar too; it only flipped the picture. It's all only how the tab shows a device: games and Windows see
  no change. New **Calibrate** button at the top right: that device in Gaming → Calibration.

**3.35.1**
- **Gaming → Devices**: the pictures go the right way: a pedal rises from the bottom as it's pressed, and a throttle
  lever is at the top at full throttle (with its percentage). Only the pictures changed; nothing needs Invert.

**3.35.0**
- **Gaming → Devices** (new): a much better joy.cpl. Every game controller Windows lists, vJoy's too, each in a block
  with its joystick number (blue for the first four), a green dot while it has input, a name of your own, and details
  that open with the arrow: its type (detected, or pick one), DirectInput order, VID:PID, axes, buttons, hats. Pick one
  to see it live: pedals as pedals, a wheel as a wheel, a stick, throttle, yoke, shifters, handbrake, an Xbox controller
  or a button box, with each axis's role and Invert, and its buttons. The picture makes a widget, and a gear opens
  Windows' Properties page for the device. The order that's normal is remembered: when a number or the order changes
  it stays in alert, on the tab and in the title bar, until **Set as Normal**, even if the order goes back; a device
  missing or new shows amber until that's over. Checked at the start and when a device comes or goes, tab open or not.
- **SimEffects → Overlays**: an overlay's own trash can (the Dash's, say) deletes it, as the one on the tab does; it
  only unticked it, and one being edited stays open, so nothing seemed to happen.

**3.34.1**
- **Gaming → Button2Key**: a controller the Windows joystick API leaves out (it gives out 16 slots, and some
  controllers never get one, as a HOTAS Warthog's throttle beside its stick) can now be added and assigned: the list
  is Core's DirectInput list of what's plugged in, the one every module uses, and such a controller is read through
  DirectInput. Controllers the joystick API does list keep their numbers, so profiles and JoyToKey imports are
  unchanged.

**3.34.0**
- **Support → Ping: Trace when down** (in the gear): a target that stops answering is traced in Traceroute at once, to
  see where the way to it dies (in the background if a trace is running there); Events adds a Diagnosis with the hop
  where it stopped.
- **Support → Traceroute: Past**: every trace, by hand or by Trace when down, is logged (`logs\network\traces.jsonl`,
  kept as long as Ping's logs) and shown again in the table and on the map when picked. One trace code for both. A
  trace that never gets there ends one hop past the last that answered and names it.
- **Support → Events: Over Time**: a chart beside the list, of the events by minute, 10 minutes, hour or day, or by hour
  of the day or day of the week; problems in red; point at a bar for its numbers.
- **SimEffects → Analysis**: comes with every FH5 and FH6 track (the user's mapping), added once to your tracks.
- **Hardware → Performance → Processes**: right-click → **Restart on GPU *n* (*name*)**, the GPU it isn't on; Windows'
  per-program GPU choice is set, then Kill and restart now? (No: next time it starts). Kept by the program's name, so
  a program updating into a new folder (Discord) stays on it; **Stop keeping it on…** undoes it.

**3.33.0**
- **SimEffects: Overlays** (the Input Overlay renamed). A list of overlays at the left, made with **New ▾**, placed
  with **Edit**, shown or hidden by their tick, deleted with the trash can; the one picked's settings at the right.
  The kinds: **Inputs** (the pedals and wheel, as before), the new **Dash**, and Analysis' blocks (Tires, Performance,
  Timing, Position, Leaderboard), whose widgets move here from the Analysis tab, with their rows, title, background
  and shortcut. They show while Overlays is on and the profile plays. Analysis widgets that were open come along, and
  Overlays is switched on in the profiles Analysis was on in.
- **SimEffects → Overlays: Dash.** After Forza Horizon's: a round tach lit up to the needle (red past the redline),
  the gear large in the middle (flashing red at the shift point), the speed, and TCS and ABS lights.
- **Support → Network Tools → Events: Report.** A page to read or print (it opens in your browser) for the last 24
  hours, 7 days or 30 days: how long the connection was down and how much it was up, each outage with what the
  Diagnosis said, the Wi-Fi, adapter and speed test problems, the changes, and each day.
- **AI: Responded in.** A turn answering your request ends with "Responded in 2:17": the time from sending it to the
  answer.

**3.32.0**
- **Widgets: Background, not opacity.** Every widget's slider (Hardware → Performance, Zabbix, Support's Ping and
  Speed Test, the Shaker's meters, Analysis, the Input Overlay, Button2Key Remote's pop-outs) now sets how see-through
  its background is, from solid down to none; the graph, numbers and buttons stay solid (with a shadow when the
  background is faint).
- **Widgets: Click through.** A new box in every widget's strip: clicks go to whatever is under the widget. Hold
  Ctrl+Shift to right-click it and edit it again.
- **Widgets: check boxes.** Clicking a check box's box in a widget's strip ticks it (before, only its words did; the
  box dragged the widget).
- **SimEffects: default profiles.** A new install starts with the rig's four profiles (Forza Horizon, Forza Motorsport,
  iRacing, Assetto Corsa Competizione), with their ports, programs, Auto Start, every tool's settings and the Shaker's
  tuned effects. Those effects are also each game's defaults for a new profile and Reset Effects.
- **A green logo.** The app's icon has a green background (the tray's stays blue when nothing is running).
- **Support → Network Tools → Events: Export, seconds and a Diagnosis.** Times show seconds. **Export…** saves every
  event as text, with the Ping targets and the adapter, to read or give to an AI. When Ping targets go down, a
  **Diagnosis** says what it means: the router down too (your link or the router), only the internet (the router
  answers, nothing past it does), or only some servers; and how long it lasted.

**3.31.1**
- **SimEffects → Analysis: a tidier tab.** The five blocks are on one row, and the Widgets card is gone (right-click a
  widget to manage it). Best Times has a search box that filters by track or car as you type. Best Laps has a Date
  column, its filters are on one row and grow with the window, and its table ends level with Laps.
- **Name Track:** every button puts you back in the name box, ready for the next name.
- **Overlapping tracks:** where two tracks' starts are both in range, a race goes to the nearest one, and a track added
  with Add New is no longer folded into the older track next to it.

**3.31.0**
- **SimEffects → Analysis: a Map.** A new card shows the game's tracks as dots where their races start, coloured by
  type (road, dirt, cross country, street, specials). Load an image of the game's map with **Map image…**, then line
  it up: pick a track, **Place on map**, click where it starts on the image; two tracks far apart are enough (more make
  it truer). Without an image the dots are on a plain ground. Zoom with the wheel, drag to pan, **Fit** for the whole
  map. Beside it: the game, a **Search** (Enter jumps to the first match), **Type** and **Form** (circuit or sprint)
  filters, **Raced only**, **Names**. Click a dot or a name and its best laps (by car and class), races and laps show
  under the map; its type can be set by hand. Your car is a white dot while the game sends.

**3.30.3**
- **SimEffects → Analysis: races are kept again** (none was, in FH5 or FH6). After the finish Forza sends a few frames
  with the race's clock but the distance back near 0, so each finished race looked undriven and was dropped. A finish is
  now judged on the furthest the car got, and a circuit whose lap count goes up at the line (FH5) finishes there. The
  log says why a race wasn't kept.

**3.30.2**
- **SimEffects → Analysis: a track's start is found within 500 m, and you can set it.** A race starting within 750 m
  of a track's start was on it, so standing at one event another 700 m away could be picked. It's now 500 m, set in
  Settings → SimEffects → Analysis → Tracks → **Start radius (m)** (50 to 2000); the same goes for places tagged with
  Name Track.
- **Best laps and Laps side by side** on the Analysis tab.
- **The Vehicle and Laps blocks are gone**, with their widgets (Timing, Position and Current Location show what they
  did). **Name Car** is now in the Name Track card.

**3.30.1**
- **AI: tables in replies show.** A reply's Markdown table was a blank block: its text was drawn in no colour
  when Settings → AI's Code text colour was left on Theme. Tables are now real tables (header bold, a line between
  rows, each column as wide as its text), and code blocks show their text with Code text on Theme.

**3.30.0**
- **Less code in the modules.** Code that several modules each had their own copy of is now in one place, so a fix
  reaches all of them and each module holds only what's its own. Nothing is meant to look or work differently, apart
  from sizes below.
  - **View pieces:** cards, headers, icon buttons, tables, drop-downs, the dialogs and the rest, copied in five `Ui`
    classes and about twenty views, are Core's `Shared/Ui`. What's left in a module is its own (`SimUi`, `NetUi`, `HaUi`,
    `ZabbixUi`).
  - **Sizes:** one way of showing a file size (Core's `Shared/Sizes`): Settings → General → Storage, Support →
    Connection, the AI's remote traffic, the wrapper's module list and the overlay's recording size now read as Explorer
    does ("1.46 GB").
  - **Zabbix and HA:** the grid of groups with its dragging (`Shared/GroupGrid`) and the connection form
    (`Shared/ConnectionForm`) are one piece of code each.
  - **No more files compiled into two modules:** the Gaming tab's description is in Core; Button2Key's actions, keys and
    profiles, used by Button2Key Remote, and ForzaWheel's controls, used by SimEffects, are in `DaisysApp.Controllers`;
    the session log, used by SimEffects and Forza Analysis, and Tools' pieces, used by Support, are in Core. Button2Key
    Remote now brings the controllers library with it.
  - **Windows:** Video's two sets of window code and pixel rectangles, and Performance's Switch to and Properties, are
    Core's `Shared/Win32`.

**3.29.0**
- **AI: Gemini on your Google AI plan.** A tab can now run on Google's Antigravity CLI (`agy`), signed in with your
  Google account, so it uses your Google AI Pro or Ultra plan instead of API credits (Google's Gemini CLI stopped
  serving those plans in June). Providers → **Add… → Google Antigravity (your Google AI plan)**: **Install** (Google's
  installer), **Sign in**, **Fetch models**, **Test**; then pick **Local: Gemini** under Host. It's drawn as Claude Code
  is: its tools as Read, Write, Edit and PowerShell cards, the files changed, a 1M context ring. It can't ask before a
  tool, so commands are refused unless Permissions is **Don't ask** (the tab says so); Plan, Accept edits and Auto are
  agy's own modes. Changing permissions or the model, or Stop, restarts it on the same conversation.

**3.28.2**
- **SimEffects → Analysis: Leaderboard** (iRacing). A new block and widget: the cars around you in the race, yours in
  the middle, each with its place, number, driver and its gap to the car directly ahead of it, so you see how close
  the cars ahead and behind you are to each other as well as to you. Live during a race (the order from where each
  car is on track); before the start and in practice or qualifying, iRacing's places with the gaps between best laps.
  How many cars it shows: Settings → SimEffects → Analysis → Leaderboard → Cars (10 at first). Forza sends only your
  own place, so in Forza it says "No field from this game". Turn Analysis on in the iRacing profile to use it.

**3.28.1**
- **SimEffects → Analysis: Races.** Each race you finish is kept with the place you started in and finished in (of how
  many cars), how many places you gained or lost, its laps and its time, in a new **Races** card (above Laps; columns
  sort with a click). Above the table: wins, podiums, the average and best finish, the average start and the places
  gained a race. (Forza sends only your own car's position, so a leaderboard of the other cars and the gaps between
  them can't be made from its data.)

**3.28.0**
- **SimEffects → Analysis: Name Track and Current Location** (top of the tab). Current Location shows the track
  you're at in large type (your race's, or the one starting nearest), or Unknown, with where you are under it. At a
  known track Name Track has its name ready: type over it and **Save** to rename it; elsewhere Save tags the place as a
  new track, and **Add New** tags another one beside a known one. **Export** moved here.
- **Every card folds** (the chevron at its top right), and stays as you left it. The Widgets card is at the bottom.
- **Best Times** ("Tracks" before) shows only the classes you've raced on each track (Overall alone when none), and
  the tiles of a row are as tall as the tallest.
- **Discovered Tracks** ("Track names" before) is a table: click a header to sort (Name, Game, Laps, Lap, Location,
  Nearest, Found); Game's funnel filters to one game; Nearest names the track that starts closest and how far, so
  sorting by it brings the ones near each other together. Rename in the Name column; Delete removes the row picked.
- **A circuit's last lap is recorded** when the race clock goes straight to 0 at the line, stops, or the last lap time
  comes without the lap number moving on (a 3-lap race recorded only 2 laps).
- **Units moved to the Profiles tab:** the Profile card has a **Units** part (System: Imperial / Metric, and
  Temperature: °F / °C; also in Settings) above **Processes** ("Programs" before), with more room between the parts.
- **SimEffects → Shaker:** an effect's **Test** plays even when Master (or the effect) is muted, as a device's Test
  does; before, its meter moved but nothing played. An effect that's off on every device in Plays On says so.

**3.27.1**
- **SimEffects → Analysis: New track** (top of the tab) now shows where you are as you drive (and the nearest track,
  how far away); type a name and **Save** to tag the place as a track whenever you like: it says it's saved and the
  box empties for the next. It no longer goes through every unnamed track (a new track found by a race is named in
  Track names; a notification says so). The **Name** button is gone (this box does it).
- **Tracks are found 750 m around their start** (150 m before; a tagged place: 300 m), since an event's marker, its
  grid and its start line can be hundreds of metres apart. A tagged place whose race turns out to be a track already
  known gives it its name.
- **Sprints show how much is done:** Laps' Pos - Done ("3 - 45%") and a Done beside Position, once the sprint's length
  is known (from its first finish; Forza sends no progress). The lap shows only in a race with laps, as "2 / 3".
- **A shortcut for each widget** (the joystick beside each block's pop-out, also in Settings → Shortcuts): shows its
  widget where it was, or closes it.

**3.27.0**
- **Tools → Screen** (a new sub-tab): **Spacebar Drag**, as some X window managers on Linux did: hold the spacebar
  and click anywhere on a window to drag it as if by its title bar (maximized ones too). On / Off (off to start
  with) and a joystick beside it for a shortcut that switches it from anywhere (Settings → Shortcuts too). While it's
  on, a space is typed when the spacebar is let go; switch it off for games.

**3.26.8**
- **Settings → General → Audio** (right of Daisy's Server): the app's own **Output** and **Input** devices, Windows'
  default unless you pick one. The AI's voice and question sound play on the output; the AI's 🎤 and Video's
  recording microphone use the input. The Audio tools that drive Voicemeeter, the shaker and the sound relay keep
  their own devices. For module makers: Core 0.51's `Shared/Audio/AppAudio`.

**3.26.7**
- **AI: files dropped on the box.** Drop any file on the box you write in (text, code, a PDF…): it shows as 📎 and its
  name above the box (✕ takes it out), and goes with your next message; the AI is told where it is and reads it
  itself. Images still go in as images. On a session on another PC, the files are sent there with the message (up to
  40 MB at once) and kept there for two weeks.
- **AI: the microphone** is now a small 🎤 button right of Send (no word), the two as wide as Send was.

**3.26.6**
- **AI: speak to it.** A **🎤 Speak** button above Send: click it and talk, and your words are typed in the box as you
  say them; **■ Stop** ends it. Windows' own speech recognizer does it, on this PC (nothing is uploaded, no tokens
  used), so you can fix a misheard word before sending.

**3.26.5**
- **Daisy's Server:** its settings moved from Settings → Tools → Notepad to **Settings → General**, for every module
  that uses the server. Core keeps a module's connection to it open (and opens it again when it's lost), so modules
  have no network code of their own.
- **Tools → Notepad:** the notes are on Daisy's Server only. The host box is gone, and so is hosting the notes on a PC
  for the others over the AI module's remote control (Daisy's App Mobile's notepad used that, and needs the server
  now). Tabs that were on a PC host go up to the server the first time it connects. Not set up, the notes stay on
  this PC.
- **Settings → General:** names only: the sentences explaining each setting (and each module's description) are gone.
  Storage's daily clean-up is now **Each day**.

**3.26.4**
- **Tools → Notepad on Daisy's Server:** the Notepad can keep its tabs on [Daisy's Server](https://github.com/rosscarlson/DaisysServer),
  your own server for Daisy's App's clients. Set it up in Settings → Tools → Notepad → **Daisy's Server** (address,
  port, token, user, password → **Connect**), then pick **Daisy's Server** in the Notepad's host box: your tabs go up
  the first time, and typing, new tabs, renames and closes show live on every PC (and the phone, once it has it) on the
  same user. The notes are sealed with a key from your password, so the server can't read them. **Change password**
  keeps them.

**3.26.3**
- **Releases:** a release now carries only Daisy's App's installer (`DaisysApp-Setup-x.y.z.exe`, what the app updates
  from). The wrapper and the module zips are built only when asked (`build.ps1 -Full`, or the Release workflow run by
  hand with **full**). No change to the app.

**3.26.2**
- **Pings (Hardware → Performance's Network tests, Support → Ping):** both pinged the router, 1.1.1.1 and 8.8.8.8
  every second, each on its own. Now one pinger in Core (`Shared/Network/Pings`) pings an address once and both get
  its answer (half the pings); each keeps its own graph, statistics, outages and log as before.

**3.26.1**
- **Watching for games (Button2Key, Button2Key Remote, ForzaWheel, SimEffects, Mini Mirror, the Resizer):** six
  modules each read Windows' whole process list every 1 to 3 seconds to see if their game was running, about four
  times a second together. Now the app reads it once for all of them (Core's `Shared/RunningPrograms`, at most once a
  second whoever asks), straight from Windows with only names and ids: a listing makes about 13 times less garbage
  for .NET to clear (47 KB, was 630 KB), so fewer pauses. The menus that pick a running program (Button2Key,
  Button2Key Remote, ForzaWheel, Mini Mirror, the Resizer) open in a tenth of the time (6 ms, was 68 ms here).
- **Hardware → USB Monitor:** its safety-net re-check of every USB device runs every 30 seconds, not every 3 (Windows
  tells it of each plug and unplug anyway).

**3.26.0**
- A known working build: 3.25.3 as it is, tried on the rig (Forza Horizon 6 without the lag spikes, the controllers'
  Refresh). No changes.

**3.25.3**
- **Controllers (ForzaWheel, Button2Key, SimEffects, Calibration):** the likely cause of a lag spike every few
  seconds in games since 3.24.6 is removed. Four modules each listed every controller every 3 to 5 seconds (each listing opens every device:
  about 150 ms with the rig's seven), and since 3.24.6 force feedback waited for them, which held up the game. Now the
  controllers are listed once, in one place every module shares (`DaisysApp.Controllers`), and again only on
  **Refresh** (an arrow button in ForzaWheel's Emulator card, beside Button2Key's Add a controller…, beside
  Calibration's Controllers, beside Input Overlay's Read From and Fanatec's Wheel; any one lists them for every
  module). A device in use that drops out is still opened again when it's back, on its own; one plugged in since needs
  Refresh. Shortcuts on controller buttons no longer look for controllers every 3 seconds either, nor Fanatec for its
  wheelbase until it's found.

**3.25.2**
- **AI: a voice.** Claude Code sessions can speak to you, with a Windows voice picked in Settings → AI → **Voice**
  (Windows' default, any installed one, OneCore's too, or Off): ask in your message ("tell me out loud when you're
  done") and it runs `DaisysApp.exe --say "…"`, which the running app speaks. One short line in the session's system
  prompt, only while a voice is on.

**3.25.1**
- **The tray icon** takes the colour of the title bar's bubbles when they have their own: the AI's Coding turns it
  orange while a session runs a tool, purple while it thinks (red still first; green only when every bubble is green).
- **AI → Claude Account's usage list:** each line's ▸, its in-session dot and its usage dot sit tight together at the
  left, the name taking the space after them (since 3.24.9 the usage dot floated in the middle).

**3.25.0**
- **Settings → General → Settings** (beside Updates): **Save…** writes every setting of the app and all its modules
  to one JSON file (Button2Key's profiles, ButtScreens and other files in the settings folder too; logs and Analysis's
  laps aren't settings and stay out). **Load…** puts a saved file back and restarts: the saved settings go in place
  before anything reads them, and the ones they replaced are kept in
  `%LOCALAPPDATA%\DaisysApp\settings-before-restore.json`.

**3.24.9**
- **AI → Claude Account:** a second dot on each account, between the arrow and its usage dot: green while a session
  on that PC runs on it (waiting for a limit counts), an empty ring when none does. On a new tab and in the box; a
  PC's list sent to another PC carries it (`inUse`).
- **Support:** Logs and Tools moved here from the Tools tab. Their settings, their sub-module switches and the
  sub-tab showing last follow them; with Support switched off and either of them on, Support is switched on with
  only them (Network Tools and Stress Tests off).

**3.24.8**
- **AI → Usage:** an open account's "Resets …" and "+…% an hour" lines are right-aligned, under the end of
  each bar.

**3.24.7**
- **SimEffects → Analysis:** sprints are recorded now. Forza sends nothing once a race is finished, which 3.24.5 didn't
  know: a race whose data stops and comes back in free roam (or in the next race of a series) finished there, if most
  of it was driven, so a race quit from the pause menu isn't one. The last lap of a circuit race is recorded the same way
  (it never was). **Name** now makes the place the next race's track wherever that race's grid is (within 15 minutes),
  not only within 300 m. **Export** (flag, beside Name) saves the tracks and named places to a JSON file.

**3.24.6**
- **Controllers (ForzaWheel, Button2Key, SimEffects, Calibration):** every module's DirectInput calls now take turns,
  so a wheel's force-feedback driver (it runs inside the app) is never called from two at once. On the rig, Fanatec's
  driver crashed the app a few seconds after it started, and the memory corruption crashes seen in unrelated places
  before (the network check, most recently) are likely the same cause.

**3.24.5**
- **SimEffects → Analysis:** a point-to-point race (a sprint) is recorded now: its finish (the race clock stopping, or
  the game setting its time) records it as the track's lap, asks for the track's name the first time and counts towards
  PB and the Tracks tiles. **Name** (a flag, top right, beside °F / °C) names where the car is as a track: stand at an
  event's start, press it and name it; the race that starts nearest (within 300 m) is on it from its first second.

**3.24.4**
- **Video → Mini Mirror:** while Windows won't let it capture the screen (the lock screen, a UAC prompt, a game taking
  the screen), the log says so in one line now, instead of an error with its details each time it asks again.
- **Logs:** when the window stops responding, the dump of the app is saved after about 4 seconds (was 10), before
  Windows calls it Not Responding, so a hang closed by hand still leaves one in the logs folder.

**3.24.3**
- **SimEffects → Analysis:** an on / off **shortcut** (the controller icon beside ON / OFF; also in Settings →
  Shortcuts).
- **SimEffects:** a widget's edit strip (Analysis', the Shaker's meters) is in rows: **Background** (the only slider:
  no Opacity), then **On top** and **Title**, then **Done** and Delete at the bottom right.
- **SimEffects:** a tool's widgets show only while the tool is on (and the profile plays): Analysis or the Shaker
  switched off hides its widgets, switched on shows them again. (Core's widgets can now be hidden and shown by their
  module, `Widget.Showing`.)
- **SimEffects:** the tools' status lines no longer say "Waiting for … on port …"; the **Play** button's colour says
  whether the profile's game is running instead: white (stopped, game not running), green (stopped, game running), blue
  (playing, game running), red (playing, game not running).

**3.24.2**
- **SimEffects → Analysis:** widgets in a card of their own with less padding: **Title** (on or off: the room goes to
  what it shows) and **Background** (down to 0%, only the numbers, with a shadow, over the game) in their edit strip; the
  Shaker's meters widget has Background too.
- **SimEffects:** **Stop** hides every SimEffects widget (Analysis', the Shaker's meters); **Play** shows them again.
- **SimEffects → Analysis:** Timing: **PB** is now your best on this track in this car (any class), and **PBC** is new:
  the best on this track in any car of its class, from every lap kept ("—" until there's one).
- **SimEffects → Analysis:** a **Tracks** card: a tile per track, four across, with its laps, the best overall and each
  class's best with its car. The list to rename and delete them is now **Track names**.
- **SimEffects → Analysis:** the **Lap** block is gone: **Position** shows "Lap 2 / 3" beside the place (in a race with
  laps; a sprint shows Position alone, in the middle).
- **SimEffects → Analysis:** Tires: each tyre and its temperature turn green, orange or red by how hot it is; where
  each starts is in Settings → SimEffects → Analysis (**Tyre colours**).
- **SimEffects:** Horizon 6's class R (between S2 and X) shows as R.

**3.24.1**
- **Widgets:** in a widget's edit mode, moving the pointer over text no longer shows "Something went wrong: 'System.Windows.Documents.Run' is not a Visual or Visual3D" over and over.

**3.24.0**
- **SimEffects → Profiles:** the card's Name is now **Profile**. **Auto Start Modules** shows only the profile in use,
  each sub-module a large rounded tile with its checkbox. New **Version** for Forza profiles (Horizon 6, 5, 4,
  Motorsport (2023), 7, or Auto: the one running).
- **SimEffects:** cars by name instead of "Car 1207": Forza's car lists for Horizon 4, 5 and 6 and Motorsport 7 and
  2023 are built in, looked up for the profile's version (Analysis' Make, Notify's car, the logs). Analysis keeps each
  game's tracks and laps apart (with a Game column); laps from before are Horizon 6's.
- **SimEffects:** in the game's pause menu (or a menu, or a replay) the data no longer goes blank: Analysis' blocks and
  widgets, the Input Overlay (its traces stop) and the shift lights hold what they showed last. The Shaker still goes
  quiet.
- **SimEffects → Analysis:** Tires: the car smaller and faint, the temperatures larger, less room around it; **°F / °C**
  beside Imperial / Metric, and both in a new Settings → SimEffects → Analysis page.
- **SimEffects → Analysis:** new blocks and widgets: **Performance** (power, torque and boost, each a graph of the last
  minute with its peak), **Timing** (current, last, session best and PB in large type; last in purple for a PB, green
  for the session's best), **Position** ("3 / 8") and **Lap** ("2 / 3"), for reading at a glance while driving.

**3.23.5**
- **AI:** a new tab's **Compact after Release** and **Brief Replies** sit side by side on one line, under Recently
  Closed.

**3.23.4**
- **SimEffects → Profiles:** the Profile card's Name is a drop-down of the profiles (picking one uses it, as the one at
  the top right); **Edit** turns it into a box to rename the profile, **Save** puts the drop-down back. **Edit**,
  **New** and **Delete** sit at the bottom right; New asks for the new profile's name the same way.
- **SimEffects → Profiles:** Game Switching is now **Auto Start** (Yes / No) on each profile: one of its programs
  starting plays the profile, and the program ending stops it. The Game Switching card and No Game are gone.
- **SimEffects → Analysis:** Tires is a sports car from above with each tyre's temperature at its wheel; Vehicle in two
  columns (Make, Class Index "A 800", Group · Drive, "469HP 443LB/FT V8", Boost); Laps in pairs (Last · Best, Curr ·
  PB, Pos - Lap · Race, Track · Make - Class Index), the lap and its dash left out outside a race.

**3.23.3**
- **AI:** Enter in the box you write in starts a new line; **Send** or **Alt+Enter** sends (Ctrl+Enter still sends at
  once, mid-turn).
- **AI → Usage:** an account's line under its name gives how long and when, under a day away: "Back in 1h 01m @
  4:30PM", "Resets in 2h 48m @ 4:35PM" (a day or more away, as before).

**3.23.2**
- **Updates:** the banner offering an update says how many releases you're behind, after the two versions
  ("Version 3.23.2 is available. Running version 3.20.0. (9 Behind)"): every release between them, major, minor and
  patch alike, counted from GitHub's release list.

**3.23.1**
- **SimEffects → Analysis (new sub-tab):** your car, tyres and race from Forza Horizon's telemetry, as three blocks:
  **Vehicle** (make/model, class, PI, drive, cylinders, hp, torque, boost, group), **Tires** (each tyre's temperature)
  and **Laps** (last, best, current, race time, lap, position, the track and your best there). Each pops out as a
  widget (its button or right-click → Make Widget, the app's own widgets); while one is edited, a checkbox beside each
  row picks what it shows. Every lap is kept by track, car and class: Forza doesn't say which track you're on, so a
  track is known by where its races start and how long a lap is (two routes from one place are two tracks), and you
  name it the first time (the tab asks, and a notification says so). Forza sends only a car's number, so **Name Car**
  names it. Under the blocks: **Best laps** (each track, car and class's best, its PI, laps, last driven), every lap
  with its gap to that best (filtered by track, car and class), and the tracks (renamed, deleted with their laps).
  Imperial or metric. On / off (recording) is kept per SimEffects profile, on in Forza Horizon's.

**3.23.0**
- **Support → Host Scan → Deep Scan:** a new checkbox that looks for the real address of a site hidden behind a
  reverse proxy or CDN (Cloudflare and the like), from public data only. On, a **Deep Scan** box appears beside the
  Summary. It reads the proxied site once as a known-good answer, then gathers candidate addresses from certificate
  transparency logs (crt.sh), subdomains (crt.sh names plus ones that often leak the origin — `mail.`, `ftp.`,
  `cpanel.`, `direct.`, `origin.`, `dev.`…), and mail records (MX hosts, SPF networks), and — with keys — passive-DNS
  history (SecurityTrails, ViewDNS) and internet-scan data (Shodan, Censys). The CDN's own addresses are left out,
  from the CDNs' published range lists (Cloudflare, Fastly, CloudFront, fetched and refreshed weekly). Each candidate
  off the CDN is then asked for the site directly (`Host:` set to the real domain, certificate unchecked) and scored
  against the known-good answer; the box ranks them, with the subdomains and mail records it found and the sources it
  used. It says honestly when it finds nothing — a hardened origin (firewall allowing only the CDN, Authenticated
  Origin Pulls) can't be recovered this way. The optional API keys are in Settings → Support → Network Tools → Deep
  Scan. Only for domains you own or may test.
- **Support: "Networking Tools" is now "Network Tools"** (the tab and its settings page; nothing else changed).

**3.22.2**
- **Support → Networking Tools → Wi-Fi:** the tab is three cards side by side: **Access Points** first (the table,
  with the adapter, Auto and Scan; pick one for its details under it, highlighted on both graphs, the graph switching
  to its band), **Networks** (the channel graph, was Wi-Fi Networks) and **Signal**. On 5 and 6 GHz the graph draws
  only the stretches of channels in use (with a break between), so access points no longer squeeze into a sliver of a
  150-channel axis; names that would land on top of each other (on one channel with much the same signal) are moved
  out of each other's way, on every band.

**3.22.1**
- **AI, fewer tokens:** measured on this project's own sessions, almost all of a plan's usage is the conversation read
  again on every call, and half of the session notes' turns came after a request that changed nothing (a question).
  Session notes now run only after a request that edited or wrote a file (the next one that does covers anything
  before it); the notes' message keeps each `CLAUDE.md` under about 8 KB (one is read on every call while it's
  loaded); and a new tab's Project Docs and Module Docs show each file's rough size in tokens, since a ticked one stays
  in the conversation for the whole session. Switching accounts at a limit is unchanged: the same session carries on
  with its whole conversation.

**3.22.0**
- **Support → Stress Tests (new sub-tab):** tests that score a PC and load it hard enough to show what breaks: CPU
  Single-Core, Multi-Core and Vector (AVX2/FMA), Memory Bandwidth, Latency (32 KB to 512 MB) and Integrity (patterns
  over a share of free memory), Storage (a test file written and read sequentially and at random, unbuffered), GPU 3D
  (lit, instanced spheres at 1080p with 4× MSAA, its picture shown live), Compute and VRAM (most of the free video
  memory filled and checked), Video Encode (H.264, HEVC, AV1 on the GPU's encoders) and Decode, and All at Once (CPU,
  memory and GPU together: how much each held). Every test that can checks its work: wrong CPU results, memory, VRAM
  or storage that comes back different, a GPU batch that differs, the graphics driver resetting are counted as
  errors. Scores against a reference PC (i7-8086K, DDR4-2133, GTX 1080 Ti, WD SN720 = 1,000 each), overall and per
  group. Each test 10 s to an hour, repeat up to 10× or until stopped, stop at the first error, the GPU, drive and how
  much memory and video memory to test chosen. While it runs: the live number and graph, progress, errors, the sensors
  (CPU load, clock, temperature and power; GPU load, clock, temperature and power), a **Stress Test** title bubble.
  Logging to the Support log, **Standard** or **Maximum** (every second's readings, each pass, every error); a run the
  app or Windows didn't live through is found at the next start and kept as stopped during its test; what Windows
  logged during a run (unexpected restarts, WHEA hardware errors, driver resets, disk errors) kept with it. Every run
  kept (Settings → General → Storage: Stress test runs), **Export…** as JSON, and **Compare…**: two runs, or one with
  another PC's export (Import…), in a report of both PCs (CPU, cores, memory and modules, GPU, VRAM, driver, drives,
  board, BIOS, Windows) and every score and measurement with B against A in percent, copied as text or saved as a web
  page.

**3.21.0**
- **Tools → DiskMark (new sub-tab):** a drive's read and write speeds measured as CrystalDiskMark 8 does: its
  profiles (Default, NVMe SSD, Peak Performance, Real World) or your own tests (sequential or random, block size,
  queue, threads), Read & Write, Read, Write or Mix 70/30, with the runs (best kept), test file size (16 MiB to
  64 GiB), measure time, interval and data (random or zeros) chosen. The drives on the left with their model, bus and
  SSD/HDD; while it runs, a live speed gauge and the test file as a map lighting up where each request lands (a
  sweep for sequential, sparkles for random), read in blue, write in orange; results as CrystalDiskMark's table with
  bars, IOPS and latency, in GB/s or MB/s (Settings → Tools → DiskMark, bars linear or logarithmic), and Copy. Every
  run kept (`logs\diskmark`, Settings → General → Storage: Disk benchmarks), the drive's history graphed, all drives
  compared; a schedule (off at first: first run, repeat, drives). A green **DiskMark** bubble while it runs.

**3.20.2**
- **Tools → Tools (new sub-tab):** buttons for Windows' resets and admin jobs: **Reset Graphics Driver** (as
  Win+Ctrl+Shift+B), Restart Explorer, Refresh Icons, Flush DNS, Renew IP, Reset Network, Restart Audio, Sync Clock,
  Empty Recycle Bin, Clear Clipboard, Repair Windows (DISM and SFC); Lock, Sleep, Sign Out, Restart, Restart to BIOS,
  Advanced Startup, Shut Down; and Windows' admin tools opened (Task Manager, Device Manager, Services, Event Viewer,
  Disk Management, Registry Editor, an admin terminal…). Ones that can't be undone ask Confirm? first.

**3.20.1**
- **Support → Networking Tools:** a name lookup that took longer than 4 seconds and then failed ("No such host is known") no
  longer logs an "Unobserved task exception" error.

**3.20.0**
- **Support → Networking Tools:**
  - **New: Host Scan**: everything about one device, for hardening your own: ping and TTL, MAC and its maker, names
    (DNS, NetBIOS, mDNS), what it announces (mDNS services, UPnP, SNMP), a port scan, then a closer look at every open
    port (web servers, TLS certificates, SSH algorithms, SMB with Windows' version and signing, Remote Desktop's NLA,
    FTP, mail, VNC, databases, Redis, MQTT, printers, Android debugging), and nmap too when it's installed. It says
    what the device is (router, printer, TV, phone, computer, NAS, camera, smart-home device…), how sure and why, its
    system and model, and its findings worst first with links; open ports as tiles; Copy Report. **Try without a
    password** also tries anonymous FTP, SNMP's default communities, Redis and MQTT.
  - **Traceroute:** a click on a hop shows it on the map (and a click on a marker picks its hop); a double-click opens
    its details: name (and whether it leads back), place on a map, network, registration (RDAP) and links.
  - **Port Scan:** a double-click on a port looks closer at it (software and version, certificate, settings, findings,
    what it said, links).
  - **Speed Test:** a gear on the card for the schedule (how often, for how long) and the test length, which Run Now
    uses too.
  - Every IP address and host name can be selected and copied, and right-clicked for **Copy IP** / **Copy Host**.
  - Traceroute's router times and Port Scan's connect times are right while the app is busy (they were timed on the
    window's thread).

**3.19.0**
- **New module: Support**, with **Networking Tools** for troubleshooting a connection (especially a flaky one), each
  tool a sub-module of its own:
  - **Connection:** the internet adapter (type, link speed, addresses, gateway, DNS, DHCP, MTU), its Wi-Fi link
    (network, access point, signal, channel and width, rates, security), your public address and provider, error and
    discard counters, and every adapter.
  - **Ping:** your router, DNS servers, Cloudflare and Google (and anything else: a ping, a DNS lookup straight to a
    server, or a TCP port), live, graphed over 5 minutes to 24 hours, with loss, jitter, outages and the longest;
    logged to a CSV file a day, every 1 second to a minute, for a set time or until switched off. A widget.
  - **Speed Test:** Hardware → Performance's speed test with its own schedule and log, results graphed over a day to
    30 days and listed. A widget.
  - **Traceroute:** every hop with its reverse name, loss and times, location and network, once or repeating (as
    mtr does), and the route on an OpenStreetMap map.
  - **Wi-Fi:** the networks the chosen adapter hears on a graph of channels by signal (2.4, 5 and 6 GHz, with their
    widths), their signal over time, the least crowded channels, and a table with standards and security.
  - **Port Scan:** common, 1–1024, all or chosen TCP ports; open ones with their service, what it is, their banner and
    a link to more.
  - **Events:** drops (and how long), adapter disconnects, address and Wi-Fi changes, weak Wi-Fi, failed speed tests,
    with the last 24 hours in figures.
- **Hardware → Performance:** its speed test is now shared code (Core's), also used by Support; nothing changes in it.
- Settings → General → **Storage** lists Support's network logs and map tiles.

**3.18.8**
- **AI:** deleting text in the box that has a pasted image in it (selecting it and pressing Backspace or Delete,
  cutting it, or typing over it) works: it showed "Something went wrong: Cannot serialize a non-public type
  'BitmapFrameDecode'" and nothing was deleted. Undo (Ctrl+Z) is off while the box holds an image.

**3.18.7**
- **AI:** an image pasted or dropped into the box has a **✕** in its corner that takes it out; Backspace and Delete
  beside it take it out too (they couldn't before).
- **Video → Resizer:** pressing a profile's (or group's) shortcut again, while its window is still where the profile
  put it, puts the window back as it was: size, place, borders and maximized.

**3.18.6**
- **Video → Mini Mirror:** Switch On With is now **Process Watcher**: the apps that switch Mini Mirror on are listed one
  per line with **Remove** beside each, typed in a box with **Add**, or picked with **Select App** (apps running with a
  window).

**3.18.5**
- **Video → Mini Mirror:** while Windows won't let the screen be captured (the lock screen, a UAC prompt,
  Ctrl+Alt+Del), Mini Mirror keeps its graphics device and asks again, waiting longer each time (up to 5 s), instead
  of making and freeing a new device twice a second; when a capture is lost, only the capture is set up again unless
  the device itself was lost. That churn is where two crashes on another PC were, and its last hang came just after
  such a refusal.

**3.18.4**
- **Video → Mini Mirror:** each mirror and group has **Switch On With**: programs (a game's `.exe`, or **Add a running
  program…**) that switch Mini Mirror on while they run, as its ON / OFF button does (no mirror is shown by it), and
  off again when they've all closed, if one of them switched it on.

**3.18.3**
- **SimEffects → Shaker:** a device's **Test** sits left of its volume (on every device, folded too); **Remove** is
  bottom right.
- **SimEffects → Input Overlay:** the speeds sit between the pedal bars and the wheel, the top one green, the middle
  white and the bottom orange; the wheel is grey. The overlay is a widget like every other: right-click it for its
  edit strip (opacity, On top, Done, and the trash can, which switches it off), then drag or stretch it. It no longer
  lets clicks through to the game.
- **Gaming → ForzaWheel:** "Start it when Daisy's App starts" and "Show ForzaWheel in the title bar…" are gone: the
  bubble always shows while it runs (and it still starts again if it was running when the app closed).

**3.18.2**
- **Title bar bubbles:** the AI's (Coding, Claude's usage) always come after every other module's.

**3.18.1**
- **SimEffects → Profiles:** a **Play / Stop** button beside the Profile drop-down (red while the profile plays, green
  while it's stopped), with its shortcut button (a key or a controller button). Stopped, every sub-module goes dark at
  once; its ON stays, shown grey on its tab, and comes back with Play. Picking a profile, or a game starting it, plays
  it. The Sub-modules grid is now **Auto Start Modules**: the ones ticked start with the profile.
- **SimEffects → Input Overlay:** the three speed numbers are all the same size.

**3.18.0**
- **SimEffects: one set of profiles for everything.** A new **Profiles** sub-tab, and a **Profile:** drop-down at the
  right of SimEffects' sub-tabs: picking a profile (or a game starting, with Game Switching) switches every sub-module
  to it. Each profile has a game (or none: Desktop, used when no game runs), and every sub-module keeps its settings
  per profile: whether it's on, and its own (the Shaker's effects, the overlay's traces and speeds, the shift points,
  AmbiLight's picture). A grid on the Profiles tab ticks which sub-modules are on in each profile. Made the first time
  from the Shaker's profiles, everything as it was.
- **SimEffects: the game is read once.** Every sub-module reads the profile's game from one shared feed (the Shaker,
  Notify, Fanatec, the Input Overlay), so they all follow the same game and switch together. Notify and Fanatec's
  Game card is gone: the game is the profile's.
- The per-tool profile cards of 3.17 are gone (Shaker, Input Overlay, Arduino, AmbiLight); the Shaker's **Reset
  Effects** is on its Effects card.

**3.17.2**
- **Widgets (every module's):** the trash can no longer deletes at once: the first click turns it into a red **✕**, a
  second click deletes the widget (left alone, it goes back after a few seconds). The same in a widget's edit strip,
  Performance's and Zabbix's Widgets cards and the Shaker's (one piece of code: Core's `Widget.DeleteButton`).
- **Hardware → Performance:** right-click a tile for **History** and **Make Widget**, as in Zabbix (both now use the
  same menu code: Core's `Widget.Menu`).
- **SimEffects → Input Overlay, Arduino and AmbiLight:** the **Titlebar Status** checkbox is gone: while one is on,
  its title bar bubble always shows.
- **AI → Usage:** an account at its limit says when it's back, **Back @ 2:10PM** (with the day when that isn't
  today), instead of *Back in 3 h 50 min*.

**3.17.1**
- **SimEffects → Shaker:** the **Titlebar Status** checkbox is gone: while the Shaker is on, its title bar bubble
  ("Shaker: Forza Horizon") always shows.

**3.17.0**
- **SimEffects → Input Overlay** (ForzaWheel's input overlay, moved here as a sub-module of its own). It reads the
  pedals and wheel from the **game** (its telemetry: Forza Horizon, Forza Motorsport, iRacing, ACC), or, as before,
  from a **device** you pick (Set, then move each axis). Left of the traces, the **speed**: now in the middle, the
  highest of the last few seconds above, the lowest below (**Window Size**, 5 s to start with; mph or km/h). ON / OFF
  with a shortcut, a title bar bubble ("Overlay: Forza Horizon"), and a profile per game. It takes ForzaWheel's
  overlay settings and bound axes the first time.
- **Session logs for Forza Analysis are written now.** The overlay never wrote one before (a bug since 1.2.0).
- **Profiles that switch a tool on.** The Shaker's Profile card is now shared by the Shaker, Input Overlay, Arduino
  and AmbiLight; **Switch On With Game** (off to start with) switches the tool on while one of a profile's programs
  runs, and off when it closes (unless you switched it yourself meanwhile).
- **Arduino: ON / OFF** (off lets go of every board), with a shortcut, a title bar bubble and a tray item.
  **AmbiLight** gets a tray item.
- **ACC: car names.** ACC's car wasn't read (its shared memory's name was garbled), so Notify and Fanatec learned no
  redline per car there.

**3.16.5**
- **AI: Compact after Release and Brief Replies.** Two switches under Recently Closed on a new tab, each session its
  own, with defaults in Settings → AI. **Compact after Release** compacts the conversation once a request that pushed
  a release is done (after its notes). **Brief Replies** adds *reply briefly unless I just told you to give me full
  detail* to each message you send (your bubble still shows what you wrote). Both work for sessions started from
  another PC or a phone, which can set them when starting one.

**3.16.4**
- **AI: compacting shows.** While a session compacts its conversation (**Compact**, `/compact`, or by itself), the
  dashboard says *Compacting* and the chat has a line *✂ Compacting the conversation…*; once it's done, the line says
  how big the context was and is (*23K → 5K tokens*), the context ring in Usage shows the new size, and the turn ends
  with *Compacted in 0:05*.

**3.16.3**
- **Button2Key: the profile in the title bar.** Its bubble names the profile in use: "B2K: Cyberpunk 2077".
- **Shaker: a title bar bubble.** While the Shaker is on, a green bubble names its profile ("Shaker: Forza Horizon");
  **Titlebar Status** beside its shortcut leaves it out.

**3.16.2**
- **AI: a renamed tab is renamed everywhere.** Renaming a session's tab sends the name to the PCs and phones that have
  it open, and to their Remote Sessions; renaming another PC's session on its tab here renames it on that PC too.

**3.16.1**
- **AI: a bubble per working session.** With more than one session working, the title bar shows a bubble for each
  (named as its tab, in its status colour); clicking one opens the AI tab at that session. One working session still
  shows "Coding".
- **AI: nothing about installing Claude Code.** The Claude Account box no longer says Claude Code isn't installed,
  nor offers How to install or Find claude.exe… (a PC that only runs sessions on other PCs doesn't need it).
- **AI: "Back in …" on the right.** An account at its limit says when it's back right-aligned, under its numbers.

**3.16.0**
- **Tools → Logs: sort and filter by column.** Click a column's header: Time newest or oldest first, Level errors or
  Debug first, Source A to Z or Z to A, Event low to high or high to low. Level and Source also list each value with a
  tick box (and how many entries have it), Show all and Hide all, to hide some. The sorted column has an arrow and a
  filtered one a filter mark; each tab keeps its sort and filters.
- **Tools → Logs: the Event column only where there are events.** It's the Windows event id, so it shows on Windows'
  logs and no longer on the app's or WSL's, where it was always empty.

**3.15.3**
- **AI: a session on another PC has the same Claude Account box as one here.** The same list of accounts with their
  usage, and the same **⟳ Usage** button under it. **Usage** opens that PC's full usage details at the top of the tab,
  the same panel as this PC's: each window's bar and pace, the last day's chart, and what's been using it. ⟳ and
  **Check now** ask that PC to check again. On another account there, the button is **⟳ Refresh**, as it is here. A new
  tab's list of another PC's accounts is asked for again every minute while it shows.
- **AI: Usage opens the details again.** The Usage button could only close them.
- **Remote API:** a session's `usage` message has `own`, the PC's own sign-in's usage in full (`plan`, `breakdown`,
  `checked`, `problem`, `history`; the standalone `usage` op too). `{op: "accounts"}` lists the accounts with their
  usage, and the control `refresh_usage` makes it check again. See [API.md](API.md).

**3.15.2
- **AI: another PC's accounts as the same list.** Starting a session on another PC (a new tab, Host on that PC) and a
  session open from another PC now show its Claude accounts as the list this PC's are in, each with its usage there
  (5H, W, days to the week's reset; amber or red near or at a limit, ▸ for its windows): click a name to pick it (the
  drop-down is gone). Both PCs need 3.15.2 for the usage; an older one's accounts show with no usage.
- **Remote API:** each account in `accounts` (in `list`, `attached` and a session's `usage`) has its `usage` there, and
  `attached` and `usage` say which is Claude Code's own sign-in (`ownAccount`); see [API.md](API.md).

**3.15.1
- **AI: the Usage button says Refresh again.** On a session on another account (where the button only reads its usage
  again) it showed just the ⟳ icon; it's **⟳ Refresh** now.

**3.15.0**
- **AI: the list of accounts in columns, and clicked to choose.** In the Usage card, each account's line shows this 5
  hours (*5H*), this week (*W*) and the days until the week resets (*.1D* to *6.9D*) in columns, lined up from line to
  line; near or at a limit, when it's back shows under the name. **Click an account's name** to switch the session to
  it (the drop-down is gone): the one in use is bold, a little larger, on a tint; ▸ opens its usage; **Usage** stays at
  the bottom right.
- **AI: a new tab's panel in two columns.** Name and Host at the left; Claude Account at the right, with Permissions
  under it. Claude Account is the same list as the Usage card's (the same code, so a change to one shows in both), so
  you see each account's usage while you choose: click a name to start on it; **Add an account…** is under the list.
  (For another PC under Host, its accounts stay a drop-down: their usage isn't known here.)

**3.14.1**
- **AI: your requests are logged by the app, not the AI.** Each message you send is added to `REQUESTS.md` in the
  session's folder, word for word under the day's date (without the files read first; not slash commands or the
  carry-on message), by Daisy's App itself: no AI turn, none of your plan. So the log is complete with session notes
  off, too. **Keep my requests in REQUESTS.md** (Settings → AI → Session notes) turns it on or off; it starts on if
  session notes were on. The session notes' message no longer asks the AI to write it (the old message is replaced
  if you still had it).

**3.14.0**
- **AI: session notes cost less of your plan.** The message that asks for the session notes now has a module's notes
  kept in a `CLAUDE.md` in that module's folder (Claude Code reads one only while it works there), keeps the working
  folder's `CLAUDE.md` to what every session needs (Claude Code reads that one on every turn of every session), and
  has your requests appended to `REQUESTS.md` without reading the whole file first. If you still had the old message,
  it's replaced by the new one; one of your own is left as it is.
- **AI: CLAUDE.md isn't sent twice.** Ticked under Project Docs in a new Claude Code tab, it was sent ahead of your
  first message although Claude Code has it already; now it's left out of what's sent (other AIs still get it).
- Daisy's App's own notes: the root `CLAUDE.md` (115 KB, about 30,000 tokens on every turn) split into each module's
  folder; it's 6 KB now.

**3.13.1**
- **SimEffects → AmbiLight: each LED's slice shown, and cut the right way.** In the Displays picture, a zone with
  several LEDs shows its slices, each in the colour its LED gets, so you see exactly the spot each LED is sampled from
  (only inside the zone; a bigger zone gives bigger slices). The slices now go across the way the light runs (worked
  out from the next zone), whatever the zone's shape: a zone taller than wide in a row along the top was cut into rows
  before, so every LED averaged a whole row of it. (The code already went out inside 3.13.0, with that release's
  change; this release says what it is.)

**3.13.0**
- **Title bar bubbles are clickable:** clicking one (ForzaWheel, Button2Key, Button2Key Remote, AmbiLight, Webcam, the
  AI's Coding and Claude usage) takes you to its module, on the right sub-tab (the Webcam's: Video → Overlay). Dragging
  a bubble still moves the window, and pointing at one shows what it's about. Modules say where theirs goes through
  Core's `TitleBadges` (API 0.39).

**3.12.9**
- **Logs moved to the Tools tab** (Tools → Logs, from Network → Logs). Your open log tabs and filters come with it; if it
  was switched off, it stays off, and if it was showing when you last closed the app, the app opens on it.
- **Logs: Clear** deletes the tab's own log files (Daisy's App's: every module's, or one module's), today's too, after
  the usual **Confirm?**. Windows' and WSL's logs aren't cleared from here.
- **Logs: Export… saves only what's shown.** The zip (to send for help) now holds just the entries the tab shows, with
  its time range, level and search, a file per log, with Windows' crash records as before. Before, it held every log
  file of the last 7 days whatever was shown. (Text and CSV already saved only what's shown.)
- **Crashes (still being tracked down):** the rig still crashed on 3.12.6 and 3.12.8, within seconds of its Xbox pad
  dropping off USB and coming back. Every call the app makes to Windows' old joystick API (shortcut buttons on
  controllers, Button2Key, Calibration) now goes one at a time, never from two threads at once while Windows rebuilds
  its list of controllers. This may not be the cause; if it crashes again, the crash records will tell.

**3.12.8**
- **Shortcuts:** a module's shortcut window no longer closes the moment a key is pressed: it shows the one picked
  until **Done**. A shortcut already set shows there and stays until it's cleared with the **×**, which then listens
  for the new one.

**3.12.7**
- **SimEffects → AmbiLight:** lights stayed dark after 3.12.5. A light drops a picture with more colours than it
  takes, and 3.12.5 sent 84 to every light (the Neon Rope Light took its 10 segments' worth but not 84). **LEDs** now
  starts at the light's **Segments** and follows them until you set it; each still takes its colour from exactly its
  own spot of its zone. Set it higher only if the light takes it (Show LEDs; if the light goes dark, lower it).

**3.12.6**
- **Shortcuts:** setting a shortcut works again. Since 3.5.0, pressing a key or button in a shortcut box (any module's
  shortcut window, Settings → Shortcuts) went back to "Click to set a shortcut" and nothing was saved; shortcuts
  already set kept working.

**3.12.5**
- **SimEffects → AmbiLight:** colour LED by LED, not segment by segment. A light now gets **LEDs** (84 to begin with,
  up to 255): that many colours are sent along it, each taken from exactly its own spot in its zone, and the light
  spreads them over all its LEDs (Stretch). So a zone covering 10 of them, with a small blue window in its middle and
  black around it, lights only the LEDs behind the blue. Before, only the light's segments were sent (10 by
  default), so each one's whole stretch showed one average and the light blended between them. **Show LEDs** shows
  how finely the light takes them (each white, then red, green, blue); Stretch off still sends one colour per
  segment.

**3.12.4**
- **Crash fix (Gaming → Button2Key):** with an Xbox-style pad plugged in, Daisy's App could crash now and then
  (a few times a day on one PC, often soon after the pad was plugged in, woke up or Button2Key switched on, and
  sometimes on exit), with errors in places that had nothing to do with it (heap corruption, Mini Mirror, the GPU
  readings, the window). Reading the pad's Xbox button wrote 4 bytes past the memory it was given; it no longer does.
  Also, Button2Key's tab and its engine can no longer read a controller the other has just let go of.

**3.12.3**
- **SimEffects → AmbiLight:** each segment takes its colour from its own part of its zone (a zone of 10 segments is
  cut in 10 along its length), so 10 LEDs under a zone show what's under each of them, not one average. A zone takes
  only what's inside it: the pixels on its edges count only as far as they're inside (before, a zone along a black
  band could take the white just below it), and the screen is read 2–3 times finer.

**3.12.2**
- **Video → Mini Mirror:** an **ON / OFF** switch at the top left, with a shortcut button beside it (keys or a
  controller button; also in Settings → Shortcuts and the tray menu). Off, no mirror shows or captures and Mini
  Mirror's other shortcuts are left to other programs; making a new mirror switches it on.

**3.12.1**
- **HA:** media players that aren't in an area are left off the tab (Plex makes one for every person a library is
  shared with); ones in an area still show. Settings → HA → **Show media players without an area** brings them back.

**3.12.0**
- **HA** (new tab): your Home Assistant's devices, laid out as Network → Zabbix's hosts: a box per device in a box
  per area (or floor, or type; groups dragged into your order), with coloured counts of what's on, off and
  unavailable, a search, area and type filters and On only. Each box has a quick control for its main entity (ON /
  OFF, Activate, Run, Press), what it's doing and its sensors' values, live as Home Assistant changes. Click one for
  its window: every control it has (brightness, warmth, colour and effects; speed; position and Open / Stop / Close;
  target temperature and modes; volume, play / pause, source; lock / unlock; a vacuum's buttons; numbers and
  options), its readings, and its settings under More; **Hide** takes it off the tab, and Settings → HA lists what's
  hidden to show again. Anything that switches or has a level can have shortcuts (On / off, Up, Down: keys or
  controller buttons, through Settings → Shortcuts too). The setup wizard asks for Home Assistant's address and a
  long-lived access token the first time (or Skip, or Switch off HA). Controls devices only; Home Assistant itself
  isn't changed.

**3.11.1**
- **AI:** the Claude Account box (in a session's Usage card) lists every Claude account kept here, a line each, above
  the drop-down: green while its usage is fine (its 5-hour and week percentages), amber past the warning level (and
  when that window resets), red at its limit (and how long until it's back); the session's account is in bold. Click
  a name for its windows: a bar each, when it resets, the pace (Claude Code's own sign-in) and when it was read.
  Other accounts are read with `/usage` in their own folders (no model is asked) when the tab first shows, every few
  minutes while it shows, and by the Usage button's ⟳.

**3.11.0**
- **Gaming → RGB** (new): the lights on your motherboard, the fans and strips on its ARGB headers, your RAM and your
  graphics card, without the makers' programs. Each device gets an effect (Static, Breathing, Flashing, Colour Cycle,
  Rainbow or Off) with its colour and speed, **All Devices** sets them all at once, and **Lights ON / OFF** turns
  every light off and back on. Settings are kept on the devices, so they stay after a restart. Supported:
  - ASUS motherboards with Aura on USB (most since 2019), the board's lights and each ARGB header, with no rights or
    driver needed.
  - ASUS graphics cards (RTX 30, 40 and 50 series) and EVGA GTX 10 cards, through NVIDIA's driver.
  - G.Skill Trident Z RGB / Neo and other RAM with an ENE chip, and older ASUS boards, through PawnIO (a signed
    driver that isn't any maker's, installed with LibreHardwareMonitor). Windows asks for administrator rights for
    each change.

  See the [RGB guide](src/Modules/Rgb/README.md) for what's known and what isn't yet.

**3.10.2**
- **Gaming → Calibration:** fixed: only some axes moved (on SimJack pedals, Z did and X Rotation didn't): each axis
  was read at the device's own place for it rather than its place in what DirectInput hands over, so only an axis
  where the two match worked. In the wizard, click an axis's number to go straight to it; the one showing is green and
  an axis being moved turns blue, so you can tell which pedal is which.
- **SimEffects → Shaker:** Crashes and Impacts are a proper hit now: full strength at once and held for the first
  third of their length (they faded from the first cycle before), the pitch dropping from the shaker's strongest
  frequency to the effect's own, a fuller wave, and stronger from the threshold up (Crashes 75% at the threshold,
  Impacts over half, both full at twice it). While one plays, the other effects on that device are turned down so it
  isn't lost under the engine and road. Measured through loopback, a crash carries about 3.6 times the energy at the
  same volume. An effect's Test plays one hit (it played one every 0.45 s: the light thud, thud, thud).

**3.10.1**
- **AI:** a new tab's Project Docs and Module Docs boxes are 6 rows high (4 before), and Module Docs names each tab as
  it shows: a renamed tab by your name for it (the AI tab as *Claude*).
- **SimEffects → AmbiLight:** an on / off shortcut (the controller button beside ON / OFF: a key combination or a
  controller button, also in Settings → Shortcuts), and a green **AmbiLight** bubble in the title bar while it's on
  (**Titlebar Status** leaves it out).
- **Gaming → ForzaWheel:** the input overlay's left fifth runs twice as fast as the rest, easing in, so the right moves
  as before and it holds 20% more history; each bar (throttle, brake, clutch, handbrake in orange) has how far it's
  pressed above it, 0–100.

**3.10.0**
- **Gaming → Calibration** (new): your pedals', wheel's, sticks' and handbrake's axes calibrated in Windows, as
  Heusinkveld's DIView (and Windows' Game Controllers page) does it, so every game gets them calibrated. Pick a
  controller on the left; each axis shows its raw reading (with Windows' min, centre and max as ticks) and what games
  get. Click an axis to set its min, centre and max (sliders, numbers, **Here** for where it is now, **Midpoint** for a
  straight line) on a live graph, then **Save**; **Default** and **Original** put back Windows' own or what it had
  before. **Wizard** goes through each axis: move it end to end and its range is found, the centre halfway; **Reset**,
  **Skip**, **Ignore** (left out from then on) and **Back** on each, and a summary to **Save**.

**3.9.2**
- **SimEffects → AmbiLight:** lights found are listed by name (*Neon Rope Light 5M*, *Smart Ceiling Light*: Govee's
  product names, not *H6641*), and you can rename them. **Test** (on each light found, and beside Find for the one
  picked) turns the whole light red for 2 seconds, then puts it back as it was: its own scene, its brightness, and
  off again if it was off (or didn't say). Each display has a tick in its middle: untick the ones the lights shouldn't
  follow (say, two below three), and new lights are laid out on the ticked ones. While you hold a zone, its segments
  light red on the light, so you can see which part you're placing. The segment pattern (Test before) is now **Show
  Segments**, in the Segments card.

**3.9.1**
- **AI → Search → My prompts** (new, the button after 💬): the session as a chat of only your prompts, each with the
  AI's final reply to it, to see how the work went. The session notes' turns are left out, and a reply after carrying
  on from a limit counts as the prompt's.
- **AI:** changing a session's Claude account while it waits for a limit no longer carries on at once: only its usage
  changes. It carries on on the new account when you send something (or **Send now** on a waiting message), or by
  itself at the time it was waiting for, as before. Sending anything while it waits now also ends the wait.

**3.9.0**
- **SimEffects → AmbiLight** (new): what's on your displays, on Govee lights behind them, as Philips' Ambilight.
  **Find** your Govee lights (switch on LAN Control for them in Govee Home first) or add one by its address; set how
  many **Segments** it has (**Test** lights them white, red, green, blue to count them) and how many share a zone
  (**Per Zone**: 1 each, or 10 of 100 for 10 zones of 10); **Lay Out** the zones along the top, bottom, sides or all
  around your displays, then drag and size each one over your displays (all of them, triples too), shown with what's
  on them and each zone's colour now. Frame rate, smoothing, saturation, a black level and the light's brightness.

**3.8.6**
- **Video → Fire TV is gone** (it's back to 3.7's Video): Fire OS 8 put most of what it did back. A TV you used it on
  keeps what was turned off; to turn things back on, use the TV's own Settings → Applications.
- **AI:** the Claude Account box is at the bottom of the Usage card (no card of its own). Above a long conversation,
  *n earlier messages aren't shown* has **Show Earlier** and **Show All**, to scroll back to the session's start.
  **Module Docs** shows each as its tab and sub-tab (*Audio → Volume*, *Video → Mini Mirror*), in the order the tabs
  show.
- **SimEffects → Shaker:** making the meters widget again after deleting it works (it failed with "already the
  logical child of another element"); a **Widgets** card at the bottom left lists the open widgets with Edit and
  Delete.
- **Tools → Notepad:** Ctrl+W closes the tab (a second Ctrl+W when it asks Confirm?).
- **Gaming → ForzaWheel:** the input overlay shows only while ForzaWheel is on or one of its games is running.

**3.8.5**
- **Video → Fire TV:** Ads/Tracking now lists the TV's viewing recognition (ACR, which reports what's on your screen)
  and advertising ID, advised off, plus Special offers, Ad links, Media recommendations, Sneak Peek and Ambient
  Experience; Amazon lists Live Shopping, miniTV, Game hub and Kids+. They were hidden as parts of Fire OS. The guide
  explains what can't be done: the home screen's ads, Sponsored rows and placeholder tiles come from Amazon's home
  screen itself, and turning every ad package off didn't change them.

**3.8.4**
- **Video → Fire TV: Keep apps off** (on by default). Fire OS 8 turns some of its apps back on at every start (Alexa,
  and at times Silk Browser, Fubo and Push notifications), from inside the system, which nothing can stop without
  rooting the TV. Now, while Daisy's App runs, it checks your TVs every 2 minutes and turns off again whatever came
  back on (right after Apply's restart too), and Status says so. It never pops anything up on a TV that hasn't
  allowed this PC. Turned-off apps are also suspended, so they can't open or show notifications even when Fire OS
  turns them on.

**3.8.3**
- **Video → Fire TV:** the **Ad-blocking DNS** tweak is gone: it cut the TV off the internet. Connecting to a TV that
  has it puts the TV's Private DNS back as it was (a Pi-hole on your network does the same job for the TV).
- Apps are now **turned off** rather than removed: Fire OS 8 put removed apps back at the next restart, while
  turned-off ones stay off (and your own apps are never deleted). After **Apply** the TV restarts so the changes take
  effect, the tab connects again by itself, and it says which changes Fire OS undid (it turns Push notifications and
  Silk Browser back on at every start).
- **Status** (was *Done*): a line for each thing it does, with its time, a mark and what the TV answered, a heading
  and summary for each Apply; right-click to copy.
- The groups are in the order **Amazon**, **Ads/Tracking**, **Installed Apps**, **System Updates**; Fire OS's
  overlay packages no longer show among your apps.

**3.8.2**
- **Video → Fire TV:** a tick now means *on*: ticked apps stay or come back, unticked ones go, and **Apply** (in
  place of Remove Ticked and each app's Restore) makes the TV as ticked, saying how many it changes; it asks
  Confirm? before deleting one of your own apps. The ticks show the TV as it is (on a TV not changed yet, what's
  advised to go starts unticked).
- **No prompt on the TV?** When the TV doesn't answer for a minute, a small window walks through turning ADB
  Debugging off and on again on the TV, a step at a time, and its last step connects again so the prompt shows.

**3.8.0**
- **New: Video → Fire TV.** Debloats an Amazon Fire TV (any Fire OS model: Fire TV Stick 4K, 4K Max, Lite, Cube…; not
  the Vega OS Fire TV Stick 4K Select) over the network, without installing anything: **Find** looks for Fire TVs on
  your network (or type its IP address), the TV asks to allow this PC once, then its apps are listed by group (your
  apps, ads and tracking, Amazon's apps, system updates) with what's advised ticked: everything but Plex, F1 TV and
  YouTube TV (and the Appstore, which updates them). **Remove Ticked**, a **Restore** on each removed app, **Restore
  All**, and tweaks: an ad-blocking DNS (AdGuard) and faster animations. ADB Debugging must be on on the TV (its guide
  says how). Friends can use it the same way.

**3.7.0**
- **One widget code everywhere.** Button2Key Remote's pop-outs are now widgets like Performance's, Zabbix's,
  ForzaWheel's overlay and the Shaker's meters (Core's `Widget`): right-click one (or hold a finger on the space
  between its buttons) to drag it, stretch it from any edge (it keeps its ButtScreen's shape), set how solid it is,
  On top and Locked, Edit ButtScreen, Done, or close it. Their places carry over. Right-click menus say **Make Widget**
  everywhere, from one shared piece of code.
- **SimEffects → Shaker:** right-click the meters → **Make Widget** (as the pop-out icon). A new Settings → SimEffects
  → Shaker page sets the **Test level**, how strong the Test buttons play: 100% by default (they played at 60–80%).
- **AI:** a **Coding** bubble in the title bar while a session works, in its status colour (purple thinking, blue
  writing, orange working); a checkbox beside the usage bubble's leaves it out. **Module Docs** are sorted by name.
  Every module's title bar bubble uses Core's shared colours now.
- **Video → Recording:** a virtual webcam that was running when the app closed or restarted starts again by itself.
  Started that way, or by its shortcut or the tray, it has no sound (Discord keeps your microphone); the Start window
  still offers the game's sound, from Windows' main playback device (never the Communications one).

**3.6.1**
- **Logs say what the app pressed.** Every key or mouse button Button2Key (or Button2Key Remote) sends is logged in its
  log ("Sent key: Up"; at most 30 every 10 seconds, then a count), and every shortcut pressed, in its module's log
  ("Shortcut Controller 8 Button 1: ForzaWheel · Start / stop the emulator"), at the normal log level. So when force
  feedback drops in a game, the logs show whether Daisy's App typed or pressed anything just before.
- Closing the app no longer logs an error from the tray icon (a colour change queued as it closed).

**3.6.0**
- **A test build for the force feedback report.** No code changes since 3.5.6. The shortcut code was checked against
  3.4: it registers the same keys and buttons and does the same things, and nothing in the app types keys except
  Button2Key. Button2Key switches on by itself when a game on one of its profiles starts (with game switching on),
  and its "Forza Horizon" profile sends keys (arrows, Enter…) from the wheel and the Gladiator: switch it off after
  Forza has started, or untick its game switching, to test without it.

**3.5.6**
- **SimEffects → Arduino works with SimHub's sketch.** An Arduino set up with SimHub's Arduino setup now works as it
  is, with nothing to upload: Daisy's App speaks SimHub's protocol, the board says how many RGB LEDs it has and
  whether it has an 8×8 matrix, and a Shift strip's new **First LED** says where the shift lights start on its chain.
  The app finds out which sketch is on a board (SimHub's or DaisysSim) and shows only the settings that sketch uses.
  Close SimHub (or switch its Arduino off) while Daisy's App drives the board: only one program can use a COM port.
- **Status lights:** each board has a green / amber / red / grey light in the Arduinos window's list, beside its
  status, and on the tab's card. **Test** is greyed out while the board isn't connected (before, it silently did
  nothing).
- **Arduinos window:** the Data Pin is a drop-down; **Remove** sits beside **Add Arduino**, the same size, and works
  only with a board picked.

**3.5.5**
- **AI: tab keys as in a browser.** **Ctrl+T** opens a new tab, **Ctrl+W** closes the tab showing, and
  **Ctrl+Shift+T** opens the tab closed last again (in a new tab, or in the tab showing if that's a new one not started
  yet). They work wherever the focus is while the AI tab shows, and so does **Ctrl+F** (search) now.
- **AI remote tab's Claude Account box** (it came in 3.5.2): it shows when the PC at the other end is on 3.5.2 or
  later and has Claude accounts. Update both PCs if one is older.

**3.5.4**
- **Remote API in one place:** [API.md](API.md) describes everything other devices say to Daisy's App: remote
  control (AI sessions, their Claude account, Project and Module Docs, usage), module channels (Tools → Notepad) and
  Button2Key Remote. The guides link there instead of each describing their part. A new remote feature is an op or a
  channel there, on the shared code.
- **AI remote control:** `{op: "usage"}` gives the PC's plan usage without opening a session (for Daisy's App
  Mobile's Usage page).
- **Button2Key Remote's Android app** can be built into another app: Daisy's App Mobile now includes it as its
  Butt2Key module, from the same code. Inside it, the app's own updates are left out. Daisy's App Mobile 0.2 is on
  this release (`DaisysApp-Android-0.2.apk`).

**3.5.3**
- **SimEffects → Arduino** (new): your Arduinos, each on its COM port (listed by Windows' name for it), set up in
  the **Arduinos** window: add as many as you have, and for each one what's wired to it (its features), with their
  pins and settings, **Test** and **Remove**. Every board runs the same sketch, **DaisysSim** (**Open Sketch Folder**;
  it needs the FastLED library): the app tells it what's on it when it connects. Built so new kinds of feature (motor
  controllers, fans…) can be added as plugins later.
- **SimEffects → Notify** (new; shown while an Arduino has its lights): an **8×8 RGB matrix** shows the gear (R, N,
  1–9), blue at the shift point and flashing over-rev; a row of **8 or 16 RGB LEDs** are shift lights (green, yellow,
  red, all blue at the shift point, flashing over-rev; from one end or both ends to the middle). Colours, shift points
  (% of the redline) and a **Demo**; live previews of every light. Each car's **redline is found by itself**, as
  SimHub does: iRacing's own shift lights per car, else the highest RPM the car has held at full throttle once it's
  near the game's maximum, else the game's maximum; or your own for a car.
- **SimEffects → Fanatec** (new): the same shift lights on a Fanatec wheel's rev LEDs (the ClubSport Steering Wheel
  RS's nine), and the gear on the rim's display if it has one.
- **SimEffects:** the Shaker, Notify and Fanatec can follow the same game on the same port at once (one reader for
  them all).

**3.5.2**
- **AI:** a session open from another PC has the **Claude Account** box in its dashboard again: it lists that PC's
  Claude accounts, the one the session runs on there chosen, and picking another switches that session there, as if
  you were on that PC (only that session moves). A switch made on that PC shows here too. Both PCs need 3.5.2. A
  session on another PC that hadn't started yet no longer shows this PC's new-tab panel when it opens.

**3.5.1**
- **AI:** a new tab's **Module Docs** are named by their folder (*Delay*, *Notepad*…; *AudioTools/Tests* where two
  share a name), beside Project Docs. **Recently Closed** is a list like Previous Sessions (click one for Open or
  Remove), on one row with **Previous Sessions** (or a remote PC's **Remote Sessions**), each three rows high.
- **SimEffects → Shaker:** Forza Horizon's port is 8000 by default (a Forza Horizon profile still on 5300 moves to
  8000; set the same in the game's Data Out). The meters **pop out** as a widget (the icon at their top right), like
  Hardware → Performance's: placed and sized by dragging, with opacity and On top, kept open at the next start.
- **Widgets:** every widget in the app (Performance's graphs, Zabbix's, ForzaWheel's input overlay, the Shaker's
  meters) is now one piece of code in Core, so they all move, stretch and save the same way.

**3.5.0**
- **Settings → Shortcuts** (new, after General): every shortcut in the app in one list, a card per module: click one
  to change it, **Reset** puts back the one it came with, **Delete** unbinds it. One that another program has says so
  in red; one used twice (by two modules, say) says what else it does (both act). Behind it, every module's
  shortcuts are now one piece of code in Core, so they all work the same way: a key combination or a controller /
  wheel / button box button everywhere (the **Resizer** gets controller buttons too), every shortcut paused while
  you pick one in any module, and the same small window for setting them. The Shaker's **Level Wizard** keys are
  listed too, and only taken from other programs while the wizard is open.
- **Confirm? everywhere:** every button for something that can't be undone works the same way now (one piece of code
  in Core): the first click turns it into a red **Confirm?**, a second click within 4 seconds does it. The questions
  that popped up before go: deleting a Button2Key profile or removing a controller from one, a Forza Analysis session,
  ForzaWheel's Clear all, iRacing's kept races, benchmarks, Recording's Reset to the defaults, and in AI removing an
  account, a PC or a provider and deleting a previous session. The ones that said **Click to confirm** or **Click
  again to delete** (Audio's Reset delays, Reset levels, Reset speaker positions and Remove EQ, Hardware's Delete the
  log, the Resizer's and Mini Mirror's Delete) say Confirm? like the rest. Warnings worth reading stay questions
  (ending a Windows process, Realtime priority, closing an AI tab that's working, Storage's Delete now…).

**3.4.0**
- **AI:** a new tab's files to read first are now two boxes of tick boxes: **Project Docs**, the working folder's
  `.md` files (as before), and beside it **Module Docs**, the `README.md` files in its subfolders, each by its title
  (*Audio: Delay*, *Tools → Notepad*…), so a session can read just the guide of the module it's about. Module Docs is
  left out when the folder has none. A session started on another PC lists that PC's (it needs 3.4.0 too).

**3.3.4**
- **SimEffects → Shaker:** every shortcut here (volumes, on / off, the Level Wizard) can be a key by itself (an F-key,
  a number pad key…), as well as a key combination or a controller button. While the Level Wizard is open, the tab
  follows it as it happens: the levels and settings it changes show on the tab's sliders, and the effect it's on is
  outlined and bold in the list, with its meter and its column in the meters brighter.

**3.3.3**
- **Tools → Notepad:** **Add Server…** at the bottom of the host box (while this PC is the host) adds another PC
  with its address, port and passphrase, and connects to it straight away (it's added to Settings → AI → Remote
  control's list too, which the notepad uses).

**3.3.2**
- **SimEffects → Shaker:** effects are worked out wheel by wheel, and each device has a **Position**: all wheels,
  front, rear, a side, or one corner, so it feels only its wheels (a kerb under the front left wheel shakes the front,
  not the rear; a crash shakes the side it came from). New **Split** channels play a position's left wheels on the
  left channel and its right wheels on the right. Front / rear, side to side and four-corner rigs can all be set up
  (examples in the guide).

**3.3.1**
- **SimEffects → Shaker:** a device's volume slider and mute are now the device's own volume in Windows, as on the
  Audio tab: moving it changes the device straight away, and a change made in Windows shows on the slider (before,
  the slider only scaled the app's own sound, so a device turned down to 0 in Windows stayed silent while the app
  showed 80%). The slider shows Windows' volume when the app starts.

**3.3.0**
- **SimEffects → Shaker** (was Bass Shaker; its settings are kept): **Level Wizard**, beside Add Effect. A window
  above the game that goes through the profile's effects one at a time, to set each while you drive by shortcuts
  (keys or controller buttons, set on its first step): Previous / Next step, Level up / down, and if you like
  Frequency, Sensitivity, Threshold and Length up / down. A setting without a shortcut says so and keeps its slider.
  **Solo / All** plays only that effect, or every effect as it was with your changes, to feel it in context; closing
  it puts the effects' mutes back as they were.

**3.2.5**
- **Gaming → Button2Key:** a game starting while it's off now switches it on with the game's profile working straight
  away, also when that profile was already the chosen one (before, it did nothing until the Button2Key tab was opened).

**3.2.4**
- **SimEffects → Bass Shaker:** each device's sound is filtered to its own Low–High range and kept in by a limiter
  instead of being clipped, and knocks that come close together no longer jump, so no higher tones (heard as a pitch
  on speakers) go out, only the low ones a shaker moves with. The log says, for each device, the sound format Windows
  asks for and any gap in it.

**3.2.3**
- **SimEffects → Bass Shaker:** each effect has a level per device under **Plays On** (each device shown by its name
  only), with **Test** and **Remove** at the bottom right. A controller-icon button beside ON / OFF sets a shortcut
  for switching it on and off; the "Off" text beside it is gone. The profile picker and **New** moved to the top of the
  Profile card. **Dayton Audio BST-2** added to the transducers.

**3.2.2**
- **AI:** the Claude Account box follows the session showing: picking an account there changes only that session, and
  on a session on another account its meters show that account's usage (read with `/usage` in its folder when it's
  picked or starts) while this PC's usage details are hidden. A **⟳** on the Usage button reads the usage again.

**3.2.1**
- **AI:** each Claude Code session picks its own **Claude Account** (a new tab's drop-down between Host and
  Permissions, Claude Code's own sign-in chosen to start with, Add an account… last), so sessions on different accounts
  run side by side; the dashboard's Claude Account box switches only its session. A session on another account runs
  in that account's own folder (sessions, history, settings and skills still shared), so Claude Code's own sign-in is
  never changed, and its plan meters are that account's. Add an account… no longer switches Claude Code's sign-in.
  A new tab shows no dashboard until it starts. With another PC under Host, the drop-down lists that PC's accounts and
  the session starts there on the one picked; its Remote Sessions show each one's account (both PCs need 3.2.1; the
  protocol, with the account fields, is in the AI guide's "For client makers").

**3.2.0**
- **SimEffects** (new tab): SimHub's features, as they're needed. First, **Bass Shaker**: the game's telemetry
  played to bass shakers on your audio devices. Add a device and pick its transducer (ButtKicker, Dayton Audio,
  AuraSound, Clark Synthesis, a subwoofer…), which sets the frequencies it's sent; Left / Right / LFE for shakers
  sharing an amplifier. Effects (Crashes, Impacts, Curbs, Road Feel, Off-Road, Gear Shift, Wheel Slip, ABS, Rev
  Limiter, Engine) each with a volume, mute and settings, folded or open, dragged to reorder, a meter column each
  above them. A profile per game, with its own UDP port: Forza Horizon (5300), Forza Motorsport (5301), iRacing and
  ACC (shared memory, no port), picked by the game running. Master volume top right; every volume has shortcuts
  (keys or controller buttons) for up, down and mute.

**3.1.8**
- **Network → Zabbix:** the host groups share one grid again: each group is as wide as its hosts, so small groups sit
  side by side, and one with more hosts than a row has left fills the row and carries on in the next. **Alerts** stays
  first; drag a group by its name to move it. **Display Grid Size** (Settings → Network → Zabbix, beside Server):
  columns and rows (0 = automatic).
- **Tools → File Sync:** problems (in Recent Syncs, the sync's window and its card in the background) can be selected
  and copied, every one is listed, and each is written to the log as an error (as are folders Compare can't read).
  Recent Syncs lists a sync's problems under it. Comparing counts the folders and the files found on each side.
  "What a sync would do" is now **Sync Details**; "Recent syncs" is **Recent Syncs**.
- **Gaming → ForzaWheel:** the "Using it with Forza" block is gone (the steps are in its guide).

**3.1.7**
- **Tools → Terminal** (new): CMD, PowerShell and WSL sessions in tabs, each the real shell in Windows Terminal's
  own control, with Windows' console colours and font. **+** opens the default kind (Settings → Tools → Terminal),
  the arrow beside it any kind; right-click a tab to rename it; Ctrl+C / Ctrl+V or right-click copy and paste, as in
  the console. The tabs come back at the next start.

**3.1.6**
- **Gaming → Button2Key:** a watched game closing now switches Button2Key off however it was switched on (by hand,
  the shortcut, or on already when the app started), not only when the game had switched it on.

**3.1.5**
- **The tray icon** keeps its white flower and changes its background instead: red while a red bubble shows in the
  title bar, else green while a green one does, else the usual blue.
- **Tools → Notepad:** **Ctrl+Shift+Z** redoes what Ctrl+Z undid, as many steps back as were undone (as Ctrl+Y);
  typing something new ends it.

**3.1.4**
- **Tools → Notepad:** right-clicking a tab edits its name in place, as the app's own tabs do (Enter keeps it, Esc
  or clicking away doesn't); no window opens.

**3.1.3**
- **The tray icon** turns its flower green while a green bubble shows in the title bar (Button2Key, ForzaWheel,
  Button2Key Remote, Webcam), and white again when none does.
- **Tools → Notepad:** tabs are named **Notes 1**, **Notes 2**… rather than after their first line (a file's tab keeps
  the file's name). Right-click a tab → **Rename**: it's renamed on every PC.

**3.1.2**
- **Gaming → Button2Key:** a game starting now switches Button2Key **on** (with that game's profile) when it was off,
  and the game closing switches it off again, but only if the game switched it on: on or off by hand stays as set. Any
  profile can be picked by hand at any time. **Default** is an ordinary profile now: rename or delete it like any other.
- **Button2Key → on / off shortcut:** the controller button beside **On** (as in ForzaWheel) sets keys or a
  controller / button box button that switches Button2Key on and off from anywhere.

**3.1.1**
- **AI → Context** (above Pause, while it works): a small box to tell it more about what it's doing; it's read after
  the step it's on, and it carries on with it, without stopping.
- **Gaming → iRacing → Export** (between Sync and Import): the page as a web page to share, as it looks, with every
  table. **Import…** and **Settings…** are now **Import** and **Settings**.
- **Network → Zabbix:** hosts are boxed by host group, each headed by coloured counts of its hosts' statuses;
  **Alerts** comes first, with every host that has a problem or can't be reached, worst first; a host's page has
  **Hide Device** at the top right.

**3.1.0**
- **AI → a new tab:** **Host** (was Which AI?) lists **Local** and **PC (Remote)**; **Working Directory** (with its
  files to read first) comes right under the name; **Recently Closed** is a drop-down, beside **Previous Sessions**
  (with opening by id and Import under it); on another PC, **Remote Sessions** and **Remote Session Details**. Fewer
  explanations. The panel scrolls, so the box stays on screen on a short window.
- **AI → times** are whole seconds up to 60, then minutes (`5:05` rather than `305 s`), with no "s".
- **AI → the dashboard:** the status card's word (*Done*, *Ready*) sits level with the orb; Session has no **Allow
  Everything** (it's in Settings → AI; the Permissions box's *Don't ask* is the session's own) or **Process**; Usage's
  API price line is off unless **Show the API price in Usage** is on (Settings → AI). The chat box has no tooltip.

**3.0.6**
- **Tools → Notepad: tabs.** **+** (or Ctrl+T) adds a tab and **✕** closes one, on every PC: all the tabs are shared
  between your PCs like the text, and any PC can add or close them (3.0.5's note is the first tab).
- **Tools → Notepad: `---`** on a line of its own is drawn as a line across the page.
- **Tools → Notepad as Windows' app for text files:** Settings → Tools → Notepad, **Make default…** for the types
  ticked (`.txt`, `.log`, `.md`, `.ini`… ), finished in Windows' Default apps (Windows lets no program set it by
  itself); **Restore** takes it off them and helps put back the app each type had before. A file opened with it opens
  in a new tab, popped out; **Save** (or Ctrl+S) writes it back on that PC.

**3.0.5**
- **A notepad button** at the top right, after Update: it pops out Tools → Notepad, or brings its window to the front
  if it's out already. **Update** is now just its icon.

**3.0.4**
- **Video → Resizer:** the "Ways to apply a profile" card is gone (the pipe commands still work; they're in its guide).

**3.0.3**
- **Button2Key Remote for Android 1.1.4** (`Button2Key-Remote-1.1.4.apk` on this release; it updates itself from 1.1.0
  on): full screen's **✕** fades away a few seconds after you touch the screen; press and hold anywhere for 3 seconds
  and it fades back in for 5 seconds. A new PC's passphrase is hidden as it's typed (it showed until **Show the
  passphrase** was ticked and unticked).

**3.0.2**
- **AI → Activity:** the times by kind are in two columns (three each).
- **Tools → Notepad:** Copy and Cut copy plain text only, so pasting it elsewhere (the AI's box, say) brings no
  formatting or background.

**3.0.1**
- **Tools → Notepad:** no colours any more (other PCs' text is plain, and the Colours checkbox is gone; the status
  lists the PCs connected). **Pop out** (top right) puts it in a window of its own, in Alt+Tab; it opens popped out
  again at the next start if it was out when the app closed.
- **Fewer explanations:** Video → Resizer (the process watcher's note and the two lines about ways to apply a profile)
  and Video → Recording (the benchmark's and the encoder's lines; the encoder's still shows when there's none).

**3.0.0**
- **Tools → Notepad** (new): one note shared between your PCs. One Daisy's App hosts it (**This PC**) and the others
  pick it as their host; what's typed on any shows on all of them at once, and another PC's text is in its colour
  (**Colours** turns that off). Bold, Italic and Underline, the font and its size, Word wrap. It uses AI → Remote
  control's connection (its port, passphrase and list of PCs), so it needs no port of its own; typing while the host
  is away is kept and sent when it's back. See [its guide](src/Modules/Tools/Notepad/README.md).
- **Fewer explanations:** Hardware → Performance (under Processes, and Widgets' "None yet"), Video → Mini Mirror (the
  empty list's text, and the steps on the right: its header is now **Current Mini Mirrors**), Button2Key (the line
  under the on / off switch, a profile's empty games list, the games note; "No controllers detected"), ForzaWheel
  (Hush, Nothing muted, Start with a game, force feedback, the input overlay, the bindings' file), and Settings → AI's
  first six cards.
- **Settings pages:** Audio two cards by two (Signal options removed), Video → Mini Mirror two by two, Overlay with the
  overlay and the shortcuts side by side and Games under them, Network → Zabbix with Use Zabbix and Hosts side by side
  and the server under them.

**2.9.0**
- **Audio → Volume: Bluetooth.** A card above Apps shows the Bluetooth devices you pick with its gear (it lists every
  paired device), blue when connected and white when not, each with **Connect** / **Disconnect**.
- **Button2Key:** pick any profile at any time, on or off. A game now switches to its profile once, when it's first
  seen running (again only after it closes, or Button2Key is switched off and on); a profile picked by hand stays, and
  nothing switches to Default any more, at start or when a game closes. The option is now "Switch to a game's profile
  when the game starts".
- **AI: everything I've said.** A button in the search bar opens a window with this session's messages at the top and
  the whole project's at the bottom, with message and word counts, and **Ctrl+F**: every match marked and counted,
  next / previous, Match case, Whole word.
- **AI: a sound** when Claude asks you a question (or asks to go on); Settings → AI turns it off.
- **AI's Session box:** Export, ⧉ Sess ID and a red ✕ Process. **Activity**'s times are a line each; "Waiting for
  Claude" is Waiting, "The web" is Web Access, and Other Tools.

**2.8.2**
- **Button2Key Remote's tab:** the top card is **Status**, with the **ON / OFF** button before it and a joystick
  button on the right that opens a small window for the on / off shortcut (keys, or a controller or button box
  button); **Game Switching** (was Auto Launch: a game's BigButt while it runs) and **Titlebar Status** share a line.
  **From a template…** is now **Butt Wizard** (beside New ButtScreen only; it can add the game to the BigButt in use),
  **Link a ButtScreen…** is **Link2Butt**, Devices is **Remote Devices** with **Save** beside the passphrase, and the
  "A device shows its … ButtScreen" line is gone.
- Button2Key Remote's sizes: the **Dragon Touch NotePad X10** (800 × 1280) and the older **Dragon Touch X10** (10.6",
  768 × 1366).

**2.8.1**
- **Button2Key Remote: the template wizard** is now **ButtScreen Template**, a step at a time: the device first (so the
  layout suits it, held portrait or landscape), the template, its buttons as tiles to tick (in groups that open and
  close), then the theme with a picture of the ButtScreens as they'll be, and **Create**.
- **Button2Key Remote's editor**: **Show Text** under a button's label (off: only its icon shows); Colours is now
  **Style**, with **Titles**: **Show** or **Hide** every button's text at once, whatever each one says (green while it
  does). The themes have plain names: Slate, Coral, Magenta, Night Sky, Bronze, Racing Orange, Royal Purple, Steel
  Blue, Teal and Neon. Size lists the iPhones (a line per screen size), and a connected Pixel 10 Pro shows once, as
  Google Pixel 10 Pro. Some explanations are gone from the editor.

**2.8.0**
- **Button2Key Remote: templates.** **From a template…** (beside New ButtScreen, and under BigButts for a whole new
  BigButt with the game as its game) makes ButtScreens with a game's buttons already on them, each with its label, icon
  and keys: Forza Horizon 5, Forza Horizon 6, iRacing, Star Citizen, Elite Dangerous and Assetto Corsa Competizione
  are built in. A short wizard picks the template, then the groups and buttons you want (ticks, each group opening and
  closing); groups that fit share a ButtScreen, the rest go on the next, and you change them as you like after.
  Your own templates are JSON files: drop one in the templates folder or **Import…** it in Settings → Gaming →
  Button2Key Remote (where **Make it yours** copies a built-in one to change).
- Button2Key Remote: the "None in … yet" line under an empty BigButt's ButtScreens is gone.

**2.7.8**
- **Button2Key Remote: less text in the tab.** The checkboxes are now **Auto Launch** (a game's BigButt while it runs),
  **Titlebar Status** (the title bar bubble) and **Auto Enable B2KR** (switching it on with a game); pointing at one
  says what it does. The lines under the on / off switch, the BigButt in use and the games, and the ButtScreens'
  description, are gone.
- **Button2Key Remote for Android 1.1.3** (`Button2Key-Remote-1.1.3.apk` on this release; it updates itself from 1.1.0
  on): Find PCs on the network is now **Network Scan**.

**2.7.7**
- **Button2Key Remote: no BigButt is special any more.** Default was: it couldn't have games, or be renamed or
  deleted. Now any BigButt can, and when a game's BigButt closes, the one you picked before comes back. With no
  BigButts at all, devices are told there are none.
- **Button2Key Remote: clicking a ButtScreen's picture opens it in the editor** (a double-click before).
- **Button2Key Remote's editor: a Theme in Colours** colours the whole ButtScreen at once: Daisy's Derrière, Cheeky
  Peach, Bubble Butt, Full Moon, Junk in the Trunk, Badonkadonk, Gluteus Maximus, Plumber's Crack, Tushie Teal and Booty
  Call.
- **Button2Key Remote for Android 1.1.2** (`Button2Key-Remote-1.1.2.apk` on this release; 1.1.0 and later update
  themselves): the BigButts screen after connecting no longer turns the screen to landscape; it follows how the device
  is held until a ButtScreen shows.

**2.7.6**
- **Button2Key Remote: each BigButt has its own ButtScreens**, as a profile has its inputs: the right side shows the
  ButtScreens of the BigButt in use, and picking another shows its own. New ButtScreen (and Copy) put the new one in
  the BigButt in use. **Link a ButtScreen…** adds one of another BigButt's: the same ButtScreen, so a change to it shows
  in every BigButt it's in; a linked one has **Remove** (off this BigButt only) in place of Delete.
- **Button2Key Remote: Rename and Delete are beside New and Copy** under the BigButts list (for the one picked), and the
  note about Default is gone.
- **Button2Key Remote's editor: turning a ButtScreen between portrait and landscape swaps its columns and rows**, and
  turns its buttons with them.

**2.7.5**
- **Button2Key Remote: the BigButts come first**, above the BigButt in use (headed by its name), and **each BigButt's
  games are in the BigButts card**: pick one in the list to see and change its games.
- **Button2Key Remote switches itself on with a game**: while a BigButt's game is running it's switched on (if it was
  off), and off again when the game closes, if the game switched it on, as ForzaWheel's Start with a game. **Switch
  Button2Key Remote on while one of these games is running** (in BigButts) turns that off.
- **Button2Key Remote for Android 1.1.1** (`Button2Key-Remote-1.1.1.apk` on this release; 1.1.0 updates itself to it):
  right after connecting it shows the **BigButts** screen, every BigButt with its ButtScreens and the one in use
  marked, to pick the one to use now; **BigButts** at the top opens it any time. (Settings → Show the BigButts to pick
  from after connecting leaves it out.)

**2.7.4**
- **Button2Key Remote: the editor has Save & Close** at the top right (the line of tips is gone).
- **Button2Key Remote: every BigButt has Rename and Delete on its own row**, not only the one in use.
- **Button2Key Remote: Devices has a Save button** for the port and passphrase, and below it just **Active Devices**, a
  line each (name, Android version, address).
- **Button2Key Remote for Android 1.1.0** (`Button2Key-Remote-1.1.0.apk` on this release): the BigButts as a row of
  chips while connected, the one in use lit, a tap picks another; full screen keeps a border round the buttons, clear
  of the screen's rounded corners and camera (and a margin you choose); and it **updates itself**: Check for updates /
  Update on its main screen, and a check when it starts. (1.0.0 has to be updated by hand this once.)

**2.7.3**
- **Button2Key Remote for Android**, the first client app: your ButtScreens on a phone or tablet. Find PCs on the
  network or add one by **Name, IP Address, Port and Passphrase** (with **Test**); connected, it shows the PC's BigButt
  in use and follows it, swipes through its ButtScreens, presses with several fingers at once, picks another BigButt,
  and has **full screen** with a small Exit button in the corner you choose (Settings). It reconnects by itself. The APK
  is attached to this release (`Button2Key-Remote-1.0.0.apk`); see [its guide](clients/android/README.md).
- **Button2Key Remote: a Google Pixel 10 Pro size** in the editor's Size list (1280 × 2856), beside the phone and
  tablet shapes. (A device that connects is listed by itself too, with its own size.)

**2.7.2**
- **A blank white window fixes itself**: when the graphics card stops drawing the app's window (it can happen to every
  WPF app after Windows has run for a long time, or after a driver hiccup), the app notices within seconds and starts
  again drawn without the graphics card, saying so and how to fix the card (Win+Ctrl+Shift+B resets the graphics driver,
  or restart Windows). **Settings → General → Appearance → Draw without the graphics card** keeps it that way, and
  `--software` does it for one start.

**2.7.1**
- **Button2Key Remote: off to start with, and its on / off switch is the only one**: on, devices can connect and
  buttons do what they're set to; off, neither (Let devices connect is gone). A **shortcut** beside it (keys, or a
  controller / button box button) switches it on and off from anywhere, and a green **Button2Key Remote** bubble shows
  in the title bar while it's on.
- **Button2Key Remote: BigButts work as Button2Key's profiles** and the tab is laid out like Button2Key's: the BigButt
  in use with its ButtScreens (numbered, in the order a device goes through them) and its games, then the list of
  BigButts (New, Copy, Rename, Delete). Devices are told the BigButt in use with how many ButtScreens it has and which,
  in order, so they can move from one to the next.
- **Deleting a ButtScreen or a BigButt**: click **Delete**, then **Confirm?** (no question window). Every button that
  needs confirming works this way from now on (the README says so).

**2.7.0**
- **Gaming: Button2Key Remote, a new module** (a sub-tab of Gaming). **ButtScreens** are screens of buttons for a phone,
  tablet or PC, laid out on a grid: pressing a button does what a Button2Key input does (keys held, tapped, repeated or
  toggled, a long press, a macro, mouse movement, a program), or shows another ButtScreen. **BigButts** group
  ButtScreens (usually one per game) and the one in use follows the game running, as Button2Key's profiles do.
  - **The editor**: the ButtScreen's size (a device that has connected, common phone and tablet shapes, or pixels
    typed in; portrait or landscape), its grid and spacing, background and icon colours. Double-click a cell to add a
    button, drag it to move it, drag its corner to make it cover more cells (1×2, 2×2…); each button's label, icon,
    rounded or square corners, background, outline, font, size, bold and text colour, and what it does (Button2Key's
    own window). Saved as it changes, with Undo / Redo.
  - **Over 7,000 icons** (Material Design Icons) in one style, drawn in the ButtScreen's icon colour, with search; or
    a picture of your own on a button.
  - **Pop out** a ButtScreen to use it with the mouse or a touchscreen: it never takes the keyboard from the game, and
    can be made see-through, kept on top and locked in place; open ones come back at the next start.
  - **Devices connect** over the network with a passphrase (encrypted), find the PC by themselves, and get the
    ButtScreens, BigButts and icons, and again as they change. The Android app is next; the protocol is in the
    module's guide, so any client can be written.
- **Button2Key**: what an input does as it's pressed, held and let go is now its own part (`ActionRunner`), shared
  with Button2Key Remote; nothing changes in how it works.

**2.6.2**
- **Video - Mini Mirror: mirrors no longer show black on SDR monitors with Windows' colour management or Auto HDR.**
  Windows runs such a monitor in a 16-bit mode, and Mini Mirror took that to mean HDR pictures, while the capture still
  sent ordinary 8-bit ones: the HDR conversion then turned every picture black. Whether a picture is HDR now comes from
  the picture itself.
- **Video - Recording: the same fix** for recordings of such a monitor (it recorded through the HDR conversion too).
- **Video - Mini Mirror: more in the log**: the format pictures come in, the SDR white level when converting HDR, the
  brightness of each capture's first pictures, and 15 s after a mirror opens, the brightness of its picture and of each
  monitor's, so a black mirror shows whether the picture was black before it was drawn.

**2.6.1**
- **Video - Mini Mirror: a mirror stuck on the picture it started with comes to life**, on PCs where Windows' desktop
  duplication sends one picture and then nothing more. While a capture is quiet, Mini Mirror peeks at the monitor
  through GDI once a second: if the screen is changing but the capture sent nothing, it's set up again, and if that
  keeps happening the monitor is captured another way: an HDR monitor with Windows' 8-bit picture (as the SimHub plugin
  does), then, if that gets stuck too, through GDI (slower, at most 60 frames a second) until the app restarts. A
  really still screen is left alone.
- **Video - Mini Mirror: the Video log describes the PC** the first time it captures (Windows build, each GPU with its
  driver version, each monitor with its refresh rate and HDR, GPU scheduling, multiplane overlay and Windows' DirectX
  game settings), the first pictures each capture gets, what's in front when one gets stuck, and, 15 seconds after a
  mirror opens, how many pictures it drew and how many the capture brought, all with Normal logging.

**2.6.0**
- **AI: the plan's usage line at the top of the tab is gone**: it said again what the dashboard's Usage card shows
  (this 5 hours and this week, each with its countdown). **Usage** in the Claude Account box still opens the details
  there.
- **AI: a session on another PC shows that PC's plan usage**, not this one's: its dashboard's plan meters are the
  server's (with its account, and when its limit is reached), sent when the session opens and again as they change.
  The Claude Account box and the usage details (this PC's) don't show on its tab. Both PCs need 2.6.0 for the meters;
  with an older server they're left out, as before.
- **AI: the Claude Account box** lists the accounts by their names (the email in the tooltip), with **Usage** beside
  the list; the "Signed in as" line shows only when there's a problem.
- **AI: Add a PC / Edit…** (Settings → AI → Remote control): its boxes are **Name**, **IP Address**, **Port** and
  **Passphrase**, labels right against them, and **Test** is beside **Save**.

**2.5.1**
- **AI: the Claude Code box is now the Claude Account box**, and simpler: picking another account in its list switches
  to it at once (no Switch account button or question), **Usage details** is **Usage**, and Sign out, Add an account…
  and Check again are gone (accounts are added in Settings → AI → Accounts; after Sign in, or when the tab shows
  again with a problem, it checks by itself).

**2.5.0**
- **AI: more than one Claude account, and Switch account.** The Claude Code box (bottom right of the AI tab) has a
  list of your Claude accounts with the one in use, and **Switch account**, which asks which one Claude Code should
  use. Sessions here start on it with their next message (one that's working finishes its turn first), one waiting
  for a limit carries on at once, and the plan's usage is read again for it.
- **Settings → AI → Accounts:** the accounts kept here (each with a name of your own, its email and plan; ✕ to
  remove) and **Add an account…**, which asks what kind of account (Claude for now, ready for more), then signs in to
  another Claude account (a subscription or the Anthropic Console) and adds it. The account Claude Code is signed in
  to is added by itself. Each one's sign-in is kept encrypted for your Windows user; sessions, settings and history
  are shared by all of them.

**2.4.0**
- **AI → Remote control: more than one other PC.** Settings → AI → Remote control keeps a list of PCs to use the
  sessions of (**Add a PC…**, **Edit…**, ✕ to remove), each with a name of its own here, its address, port and
  passphrase, and **Test**. A new tab's **Which AI?** has a line for each, so you pick which PC to open a session on
  or start one on. The PC set up before carries on as the first in the list, and its tabs with it.

**2.3.1**
- **Gaming → ForzaWheel comes back as it was left.** Running when the app closed (for an update, say) starts it
  again at the next launch, and stopped stays stopped. (Button2Key's on / off already did: it's kept as it's switched.)
- **ForzaWheel: Start with a game.** A new block under Hush: a list of programs (typed, or picked with **Add a running
  program…**), and while one of them runs the emulator runs too: it starts when the game starts and stops when it
  closes, unless you started it yourself.

**2.3.0**
- **Video → Recording: a green Webcam bubble in the title bar while the virtual webcam runs** (red, *Webcam muted*,
  while it's muted; *Webcam: screen only* with the cameras off). The shortcuts window has a setting to leave it out.
- **The virtual webcam's shortcuts in one window** (the keyboard button beside Mute virtual webcam): start / stop the
  webcam, mute / unmute it, and **cameras off / on**, each a key combination or a controller / button box button
  (none to start for the first and last). They're in Settings → Video → Overlay too, and the tray menu.
- **Cameras off**: a button on the Record card (and a tray item and a shortcut) takes every camera off the picture,
  so the virtual webcam (and a recording) carries on with just the screen; press again to put them back. Cameras
  hidden by their own shortcut stay hidden; all are back on when the app restarts.

**2.2.1**
- **Video → Overlay: Medium's numbers sit right against their graphs.** The graphs stay in line with each other
  against the outer edge, and each row's numbers now end where its graph begins, rather than at the other edge.

**2.2.0**
- **Gaming → Joy2Key is now Button2Key**: its sub-tab, its Settings → General → Modules entry, its title bar bubble,
  tray menu and messages. Its profiles and settings carry on as they were (they keep their Joy2Key file names).
- **Button2Key: a profile's games are a list.** One profile can work with several games: each game is a line of its
  own with **×** to take it off, and a game is added by typing its program name and **Add** (or Enter), or with **Add a
  running program…**. It used to be one box of names separated by commas.

**2.1.4**
- **Video → Overlay: the Medium overlay lines up.** The numbers sit against one edge and the graphs against the
  other, so every row is in line on both sides however long its numbers are (the video memory's pushed its graph
  over). Video memory's and RAM's totals are in whole GB: 11.5 / 16 GB rather than 11.5 / 15.9 GB.

**2.1.3**
- **Video → Mini Mirror: a mirror that froze on its first picture comes back to life.** On some PCs Windows' screen
  capture can go quiet for good after its first frame. When no new frame has come for a couple of seconds, the capture
  is now set up again (waiting longer each time while the screen really is still), and the log says so. With
  Settings → General → Logging on Debug, the Video log also counts each minute's frames per monitor and per mirror.

**2.1.2**
- **AI: text pasted from Notepad is pasted as text.** Notepad copies rich text in its monospaced font, which the box
  took for code: a code block, in black on the dark code background. Now it's read as writing (and a code block
  pasted in has the box's colours).
- **AI: Claude's replies show when they were written**, in small type at their bottom right (with the date if it
  wasn't today).
- **Settings → AI: the cards in two columns**, three rows, with the preview under them the whole width.

**2.1.1**
- **Hardware → Performance: the Network column fills in.** It showed – everywhere until you signed out and back in
  after **Allow…**. Now **Allow…** (one administrator prompt) gives your account the rights to Windows' network trace
  directly, and the column works straight away, with no sign-out.

**2.1.0**
- **Hardware → Performance: a Network column in the process list**, like Task Manager's: each program's share of all
  the PC's network traffic, in %, with its Mbit/s when you point at it (a program's processes added up on its row).
  It reads Windows' network event trace, which needs the *Performance Log Users* group (as the Video tab's frame
  counter): **Allow…** under the list adds you once (an administrator prompt), and it works from your next sign-in.

**2.0.2**
- **AI: the plan bubble in the title bar** ("Claude 94%", or red at the limit) only shows while a Claude Code session
  is working; when none is, it goes.

**2.0.1**
- **AI: the session notes are one line.** The notes' turn after each request (CLAUDE.md, README.md) shows as
  *📝 Session notes brought up to date: CLAUDE.md, README.md ▸*; click it for what it did. It goes above the reply
  it follows, so a long reply (after a release, say) stays at the bottom instead of scrolling away.
- **AI: your requests are kept word for word** in `REQUESTS.md` in the session's folder, as part of the session
  notes, to search later.
- **AI: Allow Everything** in the dashboard turns red while it's on, in place of the red line under it.

**2.0.0**
- **Settings → General → Modules** (was Applets; the app says *module* throughout now): each module can be switched
  on or off **with its sub-modules**: Hardware's Performance, USB Monitor, Devices and Sensors; Audio's Volume, Levels
  and Delay; Video's Resizer, Mini Mirror, Overlay and Recording; Gaming's Joy2Key, ForzaWheel, Forza Analysis and
  iRacing; Network's Zabbix and Logs; Tools' File Sync, Disk Usage and Renamer. A switched-off sub-module isn't loaded
  at all (no sub-tab, no settings, nothing running). Switching off a module's last sub-module switches the module
  off; Recording needs the Overlay. Applies at the next start (**Restart now**).
- **Settings → General is laid out in rows:** **Startup and System Tray** beside **Updates** at the top, then
  Modules, then **Appearance**, **Notifications** and **Language** side by side. **Tab names** is gone: right-click a
  tab to rename it.
- **AI: a card's title is one line again.** A command without a description showed all its lines in the card's
  title, so the cards looked open; now its first line shows (with …), and the whole command is in the details.
- **For working on the code:** a map of every module and sub-module to its folder and guide (`CLAUDE.md`), and file
  lists in the Forza Analysis, File Sync and Renamer guides.

**1.11.10**
- **AI: Claude's questions show up.** When Claude asks you something (its multiple-choice questions), its card shows
  the questions with their options, a box for your own answer, and **Send** / **Skip**. Before, with **Allow
  everything** on, the question was answered for you, empty, and Claude said the question didn't come through.
- **AI: a notification when a session needs you.** A question, or a permission request, while you aren't looking at
  that tab (another tab, another program in front, or the window in the tray) shows a Windows notification with the
  tab's name; clicking it opens the window.

**1.11.9**
- **AI: Hide details at the bottom of the usage details**, so they close from where you finish reading them (as
  well as with **Hide usage** in the Claude Code box).

**1.11.8**
- **The app notes when its window stops responding.** If the window doesn't answer for 5 seconds, the log says so (and
  when it answers again); after 10 seconds it saves a dump of the app in the logs folder (`DaisysApp-hang-….dmp`,
  the newest two kept), which shows what it was busy with. For the white window some PCs got after the app had run a
  long time.
- **Hardware → Performance: the process list takes less of the app's time** on a PC with a program that reads
  windows aloud or controls them (UI Automation: screen readers, Voice Access and others): the list no longer
  describes every row and cell to it each second. That was half of what the window did while the list showed.
- **AI: remote control sends less.** A session's reply, sent on to the other PC as it's written, goes out in batches
  (a few a second) rather than as two small packets for every few words. The AI log notes how much each connection
  sent and received.

**1.11.7**
- **AI: the top of the tab takes far less room.** The Claude Code buttons (Sign in / out, How to install, Find
  claude.exe…, Check again) and **Usage details** are in a new **Claude Code** box at the bottom of the right column,
  with who's signed in. A problem with Claude Code shows as one line at the top that **✕** clears. The plan's line
  only shows when it has meters. Search stays beside the tabs.

**1.11.6**
- **AI: browse the other PC's folders** when starting a session there (remote control): **Browse…** beside *The
  folder there* shows its drives and your folders there, goes in and up, and **New folder…** makes one there. (Both
  PCs need this version.)

**1.11.5**
- **AI: the command cards start closed.** A command (the orange cards) shows only its title, what it's for, with ▸;
  click it to see the command line and what came back, and again to close it. Every card has the ▸ / ▾. A command
  it asks permission to run opens, so you can see it; a failed one stays closed, with its ✗.

**1.11.4**
- **AI: Pause, Stop and Send are stacked** at the right of the box (Send at the bottom), not side by side.

**1.11.3**
- **AI: closing a remote tab leaves the session running.** Closing the tab of a session on another PC only
  disconnects: it doesn't ask to stop it, and it carries on there. It's listed under **Recently closed** on a new tab
  (*on PC name*): **Open** connects to it again, if it's still open there, with its conversation and any question it's
  asking. (Or open it from **Its sessions**, as before.)

**1.11.2**
- **AI: reopen a closed tab.** A new tab lists **Recently closed** under its first line: the tabs you've closed, the
  newest at the top, from any folder. Click one and **Open**: the tab becomes it again, as it was (name, AI, folder,
  model, permissions, totals and the conversation), ready to carry on where you left off. **Remove** takes one off
  the list.

**1.11.1**
- **AI: carrying on after a limit works.** Claude Code reports your plan's limit as a message of its own
  (*You've hit your session limit · resets 9:20am (America/New_York)*), not an error, so it wasn't noticed. Now it is:
  the tab waits, and at the reset time it gave (a minute after, in this PC's time) it sends the carry-on message.
  Also when Claude Code ends at the limit.
- **AI: Pause.** Beside Stop while it works: it finishes the step it's on, then stops there; **Resume** tells it to
  carry on.
- **AI: a queue.** What you send while it's busy waits above the box and goes when it's done, one at a time (Send
  now or ✕ for each; Ctrl+Enter sends at once, as before).
- **AI: Permissions when a tab starts**, on the line with Name and Which AI?.
- **AI: how long each kind of step took**, under the activity ribbon (thinking, writing, reading, editing,
  running…).

**1.11.0**
- **AI: the box you write in is rich text.** The text starts at its top left (not the middle). Formatting pasted in
  is kept (Word, Outlook, web pages, editors, the conversation): headings, bold, italic, code, code blocks, lists,
  links and tables, and Ctrl+B / Ctrl+I as you type; it's sent as Markdown. **Images** can be pasted in (screenshots,
  copied images, image files) or dropped on it: they go with the message, and show in your bubble.
- **AI: Claude's text stands out.** It's at the left edge with an accent bar and a tint behind it; the tool cards and
  notes are indented under it (the thinking chips stay at the left). Your bubbles show their formatting.
- **AI: a new tab's start.** A **Name** box (Session 1, Session 2…) on the line with **Which AI?**; **Read first**,
  the folder's `.md` files to tick, sent ahead of the first message so the AI reads them before anything else; and
  **Previous Sessions** (the folder's, for Claude Code or a provider), three showing and scrolling for more: click one
  to **Open** or **Delete…** it.
- **AI: remote control (new).** Use the sessions on one PC from another: Settings → AI → Remote control, on both (one
  the server, with a port; the other the client, with that PC's address), with the same passphrase; everything between
  them is encrypted with it (AES-GCM). Then **Which AI? → Another PC** in a new tab: open a session running there, or
  start a new one there (which AI, the folder, read first). What it does shows on both PCs, and either can write to
  it, answer its questions or stop it.

**1.10.1**
- **Gaming → iRacing: import your history from the browser.** No OAuth client needed: Settings → Gaming → iRacing
  has the export script (**Copy the export script**) and its steps (paste it into the console on members-ng.iracing.com,
  signed in); **Import…** (on the tab or in Settings) reads what it downloads, `iracing_raw.json` (or `races_all.csv`
  with its history files). Every session comes in, practice and qualifying too, with iRating and safety rating before
  and after each race. Importing again updates what's kept; a sync carries on from it.
- **iRacing: more to look at.**
  - Filters for one **Track** (its retired versions too) or one **Car**, and for the kind of **Sessions** (races,
    qualifying, practice, every session).
  - **Time on track**: every session's laps (race, qualifying, practice), hours, tracks and cars, and laps at each
    track and in each car, stacked by kind.
  - The rating graphs are steps (a rating holds until it changes), start at your first race, follow the time chosen,
    and the safety rating's scale is in classes (R, D, C, B, A), read as *A 3.10*.
  - Syncing fetches every session too, not only races; hosted sessions get their category.

**1.10.0**
- **Gaming → iRacing (new module).** Every race of yours from iRacing's Data API, kept on this PC and summed up.
  - **Settings → Gaming → iRacing:** your iRacing email and password and your own OAuth client's ID and secret
    (iRacing's *password limited* sign-in; the secrets sent masked as iRacing asks and kept encrypted), with **Test
    sign-in**; hosted and league races too; syncing when the tab opens.
  - **Sync** fetches everything the first time (every race since you joined) and only what's new after that, waiting
    when iRacing's rate limit runs out; **Stop** keeps what was fetched.
  - **The tab:** your licences; filters (category, time, official only); tiles (races, wins, podiums, top 5s, poles,
    laps, laps led, km, hours, average start and finish, places gained, incidents, clean races, tracks, cars, series,
    iRating won, SoF…); a summary in words; graphs (races by category, how races ended, iRating and safety rating
    over time, races a month, a year of race days, when in the week you race, where you start and finish, places
    gained, incidents, most laps by track, most races by car and series, wins and podiums by track, your best tracks,
    iRating by car); records; more numbers (streaks, poles converted, median finish…); and tables of tracks, layouts,
    cars, classes, series, seasons, years, every race (with Find) and iRacing's own totals.
  - Settings → General → **Storage** lists its races (*iRacing races*).

**1.9.2**
- **AI: session notes.** Settings → AI → **Keep session notes**: when a request is done, the AI brings `CLAUDE.md`
  (and `README.md`, if it's out of date) in the session's folder up to date: what was asked, what it did, where things
  stand and what's next. So there's a record to pick the work up from if a session ends; Claude Code reads it when it
  starts, and the other providers are told to. A new session's folder, the first time, is `Documents\AI`.
- **AI: the status box keeps still.** The dashboard's "Working" / "Thinking" box keeps its height: what it's doing
  shows in two lines at most (the rest in its tooltip).

**1.9.1**
- **AI: search the conversations.** **🔍 Search** beside the session tabs (or **Ctrl+F**) finds words in what you
  said, the replies, or both, in this session or in every session on this PC (Claude Code's and the other providers'),
  older messages too. Click a result to go to it in its tab (opened if it isn't).
- **AI: allow everything.** Settings → AI's never-ask switch is now **Allow everything**, without a confirmation, and
  it can be switched on right where you're asked (**Always allow everything**, beside Allow all this session) or from
  a session's dashboard. Once it's on, nothing is asked again, in any session, with any AI.

**1.9.0**
- **Hardware → Performance: a program's processes are one row.** A browser's processes (one a tab) show as one row,
  for example **msedge (32)**, with their CPU, RAM, GPU, VRAM, disk and threads added up.
  - The arrow at its left (or a double-click, or → and ←) opens it, listing each process under it with its own
    figures. The main one comes first, in bold; it's also the PID the row shows.
  - It stays open until you close it.
  - On a group, End task ends all of them.
- **Settings → General → Storage:** what the app and its tools keep on disk, and cleaning it up.
  - Each kind is listed with its files, size and oldest date, and its folder: performance and sensor history, logs,
    USB monitor logs, driving sessions, AI conversations, EQ wizard runs, and downloaded updates.
  - Tick some and **Delete now…** deletes their files older than 7–365 days. **Do this by itself each day** keeps it
    that way.
  - Settings are never touched.

**1.8.0**
- **Claude Code is now AI, with more than Claude.** Each tab picks **which AI** when it starts:
  - **Claude Code** as before;
  - **any model with an OpenAI-compatible API**, through the module's own coding agent.

  Run them side by side, so when Claude's limit is reached you can carry on in another tab.
  - **Providers…** sets them up from presets: Google Gemini (free key from AI Studio), OpenAI, OpenRouter, Ollama or
    LM Studio on this PC, or a custom one. Each has its key (kept encrypted), model (Fetch models), context window,
    longest reply, temperature and extra instructions, and a Test button.
  - **The agent:**
    - reads, writes and edits files, lists and searches them, and runs PowerShell commands in the tab's folder;
    - asks first as the tab's permissions say (or not, with Never ask);
    - shows thinking;
    - `/compact` and `/clear`;
    - keeps the conversation, so the tab picks up after a restart.

    Everything shows as with Claude Code: the cards, permission questions, the context ring, tokens, the activity
    ribbon, the files changed. The tab shows the provider's name.
- **Carrying on after a limit** (Settings → AI, on to start with):
  - **Claude Code:** a session stopped by your plan's limit waits, with a countdown, then sends "Please continue
    where you left off." (which you can change) once the limit resets. Stop cancels the wait, and the wait survives a
    restart.
  - **Other providers:** rate limits are waited out and the request sent again.
- Your Claude Code tabs, sessions and settings carry over (`ClaudeCode.json` becomes `AI.json`), as does the tab's
  place. The old `modules\ClaudeCode` is removed.

**1.7.0**
- **Claude Code: never ask** (Settings → Claude Code → Permissions). "Never ask before Claude uses a tool
  (dangerously skip permissions)" runs every session in Claude Code's bypass mode, and allows anything that would
  still ask. It asks you to confirm when you switch it on, takes effect at once (running sessions too, and a question
  already showing is answered), and each session's dashboard says so in red while it's on.
- **Claude Code: how the conversation looks** (Settings → Claude Code), with a preview, and the open tabs follow at
  once:
  - **Colours**, each picked from a palette or typed as #RRGGBB, or left to follow the theme: the background, Claude's
    text, your messages and their text, code blocks and their text, and the box you write in and its text.
  - **Text**: the font, its size, line spacing, how wide it goes, the code font and its size, and the size of the tool
    cards and notes.
  - **The box you write in**: how many lines tall (it grows to twice that) and its text size.
  - **Back to the defaults**.

**1.6.0**
- **Claude Code: your plan's usage, and warnings before you run out.** The app keeps track of your Claude plan's
  limits while it runs, whether or not the tab is open. It asks Claude Code every 10 minutes (`/usage`, which uses
  none of your plan; every 3 minutes when you're close), and running sessions update it with each request.
  - **At the top of the tab:** each window (this 5 hours, this week) with a bar, how much is used, and a countdown to
    its reset.
  - **Usage details** open:
    - each window's bar, with a mark for how far through the window you are in time ("you're 5% of the way through it
      and have used 70%: faster than it lasts");
    - when it resets, as a day, a time and a countdown;
    - the pace: at this rate, when you'd reach 100% and how long that is before the reset, or how much you'd have used
      by the reset;
    - a chart of the last day, with the pace carried on to the reset;
    - what's been using it, as Claude Code reports it;
    - the warnings' settings.
  - **Windows notifications:**
    - when a window passes 80% and 95% (you can change both);
    - when the pace will reach the limit within the hour;
    - when the limit's reached, saying when it resets;
    - when a window you were close on has reset, so you know you can carry on.
  - **A title bar bubble:** amber ("Claude 87%") when you're close, red ("Claude: limit, back 2:40 AM") when you're
    out.
  - **The tray menu** shows both windows and their countdowns. The session dashboard's plan meters show the time to
    each reset.
- Modules can raise Windows notifications and colour their title bar bubbles. Core's API version is now 0.27, so
  modules from this release need this release's app.

**1.5.2**
- **Claude Code: easier to read.**
  - The box you write in is three times as tall: it grows to about twice that before it scrolls.
  - The text is bigger throughout, with more space between lines and paragraphs: Claude's replies 15.5 (were 13.5),
    code 14 (were 12–12.5), headings 20 and 17.5, and the tool cards, notes, permission questions and dashboard
    about a point and a half bigger.
  - Code blocks have more padding.

**1.5.1**
- **Hardware → Performance: right-click a process** for what Task Manager offers:
  - Switch to;
  - End task (or Del) and End process tree, trying as administrator when Windows won't let it be ended, and asking
    first for a part of Windows;
  - Set priority;
  - Open file location, Properties, Search online;
  - Copy name, PID or path;
  - History.
- **Claude Code: carry on with a session from anywhere.** In a new tab:
  - **By its id:** paste what Claude Code gave you when it closed (`claude --resume <id>`) and click Open. It's found
    on this PC, in the folder it worked in, with its conversation.
  - **From the web or your phone:** paste a claude.ai/code link or session id, and Claude Code brings it here
    (teleport).
  - **From another PC:** Session → Export… there, then Import a session file… here.

**1.5.0**
- **New: the Claude Code tab** (a first draft). It runs Claude Code sessions in tabs, signed in as Claude Code already
  is on this PC (your own account), so you can chat and let Claude read, edit and write files and run commands, as the
  `claude` command does.
  - **Tabs:** one per session, all able to run at once. Each tab has a dot showing what it's doing, blinking amber
    when it needs you. Click the name of the tab showing to rename it; the Claude Code session is renamed too. A new
    tab picks its folder, or carries on with a session saved there. A tab's conversation so far comes back when it's
    reopened.
  - **The conversation:** Claude's text streams in, then shows as Markdown. Each tool call is a card: edits as red and
    green lines, commands, results, to-do lists as checklists, agents' steps. Permission requests are answered with
    Allow, Allow all this session or Deny.
  - **A live dashboard:**
    - a status orb that breathes, ripples, spins or blinks by what Claude is doing;
    - its writing speed;
    - the turn's activity ribbon;
    - a context-window ring;
    - tokens by kind, and their cost at API prices;
    - your plan's 5-hour and weekly usage;
    - the files changed;
    - the session's model and permissions, which can be changed while it runs.
- The wrapper offers Claude Code too.

**1.4.0**
- **Two downloads: Daisy's App and the wrapper.** The wrapper (`Wrapper-Setup-1.4.0.exe`, about 2.5 MB, against Daisy's
  App's 46 MB) is the same program with no modules. The first time it starts it asks which tools you want (**Choose
  your tools**: every module, with what it is and its size) and downloads only those. **Settings → General → Add or
  remove tools…** changes them later. It runs on Microsoft's .NET 8 Desktop Runtime, which its installer gets if it's
  missing (that runtime is most of Daisy's App's size). When the wrapper updates, its tools are fetched for the new
  version too.
- Each release now also carries every module as a zip (`Module-<name>-1.4.0.zip`) and their list
  (`Modules-1.4.0.json`), built from the same source as Daisy's App. Which module goes in Daisy's App and which the
  wrapper offers is `src/Modules/modules.json`.
- **No more separate Joy2Key and Resizer installers** (1.1.68–1.3.0): those copies won't find updates. Install the
  wrapper and pick the tool instead (settings start fresh; Joy2Key's Export / Import moves profiles).

**1.3.0**
- **Title bar bubbles:** a green **ForzaWheel** bubble after the app's name and version while the ForzaWheel emulator
  runs, and a green **Joy2Key** bubble while Joy2Key is on with a profile in use. Each
  has a setting to leave it out: **Show ForzaWheel in the title bar while it's running** (under Start) and **Show
  Joy2Key in the title bar while a profile is in use** (under Joy2Key's on / off switch).
- **Video → Mini Mirror: a locked mirror stays put.** When a monitor went or the resolution changed (a 5120-wide
  screen switched to 2560 while the game wasn't running), mirrors past the narrower screen's edge were brought back on
  screen, and that new place was saved. Now a locked mirror is never moved: it keeps its saved place even off screen,
  Windows' own moves of it are undone, and it's where you put it when the wide screen is back. Unlocked mirrors are
  still brought back on screen.
- Core's API version is now 0.26 (TitleBadges), so modules from this release need this release's app.

**1.2.0**
- **New: Gaming → Forza Analysis** (a first draft): your driving sessions, analysed for how smoothly you use the
  brake and throttle, both going on and coming off.
  - Scores for brake application, brake release, throttle application, throttle release, steering, consistency and
    overall.
  - The time split: full throttle, part throttle, braking, both together, coasting.
  - The trace, with the brake zones shaded and problems marked. You can zoom and drag along it.
  - Every brake zone, and every throttle application, drawn over the others to compare. Brake zones can be lined up
    at the brake point or at the release.
  - Tables of each zone and throttle movement, with their times, smoothness, trail braking, coasting and notes. For
    example: let go in one go, pressed again while releasing, a spike then backing off, a slow build-up, a throttle
    stab, lifting on the way.
  - Tips from all of that.
  - Sessions can be named and deleted.
- **ForzaWheel's input overlay logs a session** while it shows (**Record a session log while it shows**, on to start
  with).
  - About 100 rows a second of the steering and pedals.
  - A session starts when something moves and ends when the overlay closes or after two minutes of nothing.
  - Saved as CSV files in `%LOCALAPPDATA%\DaisysApp\ForzaSessions\`.

**1.1.68**
- **Update button** at the right of the tab row: checks for a newer version and, if there is one, installs it and
  starts the app again (the quick update). Double-clicking the Settings tab no longer does this.
- **One-tool apps: Joy2Key and Resizer** can be shared on their own. Each release now also has
  `Joy2Key-Setup-1.1.68.exe` and `Resizer-Setup-1.1.68.exe`: the same program, named after the tool, with only that
  module beside it, so they carry none of the other modules' code. With one module the window is just its tab and
  Settings, no sub-tabs. Each has its own settings, logs, tray icon, install folder and updates, and runs alongside
  Daisy's App.
- **The app builds its tabs from the modules it finds.** Each module's DLL says what it is (`[Applet]`) and which tab
  it shares (`Group`); a shared tab is described once (`[assembly: TabGroup]`). Two or more modules of a group make one
  tab of sub-tabs; one on its own is a tab of its own. Daisy's App looks and works as before.
- **Modules split:** Joy2Key and ForzaWheel are each a module (`modules\Joy2Key`, `modules\ForzaWheel`; they were
  `modules\Gaming`), still the Gaming tab's two sub-tabs; the Resizer is a module again (`modules\Resizer`), still
  Video's first sub-tab. Settings, tab order and the sub-tab shown last are kept. Their logs are now `Joy2Key-…`,
  `ForzaWheel-…` and `Resizer-…`.
- **Smaller core:** the audio, Voicemeeter and hardware code (and NAudio) moved out of DaisysApp.Core into
  DaisysApp.Shared, which only the Audio, Hardware and Video modules bring. Core's API version is now 0.25, so modules
  from this release need this release's app.

**1.0.0**
- **Tools → File Sync:** a running sync is called **Sync** (its window and its heading), not Mirror or Mirroring. Its
  progress has a **speed graph** like Windows' copy dialog but more technical: the speed against the time since it
  started, with scales, the average as a dashed line, and readouts under it (speed, average, peak, time taken, bytes
  and items done, time left, problems). **Background** hides the window and shows the sync on the tab, just above
  Recent syncs: one line with its progress; click it for the graph, Pause and Stop; **Pop out** at its top right
  brings its window back.
- **Tools → Renamer:** the panels are in three columns, each closed to start: click a title to open it (it pushes the
  ones under it down). Hold a title and drag to move a panel anywhere, in any column; where they are is kept.

**0.66.0**
- **Gaming → Joy2Key:** controllers whose buttons, axes or hats the Windows joystick API misses now show and work: a
  Saitek / Logitech X-56 stick showed 1 button and 2 axes, and its throttle stopped at 32 of its 36 buttons. Each
  controller is also read through DirectInput where that sees more: up to 128 buttons, its axes when the joystick API
  found fewer than six, and up to four hats (Hat 2–4 are new inputs). Existing profiles and JoyToKey imports keep
  their inputs.

**0.65.0**
- **Gaming → ForzaWheel:** a **start / stop shortcut** for the emulator: the controller button beside **Start** opens a
  window to set it, a key combination or a controller / button box button. It works anywhere, in the game too, and does
  what Start does (Auto Hush included).

**0.64.0**
- **The setup wizard** runs in full after installing, and after that opens by itself only when a module is missing a
  setting it can't do without (flagged as required: today, Zabbix switched on but never set up or skipped), showing
  only those modules' steps; if nothing is missing it doesn't open, so it no longer runs after every update.
  **Settings → General → Run the setup wizard…** goes through every step from the beginning, whatever is set. (The
  Gaming permission to count frames is optional, so it's in the full wizard but never opens it by itself.)
- For module authors: `IApplet.SetupRequired` and `RequiredSetupPage` (DaisysApp.Core's API version is 0.24).

**0.63.0**
- **Gaming → ForzaWheel: input overlay.** The pedals' and wheel's last few seconds as racing telemetry traces
  (throttle, brake, clutch, handbrake and steering), with live bars and a turning wheel, on a see-through, resizable
  window that stays over the game and lets clicks through. Its block (above vJoy device): show it, Move / resize,
  Reset position, how many seconds of history, how dark the background, and which traces.

**0.62.0**
- **Gaming → ForzaWheel:** **Hush** is second in the left column, with Mute / Unmute above the devices, and
  **Auto Hush** (on to start with): starting the emulator mutes the bound devices for Forza and stopping it unmutes
  them, so Start is the only button. Every block but Emulator folds up and stays as left. The force feedback tuning
  line and its buttons are gone (Strength and Reverse stay; the tuning still comes with Import EmuWheel).
- **Gaming → Joy2Key:** switches to a game's profile while the game is **running** (not just in front), and to the
  **Default** profile when it closes, for the desktop (made blank if missing; it can't be deleted or renamed). A
  profile picked by hand stays until a game starts or closes.

**0.61.0**
- **Gaming → ForzaWheel, force feedback (important fix):** the wheel was thrown from side to side at full force. vJoy
  hands over a force as a 16-bit signed number in a 32-bit field without carrying its sign into the top half, and it
  was read as 32 bits, so every small push one way (say −100) became full force the other way (+65436, capped at the
  maximum). The forces (and the spring and damper coefficients and offsets, and the vibration offset) are now read as
  16 bits, as EmuWheel's vJoy wrapper reads them, and a force outside the game's range is dropped rather than sent.

**0.60.0**
- **Gaming → ForzaWheel:** **Import EmuWheel…** (Bindings file) reads Forza EmuWheel's `configuration.json` and makes
  its bindings ForzaWheel's: every controller's axes (with Inverted and Deadzone), buttons and d-pad, across as many
  controllers as it uses, and its force feedback tuning.
- Fixed the throttle, brake and clutch reaching Forza backwards: they were sent to vJoy reversed; now they're sent as
  how far they're pressed, as EmuWheel does. A pedal whose **Invert** was ticked to make up for it is flipped back once
  by itself, so Forza gets the same and the bars on the tab are right again.

**0.59.0**
- **Gaming → ForzaWheel: force feedback.** Forza's forces now reach the wheel (until now ForzaWheel didn't pass them
  on, so the wheel had only its own built-in effects, which felt weak): ported from Forza EmuWheel so it feels the
  same. The steering wheel is opened exclusively with auto-centre off while the emulator runs, and Forza's constant
  force, vibrations (engine and gear shifts), spring and damper are played on it with EmuWheel's tuning. A **Force
  feedback** card: on or off, **Strength** (100% = EmuWheel), **Reverse**, **Use EmuWheel's tuning…** (reads your
  EmuWheel configuration.json, for exactly the feel you had), **Default tuning**, **Test** and whether forces arrive.

**0.58.0**
- **Gaming → Joy2Key:** **On** / **Off** on each controller in a profile: off, its input is ignored and its
  assignments are kept, for testing without it. **Joy2Key on or off** (nothing sent, whatever the profile) is now at
  the top of the left column. **Export** saves every profile and Joy2Key's settings to a .zip, as a backup.
- **Gaming → WheelEmu is now ForzaWheel** (for Forza Horizon only; its settings move to `ForzaWheel.json` by
  themselves). The wheel buttons after X, Y, LB, RB and the stick clicks are numbered (Wheel button 11–16), as what
  each does is chosen in Forza; the Extra axes section is gone (Forza doesn't see them).

**0.57.0**
- **Gaming → WheelEmu, binding Steering** (it took axis Y at a touch and sat at +225°): DirectInput reports a device's
  axes centred until it sends its first report, and a Fanatec base sends one only when something changes, so touching
  the wheel made its unused pedal input (Y) jump from the middle to full, which **Set** took. Binding an axis now
  treats a device's first report as it waking, and once something moves it watches for **1.5 seconds** and takes the
  axis that travelled furthest (turn the wheel left and right; press a pedal and let it go), so a jump or a stuck
  axis can't win and a sensitive 1080° wheel isn't taken at a touch.
- Axis controls take only axes, and button and d-pad controls only buttons and hats.
- Steering **Sensitivity** (100–400%): Forza's wheel is 450°, so a 1080° wheel at 240% turns the car as far as the
  hands. **Set Steering again** after updating.

**0.56.0**
- **Gaming → WheelEmu, binding:** **Set** passes over every control already bound to something else (touching the
  wheel while binding a button no longer takes it), and Steering and the combined pedals take only an axis. Fixed
  Steering binding an axis that never moves (it showed *Steering +225°* and ignored the wheel): where each control
  rests is now taken from good readings only, where an unread device's axes counted as 0, so an axis that sits at
  full looked like it had just moved. Each axis's range is also read from the device rather than assumed. **Set
  Steering again** to replace a binding made before this.

**0.55.0**
- **Updates:** fixed the update that sometimes stopped at 0% or partway (51%…) and had to be killed. The updater
  wrote its progress from many threads at once, to a file the app was reading, and crashed when they collided
  ("Access to the path is denied", in Windows' event log); its progress is now written from one thread, retried if
  the file is busy and never fatal, and the app reads the file without blocking it. A download that stops receiving
  for 30 seconds (or drops) now carries on from where it got to, up to four tries. (The fix is in the updater, so it
  helps from the update after this one.)
- **Translations:** only English ships now; the Spanish, French and Portuguese files are removed (also from an
  existing install). Settings → General → Language still lists any language whose files are added.

**0.54.0**
- **Gaming → WheelEmu:** **Hush** works as EmuWheel's Hush.exe does, with nothing to install (HidHide is no longer
  used): it mutes each device for Forza only, through Windows' GameInput device settings, and shows which are muted;
  other games still see them, so there's no need to unmute.
- The vJoy device is told to Windows as a **racing wheel** with EmuWheel's layout (its `vjoy.reg`), and the bindings
  follow that layout, so Forza takes it for a wheel: steering X; throttle, brake and clutch Z, Rx and Ry; handbrake Rz;
  Menu, View, A and B buttons 1–4; wheel buttons 5–16; shift down and up 17 and 18; reverse and gears 1–7 19–26; the
  d-pad. The vJoy check includes it and **Set up vJoy device** writes it. Gears 8–10 and the separate handbrake and
  clutch buttons, telemetry, ANNA and photo mode rows are gone (Forza doesn't see them on a wheel: bind those
  actions to wheel buttons in Forza); buttons 27–128 and the extra axes stay, for other games.
- The bindings have a **picture** at the top for testing: the wheel turns with the steering, buttons, paddles and the
  d-pad light up, the pedals and handbrake fill and the shifter shows the gear. Steering and Pedals stay full width,
  the other groups are in two columns.

**0.53.0**
- **Gaming tab** (new): **Joy2Key** moved in as a sub-tab (its profiles and settings unchanged; updating moves its
  place among the tabs, and whether it was off, to Gaming), and **WheelEmu**, new, a wheel emulator like Forza
  EmuWheel: your wheel, pedals, shifter, handbrake and button boxes as one vJoy controller.
  - **Start** the emulator (or start it with Daisy's App); it reads the devices through DirectInput (8 axes,
    128 buttons and 4 hats each) and feeds the vJoy device.
  - **vJoy device** check: all 8 axes, 128 buttons, one 4-direction hat (vJoy's default has 8 buttons and a
    continuous hat) and force feedback; **Set up vJoy device** sets it all with vJoyConfig as administrator.
  - **Hush**: hides the real devices from the game with HidHide, Daisy's App still reading them; **Unmute** shows them.
  - **Bindings**: every control of the game's controller (steering, pedals or combined pedals, clutch, handbrake,
    shift up / down, gears 1–10 and reverse, A / B / X / Y, LB / RB, Start, View, stick clicks, page up / down, the
    d-pad, horn, look back, camera, rewind, telemetry, ANNA, photo mode, three extra axes and buttons 35–128): **Set**
    and press the real control, **+** for another, invert and deadzone for axes, live values; saved as JSON, with
    Save to file / Load from file. Force feedback to the wheel isn't passed through yet.

**0.52.0**
- **Hardware → USB Monitor / Devices:** the details page's explanation is now the first row of the property list,
  **Probable Device:** with a word or two for what it is (*UPS (CyberPower)*, *Keyboard and mouse (Logitech)*,
  *Unknown, most likely …*). Click the row to open the full explanation across the page's width; the page is back to
  its old size and header.

**0.51.0**
- **Hardware → USB Monitor / Devices:** a device's details page has **What it probably is** in its top right corner,
  in plain English: what kind of device it is and whose (from its USB class, the name it reports itself and its
  vendor ID); where it's plugged in, hub by hub back to the PC's port and which USB controller that is (on the
  motherboard, an extra controller chip, a USB card or a graphics card's USB-C); what else is on the same hub, so it
  can be found among many; and for a problem, what the failure means, its usual causes and which device that worked
  there it most likely is. It spots a big hub made of two hub chips, and a hub built into another device.

**0.50.0**
- **Video → Recording:** each camera in **Add Camera** has its own **Hide / show shortcut** (a key combination or a
  controller / button box button) that takes it off the recording and the virtual webcam and puts it back; cameras
  sharing a shortcut hide together. The webcam's mute shortcut can be set from a button beside **Mute virtual
  webcam**, and every Video shortcut (record, overlay, mode, benchmark, mute) now takes a controller button too.

**0.49.0**
- **Documentation:** each module's guide describes that module, and each tool's guide ends with a **Code** section
  (its files and what each does: added for Volume, Levels, Delay, Performance, USB Monitor, Sensors, Zabbix, Logs,
  Resizer, Mini Mirror and Overlay / Recording). The main README is about the app itself (install, using it,
  Settings → General, translations, files, updates, building) and links to the modules' guides instead of repeating
  them; the Voicemeeter notes moved to the Audio guide, and the version history to this file.

**0.48.0**
- The **notification bar** fades away and closes by itself after a message such as *Updated to version …* or *You're up
  to date*, after the time set in Settings → General → **Notifications** (8 seconds by default; or never). Problems,
  an update on offer and things in progress (checking, downloading, installing) stay until you close them.

**0.47.0**
- **Audio → Levels** and the **EQ Wizard**'s live view: in a quiet room the analyser no longer keeps turning itself up
  (it went on raising its gain by 0.5 dB a second, until the mic input's own hiss, often a hump near 17–20 kHz,
  filled the graph); it stops at about −50 dBFS, so quiet shows as quiet.

**0.46.0**
- **Audio → Levels:** with the Microphone card ticked, the analyser is live all the time the Levels page is on screen,
  test signal or not (the mic closes when you leave the page or hide the window).

**0.45.0**
- **Audio → Levels:** the analyser in the middle of the speaker map is always shown: greyed out with *No Microphone*
  while the Microphone card is unticked, empty (saying what it shows) until the test signal plays, live while it does.

**0.44.0**
- **Quick update:** double-click the **Settings** tab to update now: the newest version is downloaded, installed with
  no windows and no admin question (through a Task Scheduler task the installer sets up), and the app starts again on
  it by itself, without the setup wizard (unless it has something new). The first time, from 0.43 or earlier, Windows
  asks for admin approval once.

**0.43.0**
- **Audio → Levels:** a **Microphone** card under *Output device*: tick it to see what the mic hears while the test
  signal plays: its level, and a live spectrum analyser in the middle of the speaker map (in the listener's place),
  corrected for the mic with its **Calibration file** if ticked (the same file the EQ Wizard uses). Unticked, it shows
  nothing and the mic stays closed; it's off while a wizard is open. The map's middle 3 × 3 cells are kept free of
  speakers for it (the 16 around them are the speakers'; any saved in the middle move to the nearest free cell).

**0.42.0**
- **Tools → File Sync:** **Compare** and **Sync** (was Synchronize…) are at the top right, beside the saved syncs.
  Compare can be clicked once both folders are filled in, and Sync once a comparison has found something to do (the
  sync uses it). The sync's window lists what it's about to do with a tick each (copy new files, make folders, update,
  delete files, delete folders), to leave any of it out at the last moment. The saved syncs list starts on *Saved
  syncs*, with **New…** to name a sync; **Save as…** is available once it's named.

**0.41.0**
- **Tools → Renamer** (new), like Bulk Rename Utility: a folder's files (and folders, subfolders, hidden ones, by a
  mask) with a tick each, and Bulk Rename Utility's panels in its order: RegEx, Name, Replace, Case (with exceptions),
  Remove (first/last, from–to, characters, words, crop, digits, symbols, accents, trim…), Move / Copy, Add (prefix,
  insert, suffix, word space), Auto Date (modified, created, photo taken, today), Append Folder Name, Numbering
  (start, step, digits, decimal, hex, letters, Roman, per folder) and Extension. Every new name shows as you type, in
  red when it clashes or Windows won't take it. Renames swap and change case safely; **Undo** puts the last rename back.
- **Tools → File Sync:** **Compare by** is now ticks: name (always), size, date and time, contents, in any mix, e.g.
  name and size when times are wrong. **Compare** is green.

**0.40.0**
- **Tools** (new tab) with two sub-tabs:
  - **File Sync**, like FreeFileSync: a source and a destination side by side (browse, paste or pick a recent one;
    swap them), **Mirror** (the destination exactly like the source, extra files to the Recycle Bin) or **Update**
    (new and changed files, nothing deleted), compare by time and size or by contents, a Leave alone list.
    **Compare** lists what would happen; **Synchronize…** opens the sync's own window: what's about to happen (with
    warnings, e.g. an empty source), then progress (speed, time left, **Pause**, **Stop**) while the app stays free.
    Files are copied under a temporary name and swapped in, so a stopped sync leaves no half files. Saved syncs, also
    run from the tray.
  - **Disk Usage**, like WizTree: the folder tree largest first (any column sorts), file types, and a cushion-shaded
    treemap. **Fast scan** reads an NTFS drive's file table directly (as administrator: Windows asks), so a whole
    drive takes seconds (2.3 million entries in under 4 s here); other drives are read folder by folder with several
    threads. Open, show in Explorer, copy the path, scan a folder, or delete to the Recycle Bin.
- **Setup wizard:** **Back** is there on the last step too, and a double-click on **Next** no longer skips a step.
- Typing in drop-down boxes that take text (e.g. Resizer's program box) shows what's typed; it didn't before.
- Core: `ModuleTasks` (a module's job run in a second copy of the app, as administrator if needed).

**0.39.0**
- **Network** (new tab) with two sub-tabs: **Zabbix** (was a tab of its own) and **Logs** (was the last page of
  Settings); everything in them works as before, and their settings are kept. Settings → Network has Zabbix's page.
  Updating moves Zabbix's place among the tabs to Network; if Zabbix was switched off, Network is on (for Logs)
  with Zabbix switched off.
- **Zabbix** is switched off and on by itself now (it's part of the Network module): **Switch off Zabbix** in its
  setup step, or **Use Zabbix** in Settings → Network → Zabbix. Off, its sub-tab and widgets go and nothing is read.
- Settings → General → Logging **View** opens Network → Logs.

**0.38.0**
- **Zabbix** (new tab): your Zabbix server's hosts as a grid of boxes (reachable or not, CPU, memory, problems,
  uptime; a host that's only pinged shows its response time). Click one for its page: Performance-style tiles (CPU,
  memory, disks, network, temperatures, ping) opening the same history windows (live, or up to 30 days, with peaks,
  a summary and Export), **New graph** to put several values in one unit on one graph (values in other units are
  greyed out), problems, details and every item. Hosts, tiles, graphs and items can be widgets. The setup wizard
  asks for the server while it isn't set up (Test connection, Skip for now, or Switch off Zabbix). Read-only;
  Zabbix 5.0 and later.

**0.37.0**
- **Hardware → USB Monitor:** problem devices show **bold red**, with what the code means and the device they most
  likely are (matched against the devices known to have worked: the same port, hub, vendor and product, serial or
  container), in a new **Likely device** column, the details page and the logs. Right-click a column header to
  filter it (a tick box per value) or sort it; **Reset filters** clears them.
- **Hardware → Devices** (new): every USB device known, from the USB Monitor and Windows' own records, with last
  connected, disconnected and working (status bold red when disconnected or failing); double-click for details.

**0.36.0**
- **Video → Recording, cameras:** moving and resizing snap to the picture's edges and the other cameras' edges, and a
  resize snaps to another camera's height or width, so side-by-side cameras match exactly.
- **Mute virtual webcam:** a button, a tray item and a shortcut (a key combination or a controller / button box
  button; Ctrl+Alt+F8 to start). The webcam keeps running and shows a VIDEO MUTED card instead of the picture.

**0.35.0**
- **Video → Recording, cameras:** resizing keeps a camera's shape (right-click it to untick **Lock aspect**);
  right-click also has **Rotate 90° / 180° / 270°**, **Flip horizontal** and **Flip vertical**. Rounded corners start
  at 20%, and a new camera's box takes its picture's shape.
- **Shape:** record (and show on the virtual webcam) as captured or the middle of it in 32:9, 21:9, 16:9, 4:3 or
  9:16 portrait, e.g. 5120 × 1440 at 16:9 records 2560 × 1440; the camera layout shows that shape.
- **Overlay while recording:** Simple shows a solid deep-red light; Medium the time and file size; Advanced also
  the bit rate, frames written and dropped, and the recording's cost (video encoder, GPU for the conversion, CPU).

**0.34.0**
- **EQ Wizard, Hear the difference:** after a run, play your own music (chosen once and kept; **Reset** to pick
  another) on all the speakers while the new EQ switches on and off every few seconds (5 to start, on a slider),
  with the speaker levels left alone. Then **Keep EQ**, **Start again** with other options, or **Discard EQ**.

**0.33.0**
- **Audio → Levels:** the speaker that's playing counts down the seconds until the next one, on its tile (Auto-cycle)
  and on its row in the Level and EQ Wizards.
- **Live spectrum:** the Level Wizard has a graph of what the mic hears, and the EQ Wizard draws it under the
  speaker's curves while it measures (pink noise reads flat; it's only to watch).

**0.32.0**
- **Audio → Levels:** the speaker that's making sound turns green, fading smoothly from one speaker to the next as
  Auto-cycle steps through them (and as the wizards measure).
- **Mic AGC:** a mic whose automatic gain control is on and won't switch off is flagged as soon as it's picked, and
  the wizards won't run with it; the start-loud-then-drop check is stricter (6 dB).

**0.31.0**
- **Audio → Levels:** the wizards switch off the mic's automatic gain control (AGC) while measuring, where the
  driver allows, and put it back after. If a speaker still starts loud and then drops and stays down (AGC's
  signature, common in USB headset adapters), the run stops and says so instead of "Couldn't hear" or failing
  on a squeezed, wrong level.

**0.30.0**
- **Video → Recording, cameras:** each camera box has handles on its corners and sides to resize it from there, and
  **Alt** + drag on a handle crops the camera's picture at that edge (the picture stays put; drag back out, or
  **Reset the crop**, to undo). Recordings and the virtual webcam show the crop.

**0.29.0**
- **Video → Recording, cameras:** **Add Camera** on the Record card lays one or more webcams (up to four) over the
  picture: placed and sized on a canvas of the capture monitor at its own resolution, with rounded corners and
  mirroring. Recordings include them.
- **Virtual webcam:** **Start virtual webcam** shows the same picture, cameras and all, as *Daisy's App Camera*, for
  Discord, Teams, OBS or a browser (30 fps, fitted inside 1920×1080). Its sound: the game's playback device can be
  sent to a virtual cable (Voicemeeter's, VB-CABLE), whose other end Discord takes as its microphone. The installer
  registers the camera with Windows (softcam, MIT).
- **History:** every session's average graph has its own row; under it, the sessions listed beside the picked
  session's graph, with its average on one line and its other figures on the next.

**0.28.0**
- **Video → Recording:** **Performance** (was GPU, CPU and memory) stays on the left, as tall as **Record** and
  **Benchmark**, now stacked on the right. **History** (was Performance history) lists an app's sessions on the left,
  short (*10/9 7:19 PM - 13 min - 95 FPS*), beside the graphs; clicking one shows its graph with its other figures (1%
  and 0.1% lows, GPU load, top temperature) centred above it. Hovering over either graph shows the values there.

**0.27.0**
- **Level Wizard:** new **Match by** choice (in the wizard and Settings → Audio), **Full range** by default: full-range
  pink noise read across the whole spectrum, as the ear and an SPL meter hear it, so a speaker with weak bass (a small
  centre) is turned up to match. Before, it always matched on 500 Hz–2 kHz only (still there as **Voice band**, the
  cinema standard), which left such a centre sounding several dB quiet. After a successful run, **Close** reads
  **Close & Save**.

**0.26.0**
- **Audio:** the sub-tabs are now **Volume** (was Levels), **Levels** (was Tests) and **Delay**.
- **Level Wizard:** no more false "the microphone's level jumped" on the subwoofer (and rears) with longer measuring
  times. A steady sub's noise, mostly a few octaves at the very bottom that the room's resonances narrow further,
  naturally swings by 5–9 dB from one half second to the next (an SPL meter's one-second averaging hides it), more
  the longer it's measured. Each speaker is now judged in the band that's read (sounds outside it don't count); the
  sub on one-second slices, leaving out its loudest and softest. The wizard also catches noise suppression, which
  learns a steady sound and fades it by 10 dB or more after a second or two, and says so. The run log shows both.

**0.25.0**
- **Tray menu:** the tools of a tab with sub-tabs each get their own item at the top level (Resizer, Mini Mirror,
  Overlay, Recording), rather than a submenu inside Video's.
- **Video:** Gaming is now two sub-tabs: **Overlay** (Now and FPS overlay) and **Recording** (GPU, CPU and memory,
  Record, Benchmark, and Performance history); Settings → Video splits the same way. The squares use the whole width
  of the window, two to a row.

**0.24.0**
- **Audio → Tests, Level Wizard:** the louder speakers still come down to the softest, but when one would have to be cut
  by more than 10 dB, the softest is raised instead (and every speaker with it, so they stay matched) by up to a limit
  you set in Settings → Audio → **Level Wizard** (6 dB by default), before the others are cut further. Before, it raised
  them as far as it took. Speakers still too far apart are listed as out of range, with what to do.

**0.23.0**
- **Logs** moved from a tab of its own to the last page of Settings (after Video).
- **Settings:** every page uses the whole width of the window.
- **Performance:** the tiles are **RAM**, **VRAM**, **CPU Cores** and **Temps**. **Network Tests**' graph goes from 0 to
  50 ms; each host has a **Max** (50 ms) and a **Red for** time (15 s): an answer slower than its Max turns its line
  bold and red until it has been back under it that long. All of it, and the graph's top, is set in the card's gear.
  **Speed Test**'s scale reads 2.5 Gb, 1.8 Gb, 1.2 Gb, .6 Gb; the server and the data used moved from the card to an
  **Information** group at the bottom of its gear.

**0.22.0**
- **Video** (new tab) holds **Resizer**, **Mini Mirror** and **Gaming** as sub-tabs, and **Hardware** (new tab)
  **Performance**, **USB Monitor** and **Sensors**, each tool as it was; their settings pages are sub-tabs of Settings →
  Video and Settings → Hardware. Each tool keeps its settings, and the tabs' order, on/off state and last tab open move
  over by themselves. The installer removes the six old module folders.
- **Tabs:** drag one to move it, as in a browser: it follows the pointer and the others slide out of its way (no more
  press and hold).
- **Setup wizard:** runs after each update too (saying which version you're on, with **What's new**), and tools can
  add a step. **Gaming**'s, until Windows lets the app count frames: **Allow…**, then sign out and in (or restart),
  and whether to show the FPS overlay.
- **Gaming:** the FPS overlay is off on a new install. The tab is now squares, two to a row: Now, a new **GPU, CPU and
  memory** square (GPU load and video memory moved here from Now, with CPU and memory, and graphs of the last two
  minutes), FPS overlay, Record and Benchmark; **Performance history** (was Game history, now by **App**) stays under
  them, the whole width.
- **Logs:** only the Level column is coloured: errors and crashes red, warnings yellow, everything else green. Where
  the app started again without having logged a clean exit, a red row marks the spot, with when that run started and
  its last entry just below; **N improper shutdowns** selects each.
- **Audio Tools** is now just **Audio**, and **Joy 2 Key** is **Joy2Key**.
- **Speed Test** is off on a new install; when switched on it runs once a day by default, for 5 seconds each way.

**0.21.0**
- **Logging:** the app and every applet now keep a log, one file a day each (`DaisysApp-10-10-26.log`,
  `AudioTools-10-10-26.log`…) in `%LOCALAPPDATA%\DaisysApp\logs\`, deleted after 7 days. **Normal** records what they
  do (startup with each applet's time, devices, profiles, mirrors, recordings, wizards, settings changed, update
  checks) and every error; **Debug** (Settings → General → Logging) adds much more, including every exception thrown
  and every settings file saved. They replace `errors.log`. After an unexpected close, the next start notes it and
  copies in what Windows recorded about the crash (for a .NET crash, the error and where it happened).
- **Logs** (new tab): Daisy's App's logs (all applets merged, or one), Windows' Application, System and Setup logs, what
  Windows recorded about the app's crashes, any other Windows event log, and each WSL distribution's journal, each in
  its own tab (**Add**), remembered. Time range, level filter and search; the selected entry in full below. **Copy**
  (to the clipboard) and **Export…** (text, CSV, or a zip of every log file to send in).

**0.20.1**
- **Audio Tools:** a single jump in the mic's level (a noise in the room, a glitch) no longer stops the Level or EQ
  Wizard: that speaker is measured again, and the run stops only if it jumps all 3 times. The log has every half-second
  level of a rejected recording.
- **EQ Wizard:** a speaker that gets no filters says why: the range it was corrected over, and, for a small speaker,
  below which frequency it falls short of the target's bass (which the EQ doesn't boost). Fixed the EQ adding narrow
  cuts at the bottom of a speaker's range to undo the spill of a bass boost just above it.

**0.20.0**
- **Audio Tools:** the Level and EQ Wizards check that the mic's signal is real before trusting it, and stop with an
  explanation (putting the levels or EQ back) when it isn't: a quiet room recorded as digital silence, a steady test
  noise swinging by more than 10 dB, speakers still more than 3 dB apart after the last pass, or an EQ check that
  doesn't match the EQ. The diagnostics from 0.19.4 showed all of these: the mic's sound processing (noise
  suppression and echo cancellation) was removing the test noise, which 0.19.5's raw mode turns off.
- Both wizards show a warning when the mic can't be read raw.

**0.19.5**
- **Audio Tools:** the mic is opened in Windows' raw mode, without the sound card's noise suppression, automatic gain
  and echo cancellation, which made the Level and EQ Wizards' readings wrong on analog mic inputs (echo cancellation
  removes part of the test signal). If a mic can't give its raw signal, the status line says how to turn the
  processing off. On a stereo input the mic is read from the louder channel.
- **Level Wizard:** each speaker is measured for as long as Auto-cycle gives it (its seconds on the main screen)
  instead of always 2 seconds; every run is logged, and it has **Export diagnostics…** too.

**0.19.4**
- **Audio Tools, EQ Wizard:** every run is logged (settings, mic, the EQ as written, each recording and a table per
  speaker of what was heard, the response and the filters), and **Export diagnostics…** zips the last runs to send in.

**0.19.3**
- **Audio Tools, EQ Wizard:** no longer leaves speakers sounding thin. The target is now a proper in-room curve by
  default (the bass rising to +6 dB below about 150 Hz, the treble falling gently above 1 kHz) instead of flat, and
  only the narrow peaks in the bass are cut fully: the broad shape is cut by at most 3 dB, as a single mic position
  overstates the bass the room adds. Run the wizard again to replace an EQ made with 0.19.2 or earlier.

**0.19.2**
- **Performance:** the Network Tests and Speed Test graphs have a value scale and times, and show each line's value
  under the mouse; the "Last 5 minutes · top of the graph…" line under the pings is gone.
- **Joy 2 Key:** the input tiles are two lines (the input and what it does) and a little narrower.

**0.19.1**
- **Gaming:** the Advanced overlay (and the tab) shows the game's loaded upscaling and frame generation libraries and
  their versions (DLSS, DLSS Frame Gen, Ray Reconstruction, FSR, XeSS, Reflex). Settings → Gaming can switch on NVIDIA's
  own DLSS indicator, which shows the DLSS mode and render resolution in games.

**0.19**
- **Gaming → Benchmark:** measure a run of the game in front, for a set time or until it's stopped, started and stopped
  with a shortcut (Ctrl+Alt+F12) or from the tab. Each run is saved with an editable name; **Benchmarks…** shows a
  report for each, and compares runs of the same game and length side by side, with the differences and their frame
  rates on one graph.

**0.18**
- **Setup wizard:** runs once for each user, the first time the window opens after installing or updating: a welcome,
  then every tool with an on / off switch and a one-sentence description, dragged up and down to set the order of the
  tabs, then a summary (restarting if anything changed). Settings → General → Applets has **Run the setup wizard…**.
- Modules can now have their own first-run setup, run after the app's (none use it yet; see the Template's README).

**0.17.2**
- **Joy 2 Key:** the profile selected in the list is now the one in use (as in JoyToKey). Before, selecting a profile
  only showed it and the **Use this profile** button had to be clicked too, so a profile that was set up but not
  "chosen" sent nothing. On updating, the profile that was showing becomes the one in use.
- **Joy 2 Key:** the tab shows the last key it sent and when, and says when it's paused (while the tab is in front).
- **Joy 2 Key:** an error no longer stops it until the app restarts: it's logged and it carries on.

**0.17.1**
- **Tabs** can be put in any order: press and hold one, then drag it. (Settings stays last.)
- **Audio Tools → Levels:** how much a shortcut press changes the volume moved to Settings → Audio Tools.
- **Joy 2 Key:**
  - The left column stays put while the controllers on the right scroll: at its top the profile you're looking at
    (its games and options), then the profiles (with **Import**, which opens the JoyToKey import, next to **Delete**),
    then on / off and auto-switching.
  - Each controller's box can be folded up (the arrow next to the bin), and removing one always asks first.
  - The input tiles are half as wide.
  - **+ Add another key after it (makes a macro)** under the keys of an input, the quick way into a macro.
  - The JoyToKey import has a new step: which controller each of JoyToKey's numbered joysticks is, to check and
    change before anything's brought in.

**0.17**
- **Joy 2 Key:** macros. An input can play any number of keys one after another (**+ Add a key**, reorder with the
  arrows), each a single key or a combination, with the same pause between all of them (e.g. 0.5 seconds) or a pause
  set after each, once per press or over and over while it's held.

**0.16**
- New **Joy 2 Key** tab, a first draft of a JoyToKey replacement: profiles per game (switching with the game in
  front), a tile per button / axis direction / POV direction of each controller that lights up when it's used, and
  for each input keys (up to four together; held, tapped for a set time, repeated, toggled, or other keys on a long
  press), mouse movement, clicks and the wheel, running a program or switching profile. Right-click a keys box for
  every key by group (number pad, F13–F24, left / right modifiers, media, browser, mouse…). Xbox-style pads are read
  through XInput, numbered as JoyToKey numbers them. **Import from JoyToKey…** brings its `.cfg` profiles in, and
  lists what couldn't come across.

**0.15**
- **Audio Tools** now holds three tools on sub-tabs: **Levels** (was the Audio Levels tab), **Tests** (what was Audio
  Tools) and **Delay** (was the Audio Delay tab). Their settings and shortcuts are kept. Levels no longer has the
  explanation under its columns.

**0.14**
- **Performance widgets:** a history window's **Widget** button pops its graph out into a small window to keep anywhere
  on the screen: drag and stretch it, set its opacity, stay on top and time span; right-click to change it. A new
  **Widgets** card under Processes lists them, to change or delete.
- **Performance:** press and hold a tile to drag it to a new place; click a graph's scale to set its top (clocks now
  fit closer to the readings too: a 6.1 GHz CPU tops out at 7, not 10); on a PC with several graphics cards, pick which
  the GPU window graphs, each in its own colour; the history window's Summary is folded away until you click it.

**0.13**
- **Audio Leveler** is now called **Audio Tools** (its settings are kept).
- **Audio Levels:** playback devices, recording devices and a new **Apps** column (each program's own volume, as in
  the volume mixer) side by side. Click any name to give it volume up, volume down and mute shortcuts — keys or
  controller / wheel buttons — with a step you set (10 by default).
- **Mini Mirror groups:** name a set of mirrors (e.g. one game's), give the group a show / hide shortcut, and drag
  mirrors into it. New mirrors go at the top.
- **Performance:** the log is kept a year by default now (it's about 50 MB a year), or 2 years or forever; the tiles
  and live graphs pick up the last 10 minutes from it after a restart. The Speed Test graph has a fixed top (2,500
  Mbit/s by default, in its settings), Data used explains itself when you hover over it, and the Network Tests and Speed
  Test graphs are a third shorter.
- **Gaming:** **Browse Folder** (was Open the folder) and a **Settings** button beside it that opens Settings → Gaming at
  the recording options. Applets can now open their own Settings page.

**0.12**
- The tabs (and the Settings page's tabs) stay on one row however many there are, and scroll sideways when they don't
  fit: drag the bar under them or use the mouse wheel over them. The open tab is always scrolled into view.
- Settings save as soon as you change them, and now say so: a green **✓ Saved** appears beside the checkbox, option,
  list, slider or text box you changed, then fades.

**0.11**
- **Sensors**, a new tab: LibreHardwareMonitor's sensors (until now at the bottom of Performance) with their history
  windows, the setup guide and the sensor log, now with a legend in the history graphs. Settings → Sensors has the web
  server's address and the log. The connection to LibreHardwareMonitor is shared, so Performance's Temperatures tile
  still shows the CPU. Existing settings and sensor history carry over.
- **Rename any tab:** right-click it and type (Enter saves, Esc cancels), or Settings → General → Tab names.
- Performance: **Speed Test** shows download, upload and latency side by side, with the last test's time, server, data
  used and the next test aligned underneath; the caption under the graph is gone. **Storage** moved below Speed Test.

**0.10**
- **Gaming**, a new module:
  - **FPS overlay** over games: Simple (the frame rate), Medium (frame rate, frame time and video memory with small
    graphs) or Advanced (adds the 1% / 0.1% lows, GPU, CPU and memory, bigger graphs). Drag to move, drag a corner to
    scale, lock it so clicks go through; left or right justified; background colour and opacity; text colour.
  - **Recording** of a monitor, a region or a game to MP4 with the graphics card's encoder (NVENC, like the NVIDIA app),
    H.264, HEVC or AV1, in editable High / Medium / Low profiles (up to 500 Mbit/s); the PC's sound and optionally the
    microphone; SDR or HDR10 on HDR monitors.
  - **History:** each game's frame rates and hardware logged a second at a time, with per-game session graphs.
    Games are recognised by themselves and can be given friendly names.
  - Shortcuts for recording, showing the overlay and changing its mode.
  - Frame rates come from Windows' event tracing, like PresentMon: nothing is injected into games. Needs one-time
    membership of Windows' Performance Log Users group (the tab offers to add you).
- Building one module on its own (not the whole solution) now puts it in the app's Debug `modules` folder.

**0.9**
- **Modules:** each applet is now its own module, installed in its own folder under `modules\` next to the app with its
  translations and its README. The app loads every module it finds there (switch them on or off in Settings → General
  → Applets as before), so modules can be added without changing the rest. Shared code is in DaisysApp.Core.
- **Template** module: a hello-world example, installed but off, whose README is the guide to writing a module.
- Each applet's documentation moved from this README into its module's README (linked from its section here).

**0.8**
- **Languages:** the whole app is translatable, with Spanish, French and Portuguese included. Pick one in Settings →
  General → Language. Translations are plain JSON files in each module's `lang` folder, so anyone can add a language.
- Update banner: "Running version" instead of "You have".
- Performance: **Speed Test** uses the nearest speedtest.net server (Cloudflare's had started refusing with "too many
  requests"), falling back to Cloudflare. Click a host in **Network Tests** to highlight its line in the graph.
- The tab strips wrap onto a second row when the tab names don't fit.

**0.7.3**
- Performance: fixed games stuttering while the Performance tab was open (even minimized, and with the network cards
  off). Since 0.7.1 the process list grew to match the taller side column, showing about three times as many rows,
  all redrawn every second, which doubled the app's CPU use. It's back to its 0.7 height.

**0.7.2**
- Performance: **Network Tests** and **Speed Test** each have an on/off checkbox; off, the card dims and sends nothing
  at all.
- **Speed Test** has its own gear: schedule (every 5 minutes to once a day), test length from 1 second (timed from when
  data starts arriving) and orange / red warning levels for download, upload and latency. A test fails, red, after 10
  seconds without data or an answer, and failures are kept in the history.

**0.7.1**
- Audio Levels: click a volume's number to set it to 100.
- Performance: **Network tests** (ping each host once a second, graphed; hosts set with the gear) and **Speed test**
  (download and upload on a schedule, every 10 minutes by default, graphed over 24 hours) between Storage and System.

**0.7**
- Audio Leveler: **EQ Wizard**. Measures each speaker's response with a mic (with its calibration file, e.g. the
  iMM-6's) and sets a per-speaker EQ, in Voicemeeter's bus EQ or through Equalizer APO. Levels files now keep the EQ
  too.

**0.6.4**
- Mini Mirror: fixed a crash a few seconds after creating a mirror on an HDR display (the HDR capture call was made
  with bad arguments). Mirrors that were saved also crashed the app at every launch.
- Mini Mirror can no longer stop the app from opening: if screen capture crashed the last run, the mirrors aren't
  started (and HDR conversion is switched off) until you click **Start mirrors** on the Mini Mirror page.
- Error log: Settings → General → Files → **Error log** opens it. It now also records errors on background threads,
  and a note when the app closed unexpectedly last time.

**0.6.3**
- Performance is the first tab and USB Monitor the second.

**0.6.2**
- Performance: warning levels — tiles turn orange / red, over-limit processes are highlighted, levels set from each
  history window's **Warnings** button and the process list's gear (with the list's refresh rate, down to 0.5 s);
  levels drawn on the graphs; CPU cores tile moved to the start of the second row; legends back on the graph's title
  line; process groups indented; fixed the process list not keeping its sort order (it looked frozen).

**0.6.1**
- Performance: processes split into Apps and Background processes; RAM / VRAM columns; GPU engine column; centred
  headers; Storage above System; the Disk tile shows the busiest disk (an average over all disks hid one disk being
  flat out); history windows: clickable legend highlights a line, CPU and GPU power on one graph, the summary always
  in view, a Close button.
- Performance: every LibreHardwareMonitor sensor in a **Hardware sensors** section (grouped by hardware, filtered by
  kind, value / min / max, history per sensor or per piece of hardware); temperatures, fans and power logged; a **Get
  more sensor data…** banner and setup guide when it isn't running; its address in Settings → Performance.

**0.6.0**
- New **Performance** applet: live tiles for CPU, GPU, memory, video memory, disk, network, temperatures and CPU
  cores; process list; system and storage details; a background log with history windows (date ranges, peaks,
  summary, busiest processes, CSV export); CPU temperature from LibreHardwareMonitor, GPU sensors from NVIDIA's driver.
- Mini Mirror: fixed an error that could appear while picking a region.

**0.5.0**
- New **Audio Levels** applet: a live volume slider and mute for every playback and recording device.

**0.4.0**
- Audio Leveler: the speaker map is a grid (5 × 5 by default, set in Settings → Audio Leveler) and speakers can be
  dragged anywhere on it to match the room, saved per device; the microphone is chosen in the wizard (the Microphone
  card is gone from the page); **Auto-level…** is now **Level Wizard**; Load / Save / Reset levels are icon buttons.
- Mini Mirror: **Ctrl+Shift+F8** starts a new mirror without leaving the game (the selection never takes the focus,
  so games don't pause); HDR monitors are converted to SDR so mirrors aren't washed out.
- The window title shows the version (Daisy's App v0.4).
- Global shortcuts no longer use a hidden window (which could take the focus from a game).

**0.3.0**
- New **Resizer** applet, ported from Resize Rabbit: window size/position profiles and groups, global shortcuts,
  tray menu, script / Stream Deck pipe (same name as Resize Rabbit's), process watcher, import from Resize Rabbit and
  Resize Raccoon.
- New **Mini Mirror** applet, ported from the MiniMirror SimHub plugin (no SimHub needed): live always-on-top mirrors of
  any screen region (rectangle or circle, across monitors), window size and zoom, opacity, frame rate, lock,
  click-through, duplicate, Alt-drag snapping, show / hide shortcuts that can be a keyboard combination or a wheel /
  controller button, tray menu, optional hiding from screen capture, import from the SimHub plugin.
- Applets can add their own submenu to the tray icon's menu.
- Global shortcut handling (and the shortcut box, now with controller buttons) moved to `Shared/Hotkeys/`.

**0.2.2**
- Applets: each applet lives in its own folder under `src/DaisysApp/Applets/`, is found automatically, and can be
  switched on or off in Settings → General → **Applets** (with **Restart now**). Code shared between applets moved to
  `src/DaisysApp/Shared/`.

**0.2.1**
- Settings: **General** is the first page, with **Updates** second; tool pages follow in tab order.
- Audio Leveler: **Save levels… / Load levels…**.
- Audio Delay: **Save delays… / Load delays…**.

**0.2.0** — first release of the combined app
- Shell: tabs (Audio Leveler, Audio Delay, USB Monitor, Settings), system tray, start at sign-in, dark/light/system
  theme, GitHub auto-update.
- Audio Leveler (from MCAL): levels stored in Voicemeeter's bus EQ (persist without the app), auto-level wizard
  (Baseline / Leveling / Verifying, 10 dB cut cap, subwoofer handling, live readings, mic clipping recovery), mic level
  control, full speaker names with Voicemeeter **Out** channels, Voicemeeter check banner.
- Audio Delay (new): syncs two Voicemeeter outputs with output delay, including virtual/VBAN outputs.
- USB Monitor (from USB Mon): newest first, Status column third, Connected/Disconnected, one-page device details,
  resizable columns.
