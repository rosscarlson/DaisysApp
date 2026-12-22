# Music → Tracker

*A tool of the [Music](../README.md) module.*

Open a song (**Open…**, or drop the file on the tab: MP3, M4A, AAC, FLAC, WAV, WMA, OGG…) and it's split into
instruments: **sax, vocals, guitar, piano, bass, drums** and **other** (everything else: strings, synths, other
horns…). Each gets a row:

- **M** mutes it, **S** solos it (several can be soloed), its slider sets its volume (0–150%; double-click for 100%).
- Its **lane** shows how loud it is along the song (dimmed while it isn't heard). **Click** a lane to play from there;
  **drag** across them to mark a part to loop (**Loop** turns it on and off, ✕ clears it).

Above them: to the start (of the loop, while it's on), back 5 s, play / pause (**Space** while the tab is open), forward
5 s, the time, the loop, and the master volume at the right.

**Practice:** **Speed** 50–150% (the key stays the same), **Key** ±12 semitones, **Tune** ±50 cents (to match a
recording that isn't at A = 440 to your instrument), **Output** (the app's, Settings → General → Audio, or a device).

Each song keeps its own volumes, mutes, solos and loop; speed, key and tune stay as they are from song to song. The
songs split before are under **Songs**, newest first: click one to open it, **Delete** (Confirm?) deletes its split.
A song opened again is opened from its split (it's known by its file: path, size and time).

## Splitting

The model is **HT-Demucs 6-stem** (Meta's Demucs v4, MIT), as ONNX (StemSplit's export, MIT), its weights in 16 bits:
136 MB, downloaded the first time a song is split. It runs in **ONNX Runtime**, in a second copy of the app (Core's
`ModuleTasks`), so its memory (1–2 GB) and the GPU's libraries never stay in the app.

- **CPU** (any PC): about 0.4× the song's length on an i7-8600K (a 2:43 song in 113 s); much quicker on a 14900K.
- **NVIDIA GPU**: Settings → Music → Tracker → **NVIDIA GPU pack** → **Download** (1.62 GB, 2.33 GB on disk): ONNX
  Runtime's CUDA build and NVIDIA's libraries (CUDA 12.9's runtime, cuBLAS, cuFFT, NVRTC, cuDNN 9.10), from their
  Python packages on PyPI, each checked against its SHA-256. These versions run on GeForce 10 (Pascal, the 1080 Ti) to
  RTX 50 (Blackwell, the 5070 Ti): newer cuDNN and CUDA 13 dropped Pascal. About 8× the CPU on a 1080 Ti (a 3:56 song
  in 27 s, 9 of them loading). **Split on: Auto** uses it when it's installed; if the GPU can't be used, the CPU splits
  it and says so. **Remove** deletes it.
- Not DirectML (any graphics card): the model makes a 1080 Ti's driver reset (Windows' 2 s limit on one GPU job).

The song is read with Windows' own decoders (Media Foundation), at 44.1 kHz stereo, and split in 7.8 s windows that
overlap by a quarter and are cross-faded; each instrument is saved as it's finished (16-bit WAV, ~28 MB a minute for
all six), with its loudness for the lanes. Splitting shows a bubble in the title bar (Settings: **Title bar bubble
while splitting**).

## Sax

The model has no sax (or any wind) stem: a sax comes out in **Other**, and partly in **Guitar**. So after the split
(`LeadSplit`, in the same second copy, on one core) the lead line is taken out of those two into **Sax**:

- Other is cut into 93 ms frames every 23 ms (STFT) (alone, so a real guitar's part can't take over). Each frame scores every pitch from 65 Hz (a
  baritone's low A) to 1500 Hz (a soprano's altissimo), in 20-cent steps, by its first ten harmonics (the points half
  way between count against it, so an octave too low loses); a Viterbi path through the scores follows the strongest
  line, an octave's jump costing about half.
- Where the path's note holds at least 40% of the frame's sound (by its harmonics), is steady (within a semitone of
  its neighbours) and isn't near silence, there's a lead; gaps and blips under 70 ms are smoothed over, and it fades
  in and out over 46 ms.
- Each harmonic's peak is found in each channel of each instrument near where it should be, and kept as much as it
  stands above the valleys beside it (a Wiener-like gain on ±2 bins). What's kept goes to Sax, the rest stays: every
  instrument still adds up to the song.

A sax playing one note at a time is what it follows: whatever leads (a trumpet, a synth's solo) lands there too, and
the breath and the start of each note mostly stay in Other. About 5 s a minute of song. A song split before is done
when it's opened (**Finding the sax**); `song.json`'s `Sax` is the way's version, and a newer one does it again (the
old Sax put back into Other first). Splits run at below-normal priority.

## Playing

The WAVs are read in step and mixed at their volumes (changes ramp over a buffer, so nothing clicks), through
SoundTouch (C# port, LGPL-2.1) only when the speed or key isn't the song's, out through WASAPI (shared, 80 ms).

## Code

| File | |
|---|---|
| `TrackerApplet.cs` | The tool: its settings, splitter, player, view, and its shortcuts (`Music.*`) |
| `TrackerView.cs` | The tab: the song, the mixer (transport, a row and a lane per instrument, the timeline over the lanes), Practice, Songs |
| `TrackerSettingsView.cs` | Settings → Music → Tracker: Split on, the GPU pack (Download with its progress, Remove), the songs' size |
| `TrackerSettings.cs` | `MusicTracker.json`: engine, output, master, speed, key, tune, the last song, shortcuts |
| `LeadSplit.cs` | Sax: the lead followed (salience, Viterbi, voicing) and lifted out of Other and Guitar (STFT masks; its own FFT) |
| `Songs.cs` | `Stems` (the model's six and Sax, their names and colours), `MusicPaths`, `Song` (a split song's folder and `song.json`: its mix and loop) |
| `Separator.cs` | One split at a time: the model's download, `SeparateTask` run in a second copy, its progress file followed, cancel; Sax after (or for an older song); the song's name from its tags |
| `SeparateTask.cs` | In the second copy (below-normal priority; `sax <folder>` runs only `LeadSplit`): ONNX Runtime pointed at its DLL (the module's CPU build, or the GPU pack's), the song decoded, the model run window by window, the WAVs, `peaks.bin` and `result.json` written |
| `Downloads.cs` | `Download.File` (checked against its SHA-256), `Model`, `GpuPack` (the wheels found on PyPI, their DLLs unpacked) |
| `StemPlayer.cs` | The player: `Mixer` (the WAVs read in step, volumes, mute / solo, the loop), `Touch` (SoundTouch), WASAPI |
| `Lanes.cs` | `Lane` (an instrument's loudness, drawn once per size) and `Timeline` (the loop, the play position; click to seek, drag to loop) |
