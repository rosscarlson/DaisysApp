# Daisy's App

**Version 4.35.1** · [Download the latest release](https://github.com/rosscarlson/DaisysApp/releases/latest) · [What's new](CHANGELOG.md)

A multitool app for Windows: one window of small tools, each on its own tab: hardware monitoring, audio levels and
EQ, window and screen tools, recording, network monitoring, file tools, controller mapping and racing, and AI coding
sessions. Each tab is a **module** the app loads from its `modules` folder, with its own guide; switch any of them off
and it isn't loaded at all. Some modules hold several tools, each on its own sub-tab. There are two downloads: **Daisy's App**, with every module, and the small **[wrapper](#the-wrapper)**, which asks which
tools you want and downloads only those.

![Daisy's App](docs/screenshot.png)

**Other devices** (another PC, Daisy's App Mobile on Android, Button2Key Remote's app) use it over the network
through one remote API, described in [API.md](API.md).

**This README is about the app itself.** What each module does, and how its code works, is in its own guide (below),
so the two never say the same thing twice.

## The modules

| Tab | Its tools | Guide |
|---|---|---|
| Hardware | Performance · USB Monitor · Devices · Sensors · GPU Assign | [src/Modules/Hardware](src/Modules/Hardware/README.md) |
| Audio | Volume · Levels · Delay · Noise | [src/Modules/AudioTools](src/Modules/AudioTools/README.md) |
| Video | Resizer ([its own module](src/Modules/Resizer/README.md)) · Mini Mirror · Overlay · Recording | [src/Modules/Video](src/Modules/Video/README.md) |
| Network | Zabbix | [src/Modules/Network](src/Modules/Network/README.md) |
| HA | Your Home Assistant's devices by area, floor or type, laid out as Zabbix's hosts, with quick toggles, a window per device for full control (brightness, colour, position, temperature, volume…), shortcuts for anything that switches or has a level, and devices hidden or shown again | [src/Modules/HomeAssistant](src/Modules/HomeAssistant/README.md) |
| Plex | Your Plex Media Server's admin tools: who's watching and how (Direct Play, Direct Stream or Transcode and why; Stop), the server's state and what's wrong with it, its libraries (scan, refresh, empty trash) and maintenance jobs, its logs' errors and caches; its database checked, repaired and backed up on a schedule in Windows' Task Scheduler (which runs without the app), and restored; a 4K / HDR / Dolby Vision banner on many posters at once, and off again; Tautulli's statistics, history and users; and Scanner: titles with more than one file (deleted from the disk), what each show, season or movie takes, and whole shows or seasons made smaller with FFmpeg on the graphics card | [src/Modules/Plex](src/Modules/Plex/README.md) |
| Tools | File Sync · Disk Usage · DiskMark · Renamer · Notepad · Terminal · Screen · Keyboard · Downloader | [src/Modules/Tools](src/Modules/Tools/README.md) |
| Gaming | Button2Key (controller buttons to keys, mouse and macros, a profile per game), Button2Key Remote (ButtScreens: screens of buttons on your phone, tablet or PC, or popped out here, that do what Button2Key's inputs do, in BigButts per game, started from templates for Forza Horizon, iRacing, Star Citizen, Elite Dangerous and ACC; with an [Android app](clients/android/README.md)), ForzaWheel (wheel, pedals, shifter and button boxes as one vJoy wheel for Forza Horizon), iRacing (your iRacing history, imported from a browser export or synced from its Data API, in numbers and graphs), Devices (every game controller Windows lists, its number watched against profiles of the orders you know, with an alert to save a new one when none matches, a live picture of each one's input, and its axes calibrated in Windows, min, centre and max, as Heusinkveld's DIView does, by hand or found as you move them, as a much better joy.cpl) and RGB (your motherboard's, fans', RAM's and graphics card's lights: an effect each, or all off, without the makers' programs), each its own module | [src/Modules/Gaming](src/Modules/Gaming/README.md): [Button2Key](src/Modules/Joy2Key/README.md), [Button2Key Remote](src/Modules/Butt2KeyRemote/README.md), [ForzaWheel](src/Modules/ForzaWheel/README.md), [iRacing](src/Modules/iRacing/README.md), [Devices](src/Modules/GameDevices/README.md), [RGB](src/Modules/Rgb/README.md) |
| SimEffects | Shaker: your racing game's telemetry (Forza Horizon, Forza Motorsport, iRacing, Assetto Corsa, ACC, AC EVO) played to bass shakers on your audio devices, effect by effect, with per-device and per-effect volumes, meters and shortcuts; Arduino: your Arduinos (with SimHub's sketch as it is, or Daisy's App's own) and what's wired to them, with Notify (an 8×8 gear matrix and RGB shift lights, each car's redline learned); Wheel: a Fanatec or Moza wheel's rev LEDs as shift lights; AmbiLight: what's on your displays on Govee lights behind them, zone by zone; Input Overlay: your pedals, wheel and speed over the game, from its telemetry or your devices, and (iRacing) a radar of the cars round you; Analysis: every lap kept by game, track, car and class in all of those games, with best laps, and each race analysed for smooth braking and throttle, laps compared with yours or someone else's (shared on Daisy's Server, everyone's searchable), contact found and what each habit costs a lap (SimHub's features, as they're needed); Recordings: a session's telemetry and video recorded, then played back as if the game were running, to tune the effects while watching; Profiles: one profile per game for all of them, the game read once and every tool's settings switched with it | [src/Modules/SimEffects](src/Modules/SimEffects/README.md) |
| Support | Network Tools, for a connection that's flaky: Connection (adapter, Wi-Fi link, public address, error counters), Ping (router, DNS servers and more, live and logged, loss, jitter and outages), Speed Test (now or on a schedule, logged), Traceroute (a table with names, loss and places, and a map; a hop's details on a double-click), Wi-Fi (the networks around you by channel and signal, from the adapter you pick), Port Scan (open ports, what each is, a link to more, a closer look on a double-click), Network Scan (every device on a subnet, asleep phones too, grouped by what it is: network, computers, phones and tablets, Alexa, TV and media, smart home…, with a search; a click opens its details, with what Zabbix and Home Assistant know of it beside them), Host Scan (everything about one device: what it is, its system, its services and what's worth fixing; Deep Scan finds a site's real address behind a CDN) and Events (drops, disconnects, address and Wi-Fi changes); Ping and Speed Test make widgets. Stress Tests: CPU (single-core, multi-core, AVX), memory (bandwidth, latency, integrity), storage, GPU (3D, compute, VRAM) and video (encode, decode) tests, and all at once, that score the PC and check their work so a run shows what breaks; Standard or Maximum logging, a run that crashed found at the next start, every run kept and exported, and two runs (or another PC's) compared in a report. Logs: Daisy's App's own logs, Windows' event logs and WSL's. Process Analyzer: every running program checked against a database of known ones (kept in step with Daisy's Server's, or exported and merged), suggesting the ones that are risky, likely unnecessary or busier than they should be, with each one's details and history. Tools: buttons for Windows' resets and admin jobs | [src/Modules/Support](src/Modules/Support/README.md): [Network Tools](src/Modules/Support/Networking/README.md), [Stress Tests](src/Modules/Support/StressTests/README.md), [Process Analyzer](src/Modules/Support/ProcessAnalyzer/README.md) |
| Music | Tracker: a song split into its instruments (vocals, guitar, piano, bass, drums and the rest) on the CPU or an NVIDIA GPU, each turned up, down, muted or soloed, slowed down or sped up in the same key, transposed, tuned and a part looped, to play along with | [src/Modules/Music](src/Modules/Music/README.md) |
| AI | AI sessions in tabs, side by side: Claude Code (your own sign-in, or another of your Claude accounts, picked for each session), Gemini on your Google AI plan (Google's Antigravity CLI), or Gemini, OpenAI, OpenRouter, Ollama and other OpenAI-compatible models through its own agent; chat, and let it write and edit code, with live gauges, your Claude plan's usage, carrying on by itself after a limit, remote control of the sessions on other PCs, and DI, a crystal daisy on the desktop to talk to over a game, with a whiteboard | [src/Modules/AI](src/Modules/AI/README.md) |
| *(Template)* | A hello-world module, off by default: the guide to writing one | [src/Modules/Template](src/Modules/Template/README.md) |

Each module's guide links to a guide for each of its tools (e.g. [Tools → Disk Usage](src/Modules/Tools/DiskUsage/README.md)),
which ends with a **Code** section: its files and what each one does.

---

## Contents

- [Install](#install)
- [Using the app](#using-the-app)
- [Settings → General](#settings--general)
- [Translations](#translations)
- [Files and command line](#files-and-command-line)
- [Updates](#updates)
- [The wrapper](#the-wrapper)
- [Products](#products)
- [Project layout and modules](#project-layout-and-modules)
- [Build and release](#build-and-release)
- [Third-party](#third-party)
- [Version history](CHANGELOG.md)

---

## Install

1. Download `DaisysApp-Setup-x.y.z.exe` from the [latest release](https://github.com/rosscarlson/DaisysApp/releases/latest).
2. Run it. Windows asks for admin approval, because the app installs to `C:\Program Files\Daisys App`.
   The installer isn't code-signed, so SmartScreen may warn: choose **More info → Run anyway**.
3. Start **Daisy's App** from the Start menu.

Everything the app needs is included (.NET doesn't have to be installed). Installing a newer version upgrades in
place. Uninstall from Settings → Apps → *Daisy's App*; that closes a running copy and removes the sign-in entry and
the update tasks.

---

## Using the app

- **Tabs.** One per module, then **Settings**, always last. Right-click a tab to rename it (Enter saves, Esc cancels);
  drag it to move it, as in a browser (it follows the pointer and the others slide out of its way). A module with
  several tools shows them as sub-tabs at the top of its tab; the one used last opens next time. Modules can share a
  tab too (Gaming: Button2Key, ForzaWheel and iRacing; Video: the Resizer joins it): the app builds the tabs from the modules it
  finds, so one that's missing just leaves its sub-tab out.
- **Update** (the download icon, right of the tabs): installs a newer version if there is one (see [Updates](#updates)).
  After it come modules' own buttons (Core's `Shell/QuickButtons`): the **notepad** icon pops out Tools → Notepad, or
  brings its window to the front if it's out already.
- **Opening files with it.** A module can be Windows' app for a file type (Tools → Notepad, for text files): Windows
  then starts the app with `--open file`; a copy started so hands the file to the running one (`Shell/FileHandoff`, a
  named pipe of the user's) and exits, and Core's `Shell/OpenFiles` gives it to the module. Started with a file, the
  main window stays in the tray (when that's on).
- **Title bar bubbles**: a green bubble after the app's name and version while something is running: **ForzaWheel**
  (its emulator), **B2K: profile** (Button2Key, the profile in use), **Shaker: profile** (SimEffects → Shaker while it's on, since 3.16.3), **Overlay: profile** (SimEffects → Input Overlay, since 3.17.0), **Arduino** and **AmbiLight** (while on), **Button2Key Remote** (while it's on), **ButtonBox** (while it's on, since 4.35.1), **DiskMark** (while a disk test runs, since 3.21.0), **Stress Test** (while Support's stress tests run, since 3.22.0), **Devices: order changed** (red) or **Devices: check** (amber) when your game controllers match none of Devices' profiles (since 3.35.0; profiles since 4.29.0) and **Webcam** (Video's virtual webcam; red while it's muted); the AI's **Coding** while a session works (a bubble per session when several do, since 3.16.1; in its status colour,
  since 3.7.0), and its amber or red one when your Claude plan is near or at
  its limit, while a Claude Code session is working. The bubbles are in alphabetical order (since 4.35.1; the AI's
  came last before). Every module's bubble goes through one piece of code (Core's
  `Shell/TitleBadges`, with its named colours), drawn by `Shell/TitleBadgeStrip`. Each tool has a setting to leave its bubble out.
  **Click a bubble** to go to its module's tab and sub-tab (the Webcam's: Video → Overlay; the AI's: the AI tab; since
  3.13.0); dragging one moves the window, as the title bar does. The tray icon's
  background matches: red while a red bubble shows, else a bubble's own colour while one shows (the AI's Coding:
  orange running a tool, purple thinking…; since 3.25.1), else green while a green one does, else blue (since 3.1.5;
  3.1.3 turned the flower green). Amber leaves it as it is. While anything in the app records (Video → Recording,
  SimEffects → Analysis' race videos; not the virtual webcam), the flower's centre slowly turns red and a little
  larger, whatever the background's colour (since 4.10.7).
- **Back and forward** (since 4.17.10, `Shell/TabHistory.cs`): the mouse's back and forward buttons (and a keyboard's
  Browser Back / Forward keys) go through the tabs and sub-tabs, every level of them (Audio's and Settings' pages, the AI tab's sessions
  and Notepad's and Terminal's tabs too), in the order you opened them, as in a browser. Two
  shortcuts in Settings → Shortcuts (Daisy's App · Back / Forward), unbound to start with, do the same.
- **Only one copy runs.** Starting it again brings the running copy to the front.
- **The tray.** Closing the window keeps the app running in the tray (if that's on); right-click the tray icon to open
  it, check for updates, use the modules' own tray items, or exit.
- **The notification bar** (at the top of the window): updates and app-wide messages. A message such as *Updated to
  version …* fades away by itself after the time set in Settings → General → **Notifications**; problems, an update
  on offer and things in progress stay until you close them.
- **The setup wizard.** The first time the window opens after installing, a short setup asks which modules to switch
  on (each with a one-line description) and lets you drag them into the order you want their tabs in. Then come steps
  from the modules themselves (each module's guide says what its step is). **Back** goes to the step before, on every
  step. Changes restart the app. After that it opens by itself only when a module is missing a setting it can't do
  without (Zabbix switched on but never set up, say), and then with just that module's step: not after every update.
  **Run the setup wizard…** in Settings → General → Modules goes through every step, whatever is set.
- **Saving.** Every setting is saved as soon as it changes (a **✓ Saved** note appears beside it); there's no Save
  button.
- **Confirming.** A button for something that can't be undone (such as **Delete**) doesn't open a question: the first
  click turns it into a red **Confirm?** (an icon button, such as a widget's trash can, into a red **✕**), and a second click does it. Left alone, it goes back to what it was after a
  few seconds. Every button that needs confirming works this way, in every module (one piece of code since 3.5.0:
  Core's `Shared/ConfirmButton`). A few warnings stay questions, where the question says something you need to read:
  ending a Windows process or giving one Realtime priority, closing an AI tab that's still working, Storage's Delete
  now…, and replacing ForzaWheel's bindings from an import.
- **Shortcuts.** Anything a module lets you bind (start / stop, on / off, volumes, mirrors, profiles…) can be a key
  combination or a controller / wheel / button box button (the Shaker's a key by itself too), set beside what it does
  or in **Settings → Shortcuts**, which lists them all (see [Settings → General](#settings--general)). Each press is
  logged in its module's log ("Shortcut …: …", since 3.6.1).

---

## Settings → General

The first page of the Settings tab. Then comes **Shortcuts**, then a page for each module that has settings
(described in that module's guide), with a sub-tab per tool where it has several. Every page uses the whole width of
the window.

**Shortcuts** (since 3.5.0, `Shell/ShortcutsPage.cs`) lists every shortcut the switched-on modules have, a card per
module: click one to change it (Esc cancels), **Reset** puts back the one it came with (where it has one), **Delete**
unbinds it (Confirm? first). A controller button is kept by its controller (its DirectInput instance), not its number,
so it stays with that controller when Windows numbers them differently (working since 4.30.0; one set before is moved onto
the controller that has its number when the app starts). **Controllers**, at the top, lists the controllers shortcuts
are on; **Move…** gives a controller's shortcuts to the same buttons on another one that's plugged in. Under one that doesn't work it says **Another program has it**; one shared with another
binding lists them under **Also:**, a row each (both act when it's pressed). Ones that only work somewhere say where (the Shaker's Level
Wizard's: only while it's open, and only then registered). **Show Unbound** lists the ones without a key too.

- **Startup and System Tray** (beside Updates) — keep running in the tray when the window is closed (on by default),
  start when you sign in to Windows, and start hidden in the tray.
- **Updates** — the installed version, check for updates when the app starts, **Check for updates** and
  **Release notes**.
- **Settings** (beside Updates, since 3.25.0) — **Save…** writes every setting of the app and its modules (the
  settings folder) to one JSON file; **Load…** puts one back and restarts (the settings it replaced are kept in
  `%LOCALAPPDATA%\DaisysApp\settings-before-restore.json`).
- **Modules** — every module the app contains (by its tab), each with an on/off checkbox (a sub-module's tooltip
  says what it is; since 3.26.5 the page shows names only, no descriptions), and its
  **sub-modules** under it to switch on or off: its own sub-tabs (Hardware's Sensors, Video's Recording…) and the
  modules that share its tab (Gaming's Button2Key, Video's Resizer). A switched-off module or sub-module isn't loaded at
  all (no tab or sub-tab, no settings page, nothing running in the background); its settings are kept for when it's
  switched back on. Switching off a module's last sub-module switches the module off; one that needs another
  (Recording, the Overlay) can't be on without it. Changes apply after a restart: **Restart now** appears when there's
  one to apply. **Run the setup wizard…** opens the setup wizard. Tabs are renamed by right-clicking them.
- **Appearance** (one row with Notifications and Language) — Dark (default), Light, or System theme. **Draw without the
  graphics card** (WPF software rendering, from the next start) is for when the graphics card leaves the window blank;
  the app notices a blank window by itself (`Shell/BlankWindowCheck.cs`: the whole inside one colour twice, 4 s apart)
  and restarts drawn in software for that run (`--software`), with a notice saying how to fix the card.
- **Notifications** — how long the notification bar shows a message before it fades away: 3 seconds to a minute (8 by
  default), or never.
- **Language** — English, plus any language someone has added (see [Translations](#translations)). Takes effect
  after **Restart now**.
- **Status Overlay** (since 4.31.0; under Audio) — a small rounded box on screen showing what just changed (the
  volume, mute, play / pause…), faded in, kept for **Shows for** (3 seconds by default) and faded out. It's a widget:
  **Make Widget** makes it and opens it to be placed (since 4.31.1), its trash can deletes it (nothing shows without
  one); **Volume and media keys** shows the keyboard's volume, mute and media keys (Windows' default playback
  device's level after a volume key, or, when Voicemeeter has the keys, the strip or bus that moved, in dB; since
  4.31.1b); **Shortcuts** shows a shortcut's key and what it did when it's pressed (since
  4.31.1a; every module's, a controller button's too; since 4.33.0d only those whose bell is ticked, the checkbox right
  of a shortcut's ×, none at first); Gaming → Devices' green button sends every controller's input
  to it (since 4.31.1a); its **Style** (since 4.31.1d: Standard, Glass, Pill, Ring, Neon or Minimal, each with its own font,
  icons and bar) and that style's **Background** (and **Opacity**), **Text** and **Bar** colours; **Edit** moves
  and stretches it, **Test** shows the volume now. Clicks go through it. Any module shows a status in it
  with Core's `Shell/StatusOverlay` (`Show`, with a note line and a drawing since 4.31.1a, `Volume`, `Mute`,
  `PlayPause`, `Shortcut`, `Named`); `StatusKeys` is the keyboard's keys (a
  low-level hook on its own thread that only looks). Kept in `StatusOverlay.json`.
  **Shown Texts**, at the right (since 4.31.1c): every text it has shown, newest first; click one to edit what's shown in
  its place (Enter keeps it, Esc doesn't, the red button or nothing typed puts the app's back). Kept in `StatusTexts.json`.
- **Daisy's Server** (since 3.26.5 here; 3.26.4 had it in Settings → Tools → Notepad) — the address and port of your
  [Daisy's Server](https://github.com/rosscarlson/DaisysServer) (blank on a new install), and your user and password
  there (both empty: not signed in, which only SimEffects → Analysis' Share Session can use);
  **Connect** tries them and keeps them if they work. **Server key** (since 4.17.27, for Daisy's Server 0.3.0; tokens
  went) is the server's key's fingerprint, kept from the first connection: the app connects only to the server with
  that key, and says so when one doesn't have it; **Forget** beside it (Confirm?) is for a server that was reinstalled.
  Signed in: **Change password** (current, new; your data on the server stays) and **Forget** (Confirm?). Every module
  that uses the server (Tools → Notepad, Support → Process Analyzer and Share Session) uses this one connection
  (Core's `Server/`); the first two need you signed in.
- **Audio** (since 3.26.8; right of Daisy's Server) — the app's own **Output** and **Input**: where it plays (the AI's
  voice and question sound) and what it records from (the AI's 🎤, Video's recording microphone). **Windows default**
  unless you pick one; a device picked that's unplugged counts as the default until it's back. The Audio tools that
  drive Voicemeeter, the shaker and Video's sound relay keep their own device choices (Core's `Shared/Audio/AppAudio`).
- **Storage** (since 1.9.0) — what the app and its tools keep on disk as they run (`Shell/Storage.cs`), each with its
  number of files, size and oldest date, and **Open** for its folder:
  - performance and sensor history;
  - logs;
  - USB monitor logs;
  - driving sessions;
  - SimEffects recordings (Recordings' telemetry);
  - AI conversations;
  - iRacing races;
  - network logs (Support's pings, speed tests and events);
  - disk benchmarks (Tools → DiskMark's runs);
  - stress test runs (Support → Stress Tests' runs);
  - map tiles (Support → Traceroute's map);
  - EQ wizard runs;
  - downloaded updates.

  Tick the ones to clean up, then **Delete now…** deletes their files older than 7, 14, 30, 60, 90, 180 or 365 days,
  or **Do this by itself each day** does it daily (a couple of minutes after the start, then every 24 hours). Your
  settings are never touched, nor Claude Code's own sessions.
- **Files** — open the settings and logs folders, and **Logging**: Normal or Debug (much more detail, for tracking
  down a problem); **View** opens Support → Logs.

---

## Translations

Every piece of text in the app is in translation files, one per language, as plain JSON next to the program. Only
English ships (since 0.55: Spanish, French and Portuguese were dropped, so each change needn't be translated), but any
language can be added:
- `lang\` beside `DaisysApp.exe` holds the main window's and the Settings page's text.
- `modules\<applet>\lang\` holds each applet's (e.g. `modules\Hardware\lang\`).

Each file maps the English text to its translation, with `_language` naming the language in Settings:

```json
{
  "_language": "Español",
  "Run now": "Ejecutar ahora",
  "Next at {0:t}": "Próxima a las {0:t}"
}
```

**To add a language,** copy `en.json` in each `lang` folder to the language's code (`de.json`, `it.json`…), set
`_language`, and translate the text on the right. Keep the English on the left exactly as it is, and keep the `{0}`,
`{1}`… placeholders (the app fills in the numbers and names; they can move around in the sentence). Anything left out,
or a file that's missing, stays in English. The new language appears in Settings → General → Language.

For developers: code uses `T("text")`, `F("text {0}", value)` and `P(count, "{0} profile", "{0} profiles")`; XAML uses
`{l:Tr 'text'}`. `python tools/strings.py` rewrites every `en.json` from the source (`--prune` drops texts no longer
used); with other languages' files present it also reports what each is missing (`--missing de` lists it), and
`tools/merge_tr.py` merges a table of translations in.

---

## Files and command line

| Item | Location |
|---|---|
| Program | `C:\Program Files\Daisys App\DaisysApp.exe`, with each module in `modules\<Name>\` beside it |
| Settings | `%APPDATA%\DaisysApp\`: `settings.json` (the app), a `<Name>.json` per tool, and a `<Module>.json` per tabbed module remembering which sub-tab was showing; each module's guide names its files |
| Logs | `%LOCALAPPDATA%\DaisysApp\logs\`: the app's and each module's log, one a day (`DaisysApp-10-10-26.log`, `Video-10-10-26.log`…, kept 7 days); modules' own logs as their guides say. If the window stops responding for about 4 seconds, a dump of the app goes here too (`DaisysApp-hang-….dmp`, the newest two kept): open it with `dotnet-dump analyze`, then `clrstack` on thread 0, to see what it was busy with |
| Start at sign-in | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` → `DaisysApp` |
| Data the tools keep | Performance and sensor history in `logs\performance\`; Input Overlay's driving sessions in `%LOCALAPPDATA%\DaisysApp\ForzaSessions\`; SimEffects → Analysis's laps in `%APPDATA%\DaisysApp\AnalysisLaps.jsonl` (not cleaned up by Storage); the AI agent's conversations in `%LOCALAPPDATA%\DaisysApp\AI sessions\`; iRacing's races in `%LOCALAPPDATA%\DaisysApp\iRacing\`; Tools → DiskMark's runs in `logs\diskmark\`; Support → Stress Tests' runs in `logs\stresstests\`; Support's ping, speed test and event logs in `logs\network\` and its map tiles in `%LOCALAPPDATA%\DaisysApp\MapTiles\`; see each module's guide. Settings → General → **Storage** shows how much each takes and cleans them up |
| Update downloads | `%TEMP%\DaisysApp-Update\`; a quick update's in `{app}\updates\` |
| Tasks | Task Scheduler → *DaisysApp* folder: **Update** and **Start** (see [Updates](#updates)), and **Input** (since 4.35.1b), which sends the app's keys and mouse to programs run as administrator (Star Citizen), as Windows drops an ordinary program's; never to Windows' own (a terminal, regedit) |

(The [wrapper](#the-wrapper) uses its own name in place of DaisysApp throughout: `Wrapper.exe`, `%APPDATA%\Wrapper\`…)

| Argument | Effect |
|---|---|
| *(none)* | Start, or bring the running copy to the front (only one copy runs) |
| `--tray` | Start hidden in the tray (used by start at sign-in) |
| `--exit` | Ask the running copy to exit cleanly (used by the uninstaller) |
| `--restart` | Wait for the running copy to close, then start (used by **Restart now**) |
| `--software` | Draw without the graphics card this time (used when the window came up blank) |
| `--say <text>` | Speak the text with the AI's voice, in the running copy (what an AI session runs to talk to you) |
| `--open <file>` | Open the file in the module that opens files (Tools → Notepad), in the running copy if there is one |
| `daisysapp://…` | (since 4.18.0) A link, as a web page's Open in Daisy's App starts it (`daisysapp://session/…`: SimEffects → Analysis), in the running copy if there is one. Registered for the user by the installer and at each start (`HKCU\Software\Classes\daisysapp`, Daisy's App only) |
| `--admin-input` | The Input task: send the running copy's keys to programs run as administrator, until it closes |
| `--install-update` | The Update task: install the newest release from GitHub, with no window (a quick update) |
| `--module-task <module> <class> …` | Run a module's job in a second copy, e.g. as administrator (Core's `ModuleTasks`) |

---

## Updates

**LAN builds** (since 4.23.0): between releases, a build can go to the share instead of GitHub
(`.\build.ps1 -Lan`, see [Build and release](#build-and-release)). The update check reads the share
(`\\PLEX\Array\Temp\build`) beside GitHub and offers whichever is newer (the higher version; the same version: the
one made last), with the same banner and **Update** button: *Version … is available on the LAN (2 files, 138 MB)*,
**What's new** listing its commits. Installing one copies only the files that differ from yours (to
`%LOCALAPPDATA%\DaisysApp\lan-update`); the Update task checks them against the build's signed list, closes the app,
swaps them in (the old ones kept as `*.old` until next time, and put back if one fails) and starts it again, in a few
seconds. A build's list is signed with a key kept only on the PCs that build (`%APPDATA%\DaisysApp-Build\lan-update-key.pem`),
so a file put on the share by anyone else is never installed. A PC that can't reach the share (a friend's) just gets
GitHub's releases; a release installed over a LAN build is that release. (`Updates/LanUpdates.cs`;
`DAISYSAPP_LAN_BUILDS` points a copy at another folder, to test.)

On launch (if enabled) and from **Check for updates** (Settings → General, or the tray menu) the app reads the latest
[GitHub release](https://github.com/rosscarlson/DaisysApp/releases). When it's newer, a banner offers **What's new**
and **Install update**; nothing installs until you click. The installer is downloaded, checked against the SHA-256
GitHub publishes for it, run silently (Windows asks for admin approval), and the app restarts on the new version.

**Quick update: the Update button** (its download icon), right of the tabs (double-clicking the Settings tab did this before 1.1.68). It
checks, and if there's a newer version it downloads it (the banner shows how far), closes the app, installs it with no
windows and no questions, and starts the app again on the new version, without the setup wizard (unless the wizard itself has something new; a tool's own first-run setup still
appears if something it needs is missing). If you're up to date it says so. No admin question: the installer registers
two tasks in Task Scheduler (folder *DaisysApp*) for the user installing it: **Update** runs the app's own updater with
that user's highest rights (it only ever installs the newest release it finds on GitHub itself, checked against its
SHA-256, so starting it can't make it run anything else) and **Start** starts the app again with ordinary rights.
Installs from before 0.44 don't have the tasks yet, so the first quick update asks for admin approval once; after
that it doesn't. Uninstalling removes the tasks.

---

## The wrapper

Each release has two downloads:

- **Daisy's App** (`DaisysApp-Setup-x.y.z.exe`, about 46 MB): every module, and the .NET runtime inside, so nothing
  else is needed.
- **The wrapper** (`Wrapper-Setup-x.y.z.exe`, about 2.5 MB): the same program with no modules. It runs on Microsoft's
  .NET 8 Desktop Runtime, which its installer downloads and installs if it isn't there yet (once; other programs use
  it too). Most of Daisy's App's size is that runtime, which is why the wrapper is so much smaller.

The first time the wrapper starts, it shows **Choose your tools**: every module of its version's release, with what it
is and its size. Tick the ones you want and **Install and restart**: only those are downloaded (each checked against
its SHA-256), and the window is built from them, as Daisy's App builds its own: one tool is one tab and Settings, no
sub-tabs; tools that share a tab (Button2Key, ForzaWheel, iRacing, Devices and RGB: Gaming) share it as sub-tabs. **Settings →
General → Add or remove tools…** opens it again: tick more to add them, untick some to remove them.

The tools go in `%LOCALAPPDATA%\Wrapper\modules\` (one folder each, as in Daisy's App's `modules\`). Changes are put in
place when it starts again, before anything loads, since a tool in use can't be replaced. Each tool remembers the
version it came with: when the wrapper updates itself (the Update button, as Daisy's App), it fetches its tools from
the new version's release at the next start and restarts, so the program and its tools always match. Otherwise it
works like Daisy's App: tray, start at sign-in, Settings → General, quick updates; with its own settings
(`%APPDATA%\Wrapper\`), logs (`%LOCALAPPDATA%\Wrapper\logs\`), install folder (`C:\Program Files\Wrapper`), update tasks
(Task Scheduler → *Wrapper*) and single-instance lock, and it runs alongside Daisy's App.

**Which module goes where** is `src/Modules/modules.json`: each module with `DaisysApp` (in Daisy's App's installer)
and `Wrapper` (offered by the wrapper). A module folder that isn't listed goes in both (the build says so). There's
no copy of any code: `build.ps1` builds every module once, puts Daisy's App's in its installer, zips each one offered
to the wrapper (`Module-<name>-x.y.z.zip`), and has the app write the list (`Modules-x.y.z.json`: each module's name,
description, icon and tab from its DLL, and its zip's size and SHA-256); the release carries them all. The wrapper's
name is `$WrapperName` at the top of `build.ps1` (its installer's AppId, `$WrapperGuid`, stays the same if it's
renamed).

To try a build before it's released, set `DAISYSAPP_MODULES_FROM` to the `artifacts` folder: the wrapper then lists
and installs the tools from there.

(Joy2Key (now Button2Key) and Resizer had installers of their own in 1.1.68–1.3.0. Those copies don't update any more: install the
wrapper and pick the tool instead.)

---

## Products

Apps of their own made from the same program with only some modules, each with its own name, icon, installer,
settings, layout, version and releases, and no mention of Daisy's App: **SimEffects Analysis** (SimEffects and Video,
since 2026-11-19; its own repository, [rosscarlson/SimEffectsAnalysis](https://github.com/rosscarlson/SimEffectsAnalysis),
since 0.2.2). Each product's repository holds only its `product.json`, icon and notes; the code, and the hooks that lay
a product out, are here: [products/README.md](products/README.md). A Daisy's App release never rebuilds one.

---

## Project layout and modules

Each applet is a **module**: its own project in `src/Modules/<Name>/`, built into its own folder,
`modules\<Name>\`, next to `DaisysApp.exe`. The app loads every module it finds there (unless it's switched off in
Settings → General → Modules), so a module can be added, updated or removed without touching the rest. Each module's
DLL describes itself (`[Applet]`: id, name, icon, place, description, and the tab it shares, if any; a shared tab's
`[assembly: TabGroup]`), and the app builds its tabs from that.

```
src/
  Directory.Build.props   settings every project shares (version, .NET 8, WPF)
  DaisysApp/              the app (Daisy's App, and the wrapper): startup, single instance, window and tabs,
                          the Update button and banner, tray, the title bar's bubbles (Shell/TitleBadgeStrip),
                          Settings → General (with Storage: Shell/Storage), the module loader (Shell/AppletCatalog,
                          which builds the tabs), and the wrapper's modules (Updates/ModuleStore, Shell/ModulePicker);
                          lang/ is its translations
  DaisysApp.Core/         what the app and the modules share, kept small (every app carries it): IApplet + [Applet],
                          [TabGroup], AppletGroup (one tab of sub-tabs; Shell/ToolSwitches: which sub-tabs are switched on), AppPaths (the app's name, from the program's),
                          translations (Loc, {l:Tr}), settings storage (JsonStore), the logs (Logging: Log, ErrorLog,
                          Windows' event logs, HangWatch), theming, title bar bubbles and notifications from modules
                          (Shell/TitleBadges, Shell/Notifications), other modules' channels on the AI module's remote control connection
                          (Shell/RemoteChannels: none since 3.26.5), Daisy's Server (Server/: the one connection, its card in Settings → General, KeptChannel), files opened with the app (Shell/OpenFiles), and Shared/Hotkeys, Shared/Charts (the time
                          graph), Shared/Widgets (every widget window; RenderPace: how fast WPF really draws, for logs), Shared/Network (the speed test, and one pinger for every module), Shared/Ui (the pieces code-built views are made of), Shared/Sizes (sizes, speeds and times as text), Shared/ConnectionForm (a server's address, Test connection), Shared/GroupGrid (groups of boxes packed in a grid, as Zabbix's and HA's), Shared/SessionLog (driving sessions), Shared/Win32 (physical-pixel rectangles and window styles), Shell/TabGroups (tabs no module owns: Gaming), Shared/RunningPrograms (one process list for every module watching for a
                          game), Shared/Audio/AppAudio (the app's output and input, Settings → General → Audio; no packages), Shared/Csv, Shared/LiveDataGrid,
                          and since 4.0.0 (Core 0.55) what modules had copies of: Shared/Win32/Native (Windows' calls, HighResTimer),
                          Shared/Debounce, JsonStore.SaveSoon (and saves written whole or not at all), Ui.Every (a timer while
                          shown), Ui.Brush/Pen/Typeface (made once), Ui.Open/Copy, Ui.ProgramList (a game list), Shared/DailyLog
                          (a file a day), Shared/DeviceChanges (devices coming and going), RunningPrograms.Watch and GameSwitch
                          (games starting and ending, one timer for all), Shared/Network/Http and Frames, Shared/Audio/CoreAudio,
                          Shared/Hotkeys/Joystick; since 4.3.0 (Core 0.56) Shell/DeviceLookups (what Zabbix and HA know of a device
                          another module found); since 4.8.0 (Core 0.60) Shell/ScreenRecordings (Video → Recording's recorder, for
                          other modules: Analysis' race videos); since 4.17.28 (Core 0.65) Shared/Network/RetryGuard (waits
                          after failures, a warning, a limit on tries: every module that reconnects by itself)
  DaisysApp.Shared/       shared code that needs more (only the modules using it bring it, in their folders):
                          Audio (devices, speaker layouts, mic volume, a device's volume: EndpointVolume; NAudio), Voicemeeter, Hardware (NVIDIA's GPU
                          library, Windows' counters, HDR monitors' SDR brightness, the LibreHardwareMonitor connection)
  DaisysApp.Controllers/  game controllers through DirectInput, for every module that reads them (ForzaWheel, Button2Key,
                          SimEffects, Devices; brought as Shared is): one list, made once and again on Refresh, one lock; each controller opened and
                          read once for all of them (ControllerFeed, since 4.27.0); a control and capturing it
                          (InputRef, Capture); Actions/, Button2Key's keys, actions and profiles, which Button2Key Remote uses too
  Modules/
    Directory.Build.props   makes each folder here a module (output to modules\<Name>\, references Core)
    modules.json            which modules go in Daisy's App and which the wrapper offers
    Template/               a hello-world module, and the guide to writing one
    Hardware/ (Performance/ UsbMonitor/ Sensors/ GpuAssign/)   AudioTools/ (Levels/ = Volume, Tests/ = Levels, Delay/, Noise/)
    Video/ (MiniMirror/ Gaming/)   Resizer/   Network/ (Zabbix/)   HomeAssistant/ (the HA tab)   Plex/ (Scanner/)   Tools/ (FileSync/ DiskUsage/ DiskMark/ Renamer/ Notepad/ Terminal/ Screen/ Keyboard/ Downloader/)
    SimEffects/ (Profiles/ BassShaker/ Arduino/ Notify/ Wheel/ AmbiLight/ InputOverlay/ Analysis/  Recordings/; Telemetry/ Lights/ shared)
    Support/ (Networking/: Connection/ Ping/ SpeedTest/ Traceroute/ WiFi/ PortScan/ DeviceScan/ HostScan/ Probes/ Events/; StressTests/ Logs/ QuickTools/)
    Joy2Key/   Butt2KeyRemote/   ForzaWheel/   iRacing/   GameDevices/   Rgb/   Gaming/ (only the Gaming tab's guide: those seven share it)   AI/
                            each with its README, lang/ translations and code; a module with several tools
                            (one tab, a sub-tab each) has a folder per tool and an AppletGroup (in Core)
clients/
  android/                Button2Key Remote's Android app (Kotlin, Gradle; its own README), an APK on each release;
                          its code is also built into Daisy's App Mobile (D:\OneDrive\Code\Android\DaisysApp)
installed:
  DaisysApp.exe, lang\, modules\<Name>\ (DaisysApp.<Name>.dll, lang\, README.md, its own dependencies)
  the wrapper: Wrapper.exe (the same program, framework-dependent), lang\; the tools it downloads in
  %LOCALAPPDATA%\Wrapper\modules\<Name>\
```

**Documentation.** This README covers the app (the shell, Settings → General, translations, files, updates, the
build); each module's `README.md` covers that module, and each tool's (in its folder) what it does and, in its
**Code** section, its files. A change to a module only touches that module's guides; a release adds its line to
[CHANGELOG.md](CHANGELOG.md).

**To write a module,** copy `src/Modules/Template`, rename it, and follow
[src/Modules/Template/README.md](src/Modules/Template/README.md). The Template ships with the app but is off: tick it
in Settings → General → Modules to see it. The UI follows the design system in `design.md` (styles in
`src/DaisysApp/Themes/Controls.xaml`, available to every module). A button that needs confirming is a two-click
**Confirm?** button, never a question window (see [Using the app](#using-the-app)): Core's
`ConfirmButton.Make(text, action)`, or `ConfirmButton.Arm(button, action)` for one from XAML. A shortcut is Core's
`Hotkeys.Add` (see the Template's guide), never a module's own registering. A **widget** (something popped out into
a small borderless window of its own: Performance's graphs, Zabbix's hosts, SimEffects' input overlay, the Shaker's
meters, and since 3.7.0 Button2Key Remote's pop-outs) is Core's `Shared/Widgets/Widget` with the module's content as
its `Body`, never a window of the module's own (a closed one lets its body go, so it can be shown again; a module
lists its open widgets with `Widget.ListCard()`, Edit and Delete; every widget's Delete is `Widget.DeleteButton`, a trash can
that asks with a red ✕): dragging, stretching (keeping a shape where it has one: `Aspect`),
Background (how see-through its background is, since 3.32.0; what it shows stays solid), On top, Click through (clicks go to what's under it,
but for a right-click, which edits it, since 4.19.0; Ctrl+Shift held catches every click; on for a new widget since 4.6.8), Done and Delete (the strip in three rows since 4.6.8: Background, then On top and Click through, then Done and Delete at the bottom right; above it, not below, where a widget is near the bottom of its screen, since 4.18.8), and its place (`IWidgetPlace`, kept in the module's settings), work the same in
every one (a module hides its widgets while it's off with `Showing`, never by closing them, since 3.24.3), and right-click menus offer it with the same **Make Widget** (`Widget.Menu`: History or Open, then Make Widget, as on
Performance's tiles and Zabbix's hosts, graphs and items; or `Widget.Offer` / `Widget.MenuItem`). What it
shows reuses the control the tab already has (a `LineGraph`, a `HostBox`, a `SpectrumMeter`, a `ScreenVisual`).
(Video's game overlay and Mini Mirror's mirrors aren't widgets: a game HUD and live screen copies.)

## Build and release

Requires the .NET 8 SDK and Inno Setup 6 (`winget install JRSoftware.InnoSetup`).

```powershell
dotnet build DaisysApp.sln   # the app and every module (modules land in src\DaisysApp\bin\...\modules)
.\build.ps1                  # -> artifacts\DaisysApp-Setup-<version>.exe
.\build.ps1 -Full            # and Wrapper-Setup-…, Module-<name>-….zip, Modules-….json
```

There are two kinds of release (since 4.23.1a). **Which one the user means:** "GitHub release", "for a friend" or
"publish" → a GitHub release; "local release", "LAN", "push to my PCs", or just "release" → a local one.

- **A local release** (the user's own PCs: PLEX, GAMER11, Yoga): the version with a letter, **4.23.1a**, then 4.23.1b,
  4.23.1c… in alphabetical order, one per local release. Add its line to [CHANGELOG.md](CHANGELOG.md) under the
  version with its letter, commit (pushing to `main` with no tag is fine: it makes no release), and
  `.\build.ps1 -Lan`: it picks the next letter after the share's last build of `<Version>` in
  `src/Directory.Build.props` (which stays numbers: 4.23.1); `-Version 4.23.1c` sets it. No installer: the app's files
  go to `\\PLEX\Array\Temp\build\<version>-<time>-<commit>\` with their signed list, and `current.json` names it
  (the newest three are kept); every PC's Update button offers it (see [Updates](#updates)). It refuses a build without
  the commit of the one on the share (two sessions at once; `-Force` to override), and needs the signing key. The
  letter is only in the program's version and the build's list (its `Label`; `Version` stays numbers, which 4.23.0
  and 4.23.1 read); the assemblies carry numbers. Order: 4.23.1 &lt; 4.23.1a &lt; 4.23.1b &lt; 4.23.2. The modules are
  built with the minor version only (4.23.0 for every 4.23.x) and every build is deterministic, so a module that
  hasn't changed is the same file and isn't copied; the program (about 140 MB, with Core inside) always is.
- **A GitHub release** (numbers only, never a letter; a new number above any local release's, e.g. 4.23.2 after
  4.23.1c): bump `<Version>` in `src/Directory.Build.props` (and the version at the top of this file), add the release
  to [CHANGELOG.md](CHANGELOG.md), commit, then tag and push, e.g. `git tag v4.23.2; git push origin v4.23.2`. The
  Release workflow builds the installer on GitHub and publishes the release (Daisy's App's installer only) that
  installed copies update from; the wrapper and its modules are added only when asked: run the Release workflow by
  hand on the tag with **full** on (`gh workflow run release.yml --ref v4.23.2 -f full=true`). The next local release
  after it is 4.23.2a.

CI builds every push to `main`.

## Third-party

[yt-dlp](https://github.com/yt-dlp/yt-dlp) (Unlicense) and [Deno](https://deno.com) (MIT) (Tools → Downloader; downloaded when it's first used, not included), [NAudio](https://github.com/naudio/NAudio) (MIT), [WebRTC's audio processing](https://webrtc.googlesource.com/src/+/refs/heads/main/modules/audio_processing/) (BSD-3, Audio → Noise's echo canceller; the build in [SoundFlow](https://github.com/LSXPrime/SoundFlow)'s `SoundFlow.Extensions.WebRtc.Apm`, MIT), [softcam](https://github.com/tshino/softcam) (MIT, the virtual webcam; built with `tools/build-softcam.ps1` into `third_party/softcam`), [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (read over its web server if you run it; not included), [Vortice.Windows](https://github.com/amerkoleci/Vortice.Windows) (MIT, Mini Mirror's and AmbiLight's screen capture, Gaming's recording, and DirectInput for ForzaWheel, Button2Key and Devices), [ONNX Runtime](https://onnxruntime.ai) (MIT, Music → Tracker's model; its CUDA build and NVIDIA's CUDA libraries are downloaded only when its GPU pack is), [HT-Demucs](https://github.com/facebookresearch/demucs) (Meta, MIT; [StemSplit's ONNX export](https://huggingface.co/StemSplitio/htdemucs-6s-onnx), MIT, downloaded when first used), [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) (Apache-2.0, runs AI's speech models), its [keyword-spotting Zipformer](https://github.com/k2-fsa/sherpa-onnx/releases/tag/kws-models) (GigaSpeech 3.3M, Apache-2.0) and [Silero VAD](https://github.com/snakers4/silero-vad) (MIT) (DI's "Hey Daisy" and hearing that you've stopped talking; unchanged), [Parakeet TDT 0.6B v2](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v2) (NVIDIA, [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/); [sherpa-onnx's 8-bit ONNX export](https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8), downloaded when speech is first used), [SoundTouch.Net](https://github.com/owoudenberg/soundtouch.net) (LGPL-2.1, Tracker's speed and pitch), [Basic Pitch](https://github.com/spotify/basic-pitch) (Spotify, Apache-2.0, Tracker's sheet music: its model, unchanged), [OpenStreetMap](https://www.openstreetmap.org/copyright) (© OpenStreetMap contributors, ODbL: Support → Traceroute's map tiles, downloaded as needed), [ip-api.com](https://ip-api.com) (free: addresses' rough locations and networks for Support's Connection, Traceroute and Host Scan), [rdap.org](https://rdap.org) (addresses' registrations), [macvendors.com](https://macvendors.com) (network cards' makers, for Host Scan), [nmap](https://nmap.org) (used by Host Scan when it's installed; not included), [PawnIO](https://pawnio.eu) modules (LGPL-2.1, RGB's SMBus access, used when PawnIO is installed; not included), RGB's device protocols as [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB) documents them, [Material Design Icons](https://pictogrammers.com/library/mdi/) (Pictogrammers, icons Apache 2.0: Button2Key Remote's icon library), .NET 8 runtime (bundled), Inno Setup (installer). The Resizer is ported
from [Resize Rabbit](https://github.com/rosscarlson/resize-rabbit) and [Resize Raccoon](https://github.com/mistenkt/resize-raccoon)
by mistenkt (MIT). Voicemeeter and
its Remote API are VB-Audio's (installed separately, not shipped).
