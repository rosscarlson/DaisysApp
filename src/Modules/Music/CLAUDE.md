# Music: notes

- **4.32.0i (asked 2026-12-22: "transcribe the tracks to sheet music", a button by a track, a section, "select a section
  for it to try again to get better/different results"):** Spotify's **Basic Pitch** (nmp.onnx 230 KB, Apache-2.0, in
  `BasicPitch\`, input 43844 samples at 22.05 kHz, outputs `StatefulPartitionedCall:1` note / `:2` onset (172×88))
  in the second copy (`notes <folder> <stem>`, 1 thread: 0.9 s per 30 s here); its posteriors kept as bytes so
  decoding (ported `output_to_notes_polyphonic`, melodia trick on a lazy heap) and Try again are instant in the app.
  Frames: 142 kept per 36164-sample stride (time = n·36164/(142·22050)). Beats: own Ellis DP (no librosa). Checked in
  a harness (`%TEMP%\da-sheet-probe`, `SheetHarness.exe notes|sheet|panel`, Idle; renders to PNG) on the three songs:
  keys and tempos plausible; **Prince's meter comes out 4/4 at 111** though it reads as a swung 3/4 at 221 (Time 3/4 +
  Beat ×2 by hand). Tried and dropped: picking ×½/×1/×2 by the clearest bars (Tin Tin Deo went to 240). Ideas: meter
  from bar-level self-similarity, chord symbols, editing notes by hand, a count-in, playing the sheet's notes.
- **4.32.0f (asked 2026-12-21: the sax was in Other with strings and pads; "handle saxophones as their own tracks";
  examples in `D:\Temp\Music`: Tin Tin Deo, Someday My Prince Will Come, Highroller, all sax leads, no vocals):** no
  open model has a sax stem. **Meta's DeFormer** (12 stems incl. "wind", CC-BY-NC, HF `facebook/DeFormer`) was tried:
  one 4 s window took **342 s on the 8600K** (S model; 13 GB, all cores; it froze the user's PC: they killed it), so
  it's out (maybe a 5070 Ti one day). Done instead: `LeadSplit` (DSP, ~5 s a minute on one core): Other's lead
  followed (salience + Viterbi), voiced where its harmonics hold ≥40% of the frame, masks lifted from **Other and
  Guitar** (HT-Demucs puts part of a horn in Guitar: Prince's Guitar stem was its loudest, horn-range notes).
  Tracked on **Other only** (Other alone followed each song's sax line; with Guitar added a real guitar's part could
  take over: a test of that looked so but was flawed, the harness had dropped the old sax.wav).
  Checks (`%TEMP%\da-sax-test`, harness `%TEMP%\da-music-probe2` at Idle priority): synthetic line 12.8 dB SDR, rests
  found; the songs' lines in key and sax range; the sum kept (63–73 dB). Runs in `SeparateTask` (`sax <folder>`), and
  every split there is BelowNormal now. Ideas: per-frame pan cue, breath/onset kept with the note, DeFormer on GPU.
- **4.32.0c (2026-12-21: "awful buzzing", every stem):** WasapiOut reads an ISampleProvider through NAudio's
  WaveBuffer, a byte[] posing as float[]: `Array.Clear`/`Array.Copy` on it count *bytes*, so 3/4 of the last buffer
  stayed under the next mix. The rendering harness passed a real float[] and missed it. Now `Touch.Read` works in its
  own array and copies in by span; test through `ToWaveProvider()` (`%TEMP%\da-music-probe2`: error 0 vs the stems'
  sum, the old code peaked at 7.1).
- **4.32.0 (asked 2026-12-20: a Music module, first tool Tracker: a song split by instrument, vocals turned down or off,
  pitch shift and the like, to practise sax along with songs; whatever hardware does it best, this PC 8600K/1080 Ti,
  another 14900K/5070 Ti):** HT-Demucs 6s ONNX (StemSplitio/htdemucs-6s-onnx, fp16 weights: SNR vs fp32 49–80 dB per
  stem), waveform in, stems out (STFT inside the graph), no normalising needed. Measured on PLEX: CPU 3.2 s per 7.8 s
  window; CUDA 0.4 s. **DirectML hung the 1080 Ti** (nvlddmkm 153, TDR) with any session options: not used.
  **CUDA versions:** onnxruntime-gpu 1.32 = CUDA 13 (cuBLAS "architectural feature absent" on Pascal); 1.22.0 + cu12;
  cuDNN 9.29 failed on Pascal (CUDNN_BACKEND_API_FAILED), 9.13 too; **9.10.2.21 works** (and has Blackwell). The module
  carries ONNX Runtime 1.22.0's CPU build; the GPU pack brings the same version's CUDA build (`onnxruntime.dll` from
  the wheel) and the task's `SetDllImportResolver` loads one or the other: so splitting is in a second copy
  (`ModuleTasks`), where the DLL can be chosen per run (and 1–2 GB and a CUDA crash stay out of the app).
  Checked: the C# split vs Python's reference (corr 0.97–0.998 per stem, MF's decode is 528 samples behind
  soundfile's); a harness rendering the player to WAV (no sound): mix = sum of stems exactly, vocals muted = minus the
  vocals, 0.75× + 2 semitones = 2.08 measured, A–B loop repeats, the end stops. In DaisysDev: model download, a CPU split
  (2:43 in 113 s), the GPU pack downloaded by the app (1.62 GB, ~1 min here) and a GPU split (3:56 in 27 s: ~9 s is the
  CUDA session's load), tags read for the name, play / pause on WASAPI (master at 0, silent). Not tried: hearing it,
  a click or drag on the lanes (mouse), the 5070 Ti, a file Media Foundation can't read.
- The model has no sax / wind stem: since 4.32.0f `LeadSplit` makes **Sax** from Other and Guitar.
- Test fixtures: `%LOCALAPPDATA%\Temp\da-music-test` (venvs `venv` = onnxruntime-directml, `vcuda` = onnxruntime-gpu
  1.22 + cu12; `model/`, `gpu/` (a flat pack), `harness/` (renders the player to WAVs), `ui/` (UIA and the file dialog
  by Win32 messages: `dlg.ps1`)).
- Ideas not done: key / tempo detection (to show the song's key in your instrument's transposition), a count-in,
  YouTube links, Demucs' "ft" models (4 models, slower, a bit cleaner), keeping fewer songs.
