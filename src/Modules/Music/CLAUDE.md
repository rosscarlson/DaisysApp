# Music: notes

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
- The model has no sax / wind stem: a sax is in **Other** (its tooltip says so).
- Test fixtures: `%LOCALAPPDATA%\Temp\da-music-test` (venvs `venv` = onnxruntime-directml, `vcuda` = onnxruntime-gpu
  1.22 + cu12; `model/`, `gpu/` (a flat pack), `harness/` (renders the player to WAVs), `ui/` (UIA and the file dialog
  by Win32 messages: `dlg.ps1`)).
- Ideas not done: key / tempo detection (to show the song's key in your instrument's transposition), a count-in,
  YouTube links, Demucs' "ft" models (4 models, slower, a bit cleaner), keeping fewer songs.
