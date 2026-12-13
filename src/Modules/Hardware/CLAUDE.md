# Session notes: Hardware

Notes for work in this module (Claude Code reads this file only when it works in this folder). Keep it short.

- **4.30.0a (asked 2026-12-13: thermal throttling on the Temps history's graph, when and why; the graph "CPU & GPU
  Temps", legend CPU / GPU, the power graph untouched):** metrics `CpuThrottle`/`GpuThrottle` (flags, `Throttle`): a
  second's value is why (0 = not, NaN = can't tell), a log row's `_avg` the share of its 10 s throttled and `_max` the
  OR of reasons (`LogAggregator.Flags`; `Downsample` ORs too; `SeedFromLog` takes `_max`). CPU: LHM's Intel "Distance
  to TjMax" ≤ 1, AMD Tctl ≥ 95, `\Thermal Zone Information(*)\% Passive Limit` < 100 (PLEX has no zones). GPU: NVML
  clocks event reasons 0x20/0x40, 0x8 unless 0x80 (power brake); power cap left out (constant under load). Core's
  `LineGraph.Spans` (`GraphSpan`) draws them. Tested in DaisysDev on PLEX: live rows read 0/0; a fake day's spans,
  box and readout. Not seen throttling for real.

- **4.28.0 (asked 2026-12-04: a Tools sub-module "GPU Assign" to keep Discord on GPU1 though its path changes with
  each update; alert in the header, click → restart it):** put in **Hardware**, not Tools, because Performance's
  "Restart on GPU" (3.34.0, `GpuPrefs`) already kept programs by name and watched Discord's `app-*` folders, but
  only as Windows' 1/2 (power saving / high performance), only on iGPU+dGPU PCs, with no check. `GpuAssign/GpuPrefs`
  is now one shared instance (`GpuPrefs.Shared`, Start/Stop counted by Performance and GPU Assign), rules in
  `GpuAssign.json` (moved from `Performance.json`'s `GpuRules` once, `Moved`; 1/2 rules made the card DXGI ranked
  then). Values are Windows' Specific GPU: `SpecificAdapter=VEN&DEV&SUBSYS(X, no leading zeros);GpuPreference=1073741824;`
  (community-documented, not Microsoft's: GPU_Preference_Manager's REGISTRY_FORMAT.md, a Level1Techs post). What a
  program is on: `\GPU Process Memory(*)\Total Committed` summed per LUID over its pids, the most wins. Tested in
  DaisysDev on PLEX (one GPU; fake adapter `10DE&FFFF&0` to get "wrong"): migration, watcher (fake `app-1.0.2`),
  bubble (an owned window: PrintWindow of the main one misses it, UIA finds it), Add…/Remove (ConfirmButton:
  Invoke twice)/Restart by UIA. Untested with two GPUs.
- **4.28.1 (asked: discord_clips.exe, started with a stream, on the wrong GPU, not in Add's list; all processes or a
  typed name):** Add… menu: Type a name… (`Ui.Prompt`), windowed programs, Other running programs (`RunningPrograms`
  names are bare: ".exe" added; Idle/System/Registry/… left out). `ChooseByName`: running file, else found under the
  kept rules' roots, else Path "" until seen running (then watched). `Root` walks up 4 folders for `\d+\.\d+`
  (clips: `app-x\modules\discord_clips-1\discord_clips\`); copies found recursively (depth 8); the watcher (one per
  name, a dictionary under a lock) also takes folders created/renamed in. The prompt is a child window of the main
  one in UIA.
- **4.28.2 (asked: Discord still switched to GPU 0 as a stream started, discord_clips.exe kept too):** the stream's
  encoder is `gpu_encoder_helper.exe` in `discord_voice-1` (Discord's own exes: also DiscordHookHelper(64),
  DiscordSystemHelper, audio_effects_helper, discord_clips, sentry-crash, updater_launcher). A rule whose file is
  directly in a numbered folder (`HelperRoot`) writes every other .exe below the root (not the root's own Update.exe
  or stub, nor names kept themselves); names cached in `helpers` for the 10 s check, which now takes each process's
  main card and flags the first on another (`GpuStatus.Who`). Whether Discord then encodes on that card is untested
  (one GPU here); if not, Discord picks its encoder card itself and only Windows' default card would move it.
