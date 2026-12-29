# Audio: Noise

*A tool in [Daisy's App](../../../../README.md)'s [Audio](../README.md) tab: its **Noise** sub-tab. Switch it on or off in Settings → General → Modules (Audio's sub-modules). Its code is in this folder, part of the Audio module (installed to `modules\AudioTools\` next to `DaisysApp.exe`).*

Takes the game's sound out of your microphone. When speakers play a game's dialogue, the mic picks it up and Discord
hears it. Noise already knows what the PC is playing, so it can remove exactly that and keep your voice, and anyone
else's in the room. This is echo cancellation: WebRTC's **AEC3**, the one Chrome and Discord use, run on the CPU (0.3–1%
of one core on an i9-14900K; no graphics card, unlike NVIDIA Broadcast). On top of that it can
suppress steady noise (fans, hum) and even out the mic's level.

Nothing on the system changes: no default device, no Voicemeeter setting, no device's format. It reads the mic and
the game's device as any program can (shared mode), and plays the cleaned mic to an output you pick.

- **Microphone**: the mic (Windows' default recording device unless you pick one). A mic Voicemeeter holds in
  exclusive mode can't be opened twice: pick the Voicemeeter Out B bus that carries it instead. A side of a stereo
  input with nothing on it (a mic on one input of an interface) is left out.
  - To use Voicemeeter's EQ on the mic first: turn on only a spare B bus on the mic's strip (say **B2**) and pick that
    bus here (**B2: VoiceMeeter Aux Output**; B1 is *VoiceMeeter Output*, B3 *VAIO3 Output*). Never the bus the
    cleaned mic goes to. Go easy on the strip's compressor, gate and denoiser: they make the game harder to take out.
    A bus missing from the list is disabled in Windows' Sound settings.
- **Take out**: where the game plays, usually **Voicemeeter Input** (or whatever Windows' default playback is). Its
  sound is read through Windows' loopback. A recording device can be picked too, e.g. a Voicemeeter Out B bus that
  carries the game and whatever else comes out of the speakers (Discord's voices too). The more of what the speakers
  play it gets, the more it takes out.
- **Send to**: where the cleaned mic goes. Then choose that output's other end as Discord's microphone.
  - With Voicemeeter: **Voicemeeter AUX Input** (Banana) or **VAIO3 Input** (Potato). On that strip, turn on only one
    B bus that nothing else feeds (say B3) and turn its A buses off, so it never plays out of the speakers. Discord's
    input device: **Voicemeeter Out B3** (or *Voicemeeter Aux Output* / *VAIO3 Output*).
  - Without Voicemeeter: a virtual cable (VB-Cable's *CABLE Input*; Discord listens on *CABLE Output*).
  - It can't be the device it's taking out (it would take your voice out too).
- **Keep my voice**: what happens while you talk over a loud game. **Off** takes out the most, and cuts your voice in and
  out when the game is as loud as you are at the mic. **Balanced** (the default) keeps the voice and takes out less;
  **Most** keeps it whole and lets the most through. Still too much game: speakers down or the mic closer.
- **Noise suppression**: off, low, moderate (the default), high, very high. **Auto level**: WebRTC's gain control.
  **Level**: the cleaned mic ±12 dB.
- **Start / Stop**: remembered. It starts with the app, and while a device is missing (Voicemeeter not running yet,
  say) it tries again every 5 s. While it's on, the title bar shows **Noise** (amber **Noise: bypass**, red
  **Noise: off** when a device is missing; the tooltip says why). Settings → Shortcuts: **Noise on / off** and
  **Noise bypass on / off**, shown on Core's Status Overlay.
- **Live**: the mic, the game and the cleaned levels. The big number is how much it takes out of the mic while the
  game plays (it counts your voice too, so it drops while you talk). Below it is its CPU time as a share of one core.
  **Bypass** passes the mic through as it is, to compare. **Listen** plays the cleaned mic on the app's output too
  (Settings → General → Audio). Use headphones, or it feeds back.

How it works: each side is captured on its own thread as mono 10 ms frames, at its own rate (WebRTC resamples
inside). Frames of what's playing go to the canceller's render side and the mic's frames to its capture side. It
finds the delay between them (the speakers' latency through Voicemeeter, the room) and learns the room's echo by
itself, in a few seconds. A small buffer feeds the output. The mic and the output keep separate clocks, so when more
than 120 ms has piled up it drops back to 40 ms. That's a tiny skip every few minutes at worst.

Settings: `%APPDATA%\DaisysApp\AudioNoise.json`.

## Code

| File | What it is |
|---|---|
| `NoiseView.cs` | The sub-tab: the devices and options, the live levels |
| `NoiseTool.cs` | On or off with the app, retries, the title bar bubble, the shortcuts |
| `NoiseEngine.cs` | The mic and the game's sound captured (WASAPI, loopback), the canceller fed, the output played (and Listen) |
| `ChannelPick.cs` | The mic's channels as one, without the empty ones |
| `WebRtcApm.cs` | `webrtc-apm.dll`'s C functions (WebRTC's audio processing, from the `SoundFlow.Extensions.WebRtc.Apm` package: only its Windows x64 DLL, which `AudioTools.csproj` copies beside the module) |
| `NoiseSettings.cs` | `AudioNoise.json` |
