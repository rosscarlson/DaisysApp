# Hardware → GPU Assign

*A tool of the [Hardware](../README.md) module (since 4.28.0), on its own sub-tab.*

Programs kept on the graphics card you pick, on a PC with more than one (two graphics cards, or a graphics card and
the processor's own). Windows has this itself (Settings → System → Display → Graphics), but it keeps the choice for one
program *file*: a program that updates into a new folder each time loses it. Discord does (`%LOCALAPPDATA%\Discord\app-1.0.9268\Discord.exe`,
then `app-1.0.9269\…`): after each update it starts on Windows' default card again.

GPU Assign keeps the choice by the program's name, and sets Windows' own setting for every copy of it:

- for each copy anywhere in the folder above a numbered one (`Discord\app-…`, its helpers too, such as
  `app-1.0.9268\modules\discord_clips-1\discord_clips\discord_clips.exe`, which starts with a stream), when the app
  starts;
- for an update's new copy as soon as it's written (or its folder moved into place), before the program starts it,
  so it starts on the card it should;
- for any copy seen running, whatever folder it's in (one that came while the app wasn't running).

**Its helpers too** (since 4.28.2). A program in a numbered folder takes the other programs in it along, its own and
its updates': Discord's stream isn't encoded by `Discord.exe` but by `gpu_encoder_helper.exe`
(`app-1.0.9268\modules\discord_voice-1\discord_voice\`), started with each stream, which stayed on Windows' default
card; `discord_clips.exe`, `DiscordHookHelper.exe` and the others go with it too. A helper kept on its own card (added
itself) keeps that one.

**The list.** Each program, with its card (pick another in the list), and what it's on now: **Not running**,
**Running** (not using a card yet), **On GPU *n*** or, in amber, **On GPU *n*: restart it** (the program or one of its helpers: the tooltip names
which) with **Restart**, which ends every copy of it and its helpers and starts it again from the file it ran from, on its own card. **Add…** lists the programs with
a window, then **Other running programs** (every other process, helpers without a window too), or **Type a name…**
(`discord_clips.exe`, for one that isn't running now: its file is looked for in the folders of the programs already
kept, Discord's for its helpers, else found when it first runs); then its card. **Remove** (Confirm?) hands the choice back to Windows, for every copy.

**The title bar.** While a program is on another card than its own, an amber **GPU: Discord** bubble shows (all of them,
by name); a click opens this tab. **Title bar bubble** turns it off.

The cards are numbered as Performance numbers them (GPU 0, GPU 1…: Windows' order). Performance's process list has
the same choice on its right-click menu (**Restart on GPU *n***), kept in the same list.

## How it works

Windows keeps a value per program file in `HKCU\Software\Microsoft\DirectX\UserGpuPreferences`, read by the program as
it starts: its full path, and `SpecificAdapter=<vendor>&<device>&<subsystem>;GpuPreference=1073741824;` for a card
picked by name (Windows' Specific GPU; the ids are the card's hardware ids, as in Device Manager:
`PCI\VEN_10DE&DEV_1B06&SUBSYS_66963842` is `10DE&1B06&66963842`). Other settings in the value (Auto HDR and the like)
are kept. What a program is on is read every 10 seconds while it runs, from Windows' GPU Process Memory counters (the
card its processes have the most video memory on). 3.34.0–4.27's choices (Performance's Restart on GPU, power saving
or high performance, in `Performance.json`) are moved here and made the card they meant.

Two identical cards have the same ids, so Windows can't tell them apart: one is picked for both.

## Code

| File | What it is |
|---|---|
| `GpuAssignApplet.cs` | The sub-tab: the list, Add…, Restart, Remove, the bubble's setting |
| `GpuPrefs.cs` | The work, one for the module (Performance's Restart on GPU uses it too): the cards (DXGI), the values written, the folders watched (a `FileSystemWatcher` on the folder above the numbered one), the 10-second check (the counters through `DaisysApp.Shared.Hardware.PdhQuery`), the bubble, Restart; `GpuAssign.json` (`GpuAssignSettings`) |
