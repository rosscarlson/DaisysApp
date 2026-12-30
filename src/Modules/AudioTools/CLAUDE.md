# Session notes: AudioTools

Past work on this part of Daisy's App, moved out of the root CLAUDE.md on 2026-10-26 (Claude Code reads this file only when it works in this folder). Entries touching several modules are in each one's notes. Keep it short: condense what's done.

- **2.9.0 (asked: Audio Volume Bluetooth card; Button2Key profile pick-at-will; AI "everything I've said" window, question sound, Session/Activity label changes; short UI text):** `AudioTools/Levels/Bluetooth.cs` (BluetoothApis `BluetoothFindFirstDevice` for paired classic devices; connect/disconnect = KS one-shot `KSPROPSETID_BtAudio` reconnect 0 / disconnect 1 on the filter behind the device's endpoints (matched by address in `Connector.ConnectedToDeviceId`), else `BluetoothSetServiceState` off+on), `BluetoothCard.cs` (gear picker, blue/white, polled every 2 s via the view's timer), `AudioLevelsSettings.Bluetooth` (addresses). Button2Key `Joy2KeyEngine`: a game switches once when first seen (latch `lastGame`, reset when off or AutoSwitch off), no switch to Default at start or on close. AI: `SaidWindow.cs` (from ChatSearch's 💬 button; session top / project bottom = the transcript's project folder + agent files with the same folder; skips compact summaries (`isCompactSummary`, also in search now) and the notes/resume messages; Find with counts, Match case, Whole word; scroll uses `VerticalOffset + GetCharacterRect.Top`), `AiSettings.QuestionSound` + `SessionView.PlayAsk` in `NeedYou`, Session buttons Export / ⧉ Sess ID / red ✕ Process (`IconText`), Activity a line per kind, Waiting / Web Access / Other Tools. Tested in DaisysDev (Bluetooth card + empty picker (this PC has no Bluetooth radio, so connect is untested), Said window + Find, Session buttons). Not tested: real Bluetooth connect/disconnect, the sound, Button2Key switching with a game.
- **4.35.1l (friends still heard the mic drop in and out, not with Bypass; the user blamed DI's muting, 4.35.1j didn't fix it):** AEC3's
  suppressor, even tuned: voice cut 3 / 37 / 69 % with the game 12 dB under / equal / 6 dB over it. Replaced by `EchoFilter`
  (partitioned FDKF, stereo reference, 25 × 512 at 48 kHz, bounded residual gain): 0 / 0 / 2 %, game alone −45 dB (was −20). AEC3 off and the
  field-trial hack gone; WebRTC does NS/AGC/HPF. Reference in 63 ms bursts wasn't it. `near` as max(e, …) was worse. Drift 100 ppm: −14 dB,
  2 %. Lessons: compare the voice against itself through the HPF (phase, 7 % false cuts); PLEX's Voicemeeter B2 is gated and some
  virtual inputs run at 44.1 kHz. Harnesses `%TEMP%\da-di-probe\sim` (rooms), `real` (the engine on live devices; `burn` = CPU busy).
- **4.34.0j (asked: friends hear the voice cut out over loud music or games, not with Bypass):** AEC3's residual
  suppressor. **Keep my voice** tunes it by WebRTC's field trial `WebRTC-Aec3SuppressorTuningOverride`; the C API has no
  way to set it, so `WebRtcApm.Tune` writes the DLL's trials pointer (found from FindFullName's first instruction, checked
  by the DLL's size and bytes: redo `TuningLookup` for another version; numbers under 1 need their leading 0 or the
  whole text is refused). Simulated (`%TEMP%\nz-dt`: 5.1 game, room echo, voice; `nz-cs` runs the C#), voice as loud as
  the game, share of moments the voice drops > 8 dB, suppression Low / Off: before 85 / 65 %, Balanced 21 / 2 %, Most
  8 / 0 %; the game alone taken out 26 / 20, 15 / 9, 10 / 5 dB. Tried and worse: the reference as 2 or 6 channels (95 / 89 %;
  the tuning isn't used there), the mic mixed back in. Next if it isn't enough: an own multichannel linear canceller first.
- **4.34.0e (asked: Voicemeeter's EQ on the mic before Noise; B1 wasn't in the list):** B1 (*VoiceMeeter Output*) is
  disabled in Windows on GAMER11, so the route is AT 2020 strip → B2 → Noise → VAIO3 → B3 → Discord; the list says
  B1/B2/B3. The io|2 gives the mic on the left only: averaging halved it, now `ChannelPick` (harness `%TEMP%\nz-pick`:
  live +6.0 dB). Its Windows level is +30 dB: loud speech peaks past 0 dBFS.
- **4.32.0b (asked: an Audio "Noise" sub-module that takes the system's sound, a game's dialogue, out of the mic for
  Discord; NVIDIA Broadcast too heavy on the 5070 Ti while gaming; don't change the default devices, Voicemeeter is
  used everywhere):** `Noise/`. Echo cancellation with what's played as the reference: WebRTC AEC3 via
  `webrtc-apm.dll` (SoundFlow.Extensions.WebRtc.Apm 1.4.2's win-x64 DLL, statically linked, needs nothing else;
  `PackageDownload` + a `None` copy in the csproj, no SoundFlow). Its C API: float** deinterleaved, 10 ms frames,
  any rate (it resamples), render and capture from separate threads (`apmGate` still serialises them so Stop can't
  free it under a frame). Decided: the reference is a loopback (or a capture endpoint, "in:" prefix) and the output
  a device the user picks (Voicemeeter AUX/VAIO3 Input → a B bus only, or VB-Cable), never auto-picked: one routed to
  A1 would feed back. Tested on GAMER11 (this checkout's PC). Lesson: NAudio's RecordingStopped is posted later on the UI thread, so a restart's old capture
  stopped the new one (`closed` flag). Harness: `%TEMP%\nz-harness` (`nz.exe -1|1` synthetic echo, `nz.exe list`,
  `nz.exe live mic ref out`). Not done: drift by resampling (drops back to 40 ms past 120 ms instead), AEC3's own
  stats (delay, ERLE; not in the C API).
