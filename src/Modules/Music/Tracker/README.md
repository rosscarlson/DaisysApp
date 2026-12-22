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

## Sheet music

**♪** by an instrument (all but Drums) writes out what it plays, under the mixer (♪ again closes it). The first time
for a song it finds the beats (a few seconds), and the first time for an instrument its notes (~5–10 s a song, one
core, low priority), both kept with the song:

- **Notes:** Spotify's Basic Pitch (Apache-2.0, 230 KB, with the module in `BasicPitch\`) gives each of the 88 keys'
  chance of sounding and of starting, 86 times a second (`<stem>.notes`); its own decoding turns them into notes (onset
  peaks, held while the key sounds, then what's left loudest first), in the instrument's range (a sax's: A♭2–C7).
  **One note at a time** keeps the strongest of notes that overlap (on for Sax, Vocals and Bass).
- **Beats** (`beats.json`): an onset strength (the rise of 48 bands' level), the tempo from its autocorrelation (near
  120 BPM preferred), beats by dynamic programming (Ellis, as librosa); bars of 3 or 4 from where the harmony changes
  (each beat's chroma) and the low end hits.
- **Writing:** notes are quantised to the beats (eighths, swing eighths (a triplet's 2nd and 3rd both the "and"),
  sixteenths or triplets: found from where notes start in the beat), cut at bar lines and into values that can be
  written (no note hides the middle of a 4/4 bar), tied; chords where notes start together; the key by
  Krumhansl's profiles, moved for the sax (alto +9, tenor +14, soprano +2, baritone +21 semitones, and Practice's
  Key), spelled in it with the accidentals each bar needs. One staff (treble, or bass for a low part) or two (piano,
  Other: split at middle C).

Above the sheet: **Written for**, **Key** (the song's, concert), **Time**, **Beat** (half or twice as fast, when the
beat found is), bar 1 a beat earlier or later, **Notes** (the grid), **One note at a time**; and what it came out as
(the keys, time, tempo, grid, notes). **Click** a bar to pick it and play from it, **drag** (or Shift+click) for several:
**Try again** reads them another way each click (more notes, fewer, held notes joined, back to as first heard), **Loop
them**, **As first heard**. **Save…** writes the bars picked, or all, as MusicXML (MuseScore, Finale, Sibelius,
Dorico). The song's sheet settings and parts tried again are kept in its `sheet.json`.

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
| `Sheet/Transcriber.cs` | In the second copy (`notes <folder> <stem>`): the stem at 22.05 kHz mono, Basic Pitch window by window (one thread), `<stem>.notes` (`Posteriors`); the beats first if not found |
| `Sheet/BeatFinder.cs` | `BeatInfo` (`beats.json`) and the beat tracker: onset strength, tempo, dynamic programme, 3 or 4 and bar 1 |
| `Sheet/NoteFinder.cs` | Basic Pitch's note decoding (ported), the same key joined, one note at a time |
| `Sheet/Score.cs` | Notes into bars: quantising, chords and rests, written values and ties, the key (Krumhansl), transposing, spelling |
| `Sheet/SheetView.cs` | The sheet drawn (systems, clefs, key, time, heads, stems, flags, beams, ties, rests, accidentals, ledger lines), the bars picked and the song's place on a layer of their own, clicks and drags |
| `Sheet/SheetPanel.cs` | The card: how it's written, the bars picked (Try again, Loop them, As first heard), Save…, following the song |
| `Sheet/SheetState.cs` | `sheet.json` (the song's beat as corrected, key, grid, parts tried again) and `Takes` (the ways a part is read; each instrument's range) |
| `Sheet/MusicXml.cs` | A score as MusicXML 4.0 |
| `Lanes.cs` | `Lane` (an instrument's loudness, drawn once per size) and `Timeline` (the loop, the play position; click to seek, drag to loop) |
