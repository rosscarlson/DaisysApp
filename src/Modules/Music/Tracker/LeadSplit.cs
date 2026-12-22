using System.IO;
using NAudio.Wave;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Takes the lead line out of "Other" (and "Guitar") into its own instrument, "sax": the model has no sax (or any wind)
/// stem, so a sax lands in Other with the strings, synths and pads, and partly in Guitar. A sax plays one note at a time,
/// so Other's strongest steady pitch is followed through the song (harmonic salience, Viterbi), and that note's
/// harmonics are lifted out of Other and Guitar frame by frame (STFT masks: a harmonic's gain is how far it stands above
/// the valley beside it). What's left stays where it was: all the instruments still add up to the song. About 5 s a
/// minute of song on one core, in the split's second copy; run again (an older Sax put back into Other) when
/// <see cref="Version"/> moves.
/// </summary>
public static class LeadSplit
{
    /// <summary>Kept in song.json (<see cref="Song.Sax"/>): a song split by an older one is done again.</summary>
    public const int Version = 1;
    public const string Id = "sax";

    private const int N = 4096, Hop = 1024, Bins = N / 2 + 1;   // 93 ms windows every 23 ms
    private const double BinHz = SeparateTask.Rate / (double)N;
    private const double Fmin = 65, Fmax = 1500;           // a baritone's low A to a soprano's altissimo
    private const int StepsPerOctave = 60;                 // 20 cents
    private const int SalienceHarmonics = 10;
    private const double SalienceTop = 6000, MaskTop = 12000;
    private const int Jump = StepsPerOctave;               // at most an octave from one frame to the next
    private const float JumpCost = 0.012f;                 // per step: an octave costs about a factor 0.5
    /// <summary>The share of a frame's sound its note must hold for it to be the lead.</summary>
    private const float VoicedShare = 0.4f;

    private static readonly int Candidates = (int)Math.Floor(Math.Log2(Fmax / Fmin) * StepsPerOctave) + 1;

    /// <summary>The lead's pitch per frame (Hz, 0 where nothing leads), for tests.</summary>
    public sealed record Result(float[] Pitch, double VoicedShare, double SaxShare, float[] Strength);

    /// <summary>The model's instruments a lead is taken from: Other, and Guitar (the model puts part of a horn there).</summary>
    public static readonly string[] From = { "other", "guitar" };

    /// <summary>
    /// Splits <paramref name="folder"/>'s Other and Guitar into those and sax.wav (an older sax.wav goes back into Other
    /// first) and updates peaks.bin's lanes. <paramref name="progress"/> 0–1.
    /// </summary>
    public static Result Run(string folder, Action<double>? progress = null, CancellationToken cancel = default)
    {
        string saxPath = Path.Combine(folder, Id + ".wav");
        var sources = From.Where(s => File.Exists(Path.Combine(folder, s + ".wav"))).ToArray();
        // what's followed: Other (with an older Sax put back) alone, so a real guitar's part can't take over
        var (l, r) = Read(Path.Combine(folder, sources[0] + ".wav"));
        int n = l.Length;
        foreach (var s in new[] { Id })
        {
            string file = Path.Combine(folder, s + ".wav");
            if (!File.Exists(file)) continue;
            var (sl, sr) = Read(file);
            for (int i = 0; i < Math.Min(n, sl.Length); i++) { l[i] += sl[i]; r[i] += sr[i]; }
        }
        int frames = n / Hop + 1;
        var window = new float[N];
        for (int i = 0; i < N; i++) window[i] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N));
        var fft = new Fft(N);
        var re = new float[N];
        var im = new float[N];
        var power = new float[Bins];

        // 1. each frame's salience for every candidate pitch
        var salience = new float[frames * Candidates];
        var energy = new float[frames];
        var amp = new float[Bins];
        var near = new float[Bins];
        int lo = (int)(60 / BinHz), hi = (int)(SalienceTop / BinHz);
        // each candidate's harmonics (and the points half way between them) as bins, worked out once
        int H = SalienceHarmonics;
        var at = new int[Candidates * H];
        var half = new int[Candidates * H];
        var weight = new float[Candidates * H];
        for (int j = 0; j < Candidates; j++)
        {
            double f = Fmin * Math.Pow(2, j / (double)StepsPerOctave), w = 1;
            for (int h = 1; h <= H; h++, w *= 0.84)
            {
                bool inside = h * f < SalienceTop;
                at[j * H + h - 1] = inside ? (int)Math.Round(h * f / BinHz) : 0;
                half[j * H + h - 1] = inside && h > 1 ? (int)Math.Round((h - 0.5) * f / BinHz) : 0;
                weight[j * H + h - 1] = inside ? (float)w : 0;
            }
        }
        for (int t = 0; t < frames; t++)
        {
            if ((t & 255) == 0) { cancel.ThrowIfCancellationRequested(); progress?.Invoke(0.3 * t / frames); }
            Spectrum(fft, l, r, t * Hop, window, re, im, power);
            double e = 0;
            for (int k = 0; k < Bins; k++)
            {
                amp[k] = MathF.Sqrt(MathF.Sqrt(power[k]));   // amplitude, compressed (square root)
                if (k >= lo && k <= hi) e += power[k];
            }
            energy[t] = (float)e;
            // a spectrum's value at a frequency: the larger of its bin and those either side (the peak may sit between)
            near[0] = 0;
            near[Bins - 1] = 0;
            for (int k = 1; k < Bins - 1; k++) near[k] = Math.Max(amp[k], Math.Max(amp[k - 1], amp[k + 1]));
            float best = 0;
            int row = t * Candidates;
            for (int j = 0; j < Candidates; j++)
            {
                float v = 0;
                int b = j * H;
                // (a pitch an octave too low has nothing at its odd half-steps: those count against it)
                for (int h = 0; h < H; h++) v += weight[b + h] * (near[at[b + h]] - 0.3f * near[half[b + h]]);
                v = Math.Max(0, v);
                salience[row + j] = v;
                if (v > best) best = v;
            }
            if (best > 0) for (int j = 0; j < Candidates; j++) salience[row + j] /= best;
        }

        // 2. the lead's path: the most salient pitches, kept from jumping about (Viterbi)
        var path = Track(salience, frames, cancel);
        salience = null!;
        progress?.Invoke(0.4);

        // 3. when something leads: the path's note holds a good part of the frame's sound (its harmonics' share of the
        // power, by the mask's own gains), held for a moment, the frame not near silence
        var share = new float[frames];
        var g = new float[Bins];
        for (int t = 0; t < frames; t++)
        {
            if ((t & 255) == 0) { cancel.ThrowIfCancellationRequested(); progress?.Invoke(0.4 + 0.15 * t / frames); }
            if (energy[t] <= 0) continue;
            Spectrum(fft, l, r, t * Hop, window, re, im, power);
            Array.Clear(g);
            Mask(power, Fmin * Math.Pow(2, path[t] / (double)StepsPerOctave), g);
            double held = 0, all = 0;
            for (int k = lo; k <= hi; k++) { held += g[k] * power[k]; all += power[k]; }
            share[t] = all > 0 ? (float)(held / all) : 0;
        }
        var voiced = Voicing(path, share, energy, frames);
        var pitch = new float[frames];
        int voicedFrames = 0;
        for (int t = 0; t < frames; t++) if (voiced[t] > 0) { voicedFrames++; pitch[t] = (float)(Fmin * Math.Pow(2, path[t] / (double)StepsPerOctave)); }
        l = r = null!;

        // 4. the lead's harmonics lifted out of each instrument (its own peaks), overlap-added into Sax; the rest written back
        var saxL = new float[n];
        var saxR = new float[n];
        var lanes = new Dictionary<string, float[]>();
        double saxEnergy = 0, allEnergy = 0;
        for (int si = 0; si < sources.Length; si++)
        {
            string file = Path.Combine(folder, sources[si] + ".wav");
            var (sl, sr) = Read(file);
            if (si == 0 && File.Exists(saxPath))
            {
                var (ol, or) = Read(saxPath);
                for (int i = 0; i < Math.Min(n, ol.Length); i++) { sl[i] += ol[i]; sr[i] += or[i]; }
            }
            var takenL = new float[n];
            var takenR = new float[n];
            Lift(fft, sl, sr, pitch, voiced, window, takenL, takenR, cancel, f => progress?.Invoke(0.55 + 0.4 * (si + f) / sources.Length));
            for (int i = 0; i < n; i++)
            {
                allEnergy += sl[i] * sl[i] + sr[i] * sr[i];
                saxEnergy += takenL[i] * takenL[i] + takenR[i] * takenR[i];
                sl[i] -= takenL[i];
                sr[i] -= takenR[i];
                saxL[i] += takenL[i];
                saxR[i] += takenR[i];
            }
            takenL = takenR = null!;
            Write(file + ".part", sl, sr);
            lanes[sources[si]] = LanePeaks(sl, sr);
        }

        // 5. written: sax.wav, then all of them put in place together (so a failure on the way leaves the song as it was)
        Write(saxPath + ".part", saxL, saxR);
        lanes[Id] = LanePeaks(saxL, saxR);
        foreach (var s in sources.Append(Id))
            File.Move(Path.Combine(folder, s + ".wav.part"), Path.Combine(folder, s + ".wav"), true);
        UpdatePeaks(Path.Combine(folder, "peaks.bin"), lanes);
        progress?.Invoke(1);
        return new Result(pitch, voicedFrames / (double)Math.Max(1, frames), allEnergy > 0 ? saxEnergy / allEnergy : 0, share);
    }

    /// <summary>One instrument's share of the lead, frame by frame: the harmonics of <paramref name="pitch"/> found in each channel, masked, overlap-added.</summary>
    private static void Lift(Fft fft, float[] l, float[] r, float[] pitch, float[] voiced, float[] window, float[] outL, float[] outR, CancellationToken cancel, Action<double> progress)
    {
        int n = l.Length;
        var re = new float[N];
        var im = new float[N];
        var gainL = new float[Bins];
        var gainR = new float[Bins];
        var pL = new float[Bins];
        var pR = new float[Bins];
        float norm = Overlap(window);
        for (int t = 0; t < pitch.Length; t++)
        {
            if ((t & 255) == 0) { cancel.ThrowIfCancellationRequested(); progress(t / (double)pitch.Length); }
            float v = voiced[t];
            if (v <= 0) continue;
            Frame(l, r, t * Hop, window, re, im);
            fft.Forward(re, im);
            // the two channels' spectra from the one transform (left real, right imaginary)
            for (int k = 0; k < Bins; k++)
            {
                int m = (N - k) & (N - 1);
                float lr = 0.5f * (re[k] + re[m]), li = 0.5f * (im[k] - im[m]);
                float rr = 0.5f * (im[k] + im[m]), ri = -0.5f * (re[k] - re[m]);
                pL[k] = lr * lr + li * li;
                pR[k] = rr * rr + ri * ri;
            }
            Array.Clear(gainL);
            Array.Clear(gainR);
            Mask(pL, pitch[t], gainL);
            Mask(pR, pitch[t], gainR);
            // masked spectra back into one transform: Z = L' + i R'
            for (int k = 0; k < Bins; k++)
            {
                int m = (N - k) & (N - 1);
                float lr = 0.5f * (re[k] + re[m]), li = 0.5f * (im[k] - im[m]);
                float rr = 0.5f * (im[k] + im[m]), ri = -0.5f * (re[k] - re[m]);
                float gl = gainL[k] * v, gr = gainR[k] * v;
                lr *= gl; li *= gl; rr *= gr; ri *= gr;
                // Z[k] = L'[k] + i R'[k]; Z[N-k] = conj(L'[k]) + i conj(R'[k])
                re[k] = lr - ri; im[k] = li + rr;
                if (m != k) { re[m] = lr + ri; im[m] = rr - li; }
            }
            fft.Inverse(re, im);
            int start = t * Hop - N / 2;
            for (int i = 0; i < N; i++)
            {
                int s = start + i;
                if ((uint)s >= (uint)n) continue;
                outL[s] += re[i] * window[i] / norm;
                outR[s] += im[i] * window[i] / norm;
            }
        }
    }

    // ---------------------------------------------------------------- pitch

    private static int[] Track(float[] salience, int frames, CancellationToken cancel)
    {
        int c = Candidates;
        var score = new float[c];
        var next = new float[c];
        var from = new short[frames * c];
        for (int j = 0; j < c; j++) score[j] = MathF.Log(salience[j] + 0.05f);
        for (int t = 1; t < frames; t++)
        {
            if ((t & 1023) == 0) cancel.ThrowIfCancellationRequested();
            int row = t * c;
            for (int j = 0; j < c; j++)
            {
                float best = float.NegativeInfinity;
                int arg = j;
                int a = Math.Max(0, j - Jump), b = Math.Min(c - 1, j + Jump);
                for (int i = a; i <= b; i++)
                {
                    float s = score[i] - JumpCost * Math.Abs(i - j);
                    if (s > best) { best = s; arg = i; }
                }
                next[j] = best + MathF.Log(salience[row + j] + 0.05f);
                from[row + j] = (short)arg;
            }
            // kept from growing without bound
            float top = next.Max();
            for (int j = 0; j < c; j++) score[j] = next[j] - top;
        }
        var path = new int[frames];
        int last = 0;
        for (int j = 1; j < c; j++) if (score[j] > score[last]) last = j;
        for (int t = frames - 1; t >= 0; t--)
        {
            path[t] = last;
            last = from[t * c + last];
        }
        return path;
    }

    /// <summary>
    /// Each frame's share of the lead (0–1): where the tracked note holds a good part of the frame's sound, is held for a
    /// moment, and the frame isn't near silence. Faded in and out over a few frames.
    /// </summary>
    private static float[] Voicing(int[] path, float[] share, float[] energy, int frames)
    {
        float loud = Percentile(energy, 0.95f);
        var on = new bool[frames];
        for (int t = 0; t < frames; t++)
        {
            // steady: within a semitone of the frames either side
            bool steady = (t == 0 || Math.Abs(path[t] - path[t - 1]) <= 5) && (t == frames - 1 || Math.Abs(path[t] - path[t + 1]) <= 5);
            on[t] = steady && share[t] >= VoicedShare && energy[t] >= loud * 1e-4f;
        }
        // short gaps closed and short blips dropped (about 70 ms)
        Close(on, 3, true);
        Close(on, 3, false);
        var v = new float[frames];
        for (int t = 0; t < frames; t++) v[t] = on[t] ? 1 : 0;
        // faded over 2 frames (46 ms) either way, so a note's start and end aren't cut
        var faded = new float[frames];
        for (int t = 0; t < frames; t++)
        {
            float m = 0;
            for (int d = -2; d <= 2; d++)
            {
                int u = t + d;
                if (u < 0 || u >= frames) continue;
                m = Math.Max(m, v[u] * (1 - Math.Abs(d) / 3f));
            }
            faded[t] = m;
        }
        return faded;
    }

    /// <summary>Runs of <paramref name="value"/>'s opposite shorter than <paramref name="len"/> frames turned to <paramref name="value"/>.</summary>
    private static void Close(bool[] on, int len, bool value)
    {
        int t = 0;
        while (t < on.Length)
        {
            if (on[t] == value) { t++; continue; }
            int s = t;
            while (t < on.Length && on[t] != value) t++;
            bool inside = s > 0 && t < on.Length;
            if (inside && t - s < len) for (int i = s; i < t; i++) on[i] = value;
        }
    }

    private static float Percentile(float[] a, float p)
    {
        var copy = a.Where(x => x > 0).ToArray();
        if (copy.Length == 0) return 0;
        Array.Sort(copy);
        return copy[Math.Min(copy.Length - 1, (int)(p * copy.Length))];
    }

    // ---------------------------------------------------------------- the mask

    /// <summary>
    /// The gains that lift the note at <paramref name="f0"/> out of a channel's power spectrum: each harmonic's peak found
    /// near where it should be, and kept as much as it stands above the valleys beside it (a Wiener-like gain).
    /// </summary>
    private static void Mask(float[] p, double f0, float[] gain)
    {
        double spacing = f0 / BinHz;
        int valley = (int)Math.Clamp(Math.Round(spacing / 2), 3, 10);
        float top = 0;
        for (int k = 1; k < Bins; k++) if (p[k] > top) top = p[k];
        if (top <= 0) return;
        for (int h = 1; h * f0 < MaskTop; h++)
        {
            double at = h * f0 / BinHz;
            int reach = (int)Math.Max(1, Math.Round(at * 0.015)), c = (int)Math.Round(at);
            int peak = -1;
            float pv = 0;
            for (int k = Math.Max(1, c - reach); k <= Math.Min(Bins - 2, c + reach); k++)
                if (p[k] > pv && p[k] >= p[k - 1] && p[k] >= p[k + 1]) { pv = p[k]; peak = k; }
            if (peak < 0 || pv < top * 1e-6f) continue;
            float floor = 0.5f * (p[Math.Max(0, peak - valley)] + p[Math.Min(Bins - 1, peak + valley)]);
            float g = Math.Clamp(1 - 2 * floor / pv, 0, 1);
            if (g <= 0) continue;
            for (int d = -3; d <= 3; d++)
            {
                int k = peak + d;
                if (k < 0 || k >= Bins) continue;
                float w = Math.Abs(d) <= 2 ? g : 0.4f * g;
                if (w > gain[k]) gain[k] = w;
            }
        }
    }

    // ---------------------------------------------------------------- frames

    private static void Frame(float[] l, float[] r, int center, float[] window, float[] re, float[] im)
    {
        int start = center - N / 2, n = l.Length;
        for (int i = 0; i < N; i++)
        {
            int s = start + i;
            bool inside = (uint)s < (uint)n;
            re[i] = inside ? l[s] * window[i] : 0;
            im[i] = inside ? r[s] * window[i] : 0;
        }
    }

    /// <summary>A frame's power, both channels averaged.</summary>
    private static void Spectrum(Fft fft, float[] l, float[] r, int center, float[] window, float[] re, float[] im, float[] power)
    {
        Frame(l, r, center, window, re, im);
        fft.Forward(re, im);
        for (int k = 0; k < Bins; k++)
        {
            int m = (N - k) & (N - 1);
            float lr = 0.5f * (re[k] + re[m]), li = 0.5f * (im[k] - im[m]);
            float rr = 0.5f * (im[k] + im[m]), ri = -0.5f * (re[k] - re[m]);
            power[k] = 0.5f * (lr * lr + li * li + rr * rr + ri * ri);
        }
    }

    /// <summary>The sum of the window squared over the frames covering a sample: what overlap-adding multiplies by.</summary>
    private static float Overlap(float[] window)
    {
        double s = 0;
        for (int i = 0; i < N; i += Hop) s += window[i] * window[i];
        // (the same at every offset for a periodic Hann at a hop that divides N by 4 or more)
        return (float)s;
    }

    // ---------------------------------------------------------------- files

    internal static (float[] L, float[] R) Read(string path)
    {
        using var reader = new WaveFileReader(path);
        var p = reader.ToSampleProvider();
        long frames = reader.SampleCount;
        var l = new float[frames];
        var r = new float[frames];
        var buf = new float[1 << 16];
        long at = 0;
        int got;
        while ((got = p.Read(buf, 0, buf.Length)) > 0 && at < frames)
            for (int i = 0; i + 1 < got && at < frames; i += 2, at++) { l[at] = buf[i]; r[at] = buf[i + 1]; }
        return (l, r);
    }

    private static void Write(string path, float[] l, float[] r)
    {
        using var w = new WaveFileWriter(path, new WaveFormat(SeparateTask.Rate, 16, 2));
        var buf = new float[1 << 16];
        for (int at = 0; at < l.Length;)
        {
            int n = Math.Min(buf.Length / 2, l.Length - at);
            for (int i = 0; i < n; i++)
            {
                buf[2 * i] = Math.Clamp(l[at + i], -1f, 1f);
                buf[2 * i + 1] = Math.Clamp(r[at + i], -1f, 1f);
            }
            w.WriteSamples(buf, 0, n * 2);
            at += n;
        }
    }

    /// <summary>Instruments' lanes drawn again (Sax's added, as <see cref="Stems.All"/>' last).</summary>
    private static void UpdatePeaks(string path, Dictionary<string, float[]> changed)
    {
        var lanes = Peaks.Read(path);
        if (lanes == null) return;
        if (lanes.Length < Stems.All.Length) Array.Resize(ref lanes, Stems.All.Length);
        for (int k = 0; k < lanes.Length; k++) lanes[k] ??= Array.Empty<float>();
        foreach (var (id, peaks) in changed) lanes[Array.FindIndex(Stems.All, s => s.Id == id)] = peaks;
        Peaks.Write(path, lanes);
    }

    private static float[] LanePeaks(float[] l, float[] r)
    {
        int block = SeparateTask.PeakBlock, count = (l.Length + block - 1) / block;
        var peaks = new float[count];
        for (int b = 0; b < count; b++)
        {
            float m = 0;
            for (int i = b * block; i < Math.Min(l.Length, (b + 1) * block); i++) m = Math.Max(m, Math.Max(Math.Abs(l[i]), Math.Abs(r[i])));
            peaks[b] = Math.Min(m, 1);
        }
        return peaks;
    }

    /// <summary>An in-place radix-2 complex FFT (forward unscaled, inverse scaled by 1/N).</summary>
    internal sealed class Fft
    {
        private readonly int n;
        private readonly float[] cos, sin;
        private readonly int[] rev;

        public Fft(int n)
        {
            this.n = n;
            cos = new float[n / 2];
            sin = new float[n / 2];
            for (int i = 0; i < n / 2; i++) { cos[i] = (float)Math.Cos(2 * Math.PI * i / n); sin[i] = (float)Math.Sin(2 * Math.PI * i / n); }
            rev = new int[n];
            int bits = (int)Math.Log2(n);
            for (int i = 0; i < n; i++)
            {
                int x = i, y = 0;
                for (int b = 0; b < bits; b++) { y = (y << 1) | (x & 1); x >>= 1; }
                rev[i] = y;
            }
        }

        public void Forward(float[] re, float[] im) => Run(re, im, -1);

        public void Inverse(float[] re, float[] im)
        {
            Run(re, im, 1);
            float s = 1f / n;
            for (int i = 0; i < n; i++) { re[i] *= s; im[i] *= s; }
        }

        private void Run(float[] re, float[] im, int sign)
        {
            for (int i = 0; i < n; i++)
            {
                int j = rev[i];
                if (j > i) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
            }
            for (int size = 2; size <= n; size <<= 1)
            {
                int half = size / 2, step = n / size;
                for (int start = 0; start < n; start += size)
                    for (int k = 0; k < half; k++)
                    {
                        float wr = cos[k * step], wi = sign * sin[k * step];
                        int a = start + k, b = a + half;
                        float tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr;
                        re[b] = re[a] - tr; im[b] = im[a] - ti;
                        re[a] += tr; im[a] += ti;
                    }
            }
        }
    }
}
