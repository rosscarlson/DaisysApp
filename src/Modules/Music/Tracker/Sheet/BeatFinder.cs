using System.IO;
using System.Text.Json;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>A song's beats (s), its tempo, beats in a bar and which beat is the first "one": beats.json.</summary>
public sealed class BeatInfo
{
    public int Version { get; set; }
    public double[] Beats { get; set; } = Array.Empty<double>();
    public double Bpm { get; set; }
    public int Meter { get; set; } = 4;
    /// <summary>The index of the first beat that starts a bar (0 … Meter − 1).</summary>
    public int Downbeat { get; set; }

    public static BeatInfo? Load(string folder)
    {
        try { return JsonSerializer.Deserialize<BeatInfo>(File.ReadAllText(Transcriber.BeatsFile(folder))); }
        catch { return null; }
    }
}

/// <summary>
/// Beat tracking as in Ellis (2007) / librosa: an onset strength (log-band spectral flux), the tempo from its
/// autocorrelation (weighted towards 120 BPM), beats by dynamic programming; then 3 or 4 beats in a bar, and where they
/// start, from where the harmony changes (beat-by-beat chroma) and the low end hits.
/// </summary>
public static class BeatFinder
{
    public const int Version = 1;
    private const int N = 2048, Hop = Transcriber.Hop, Rate = Transcriber.Rate;
    private const double Fps = (double)Rate / Hop;

    public static BeatInfo Find(float[] mix, float[] pitched)
    {
        var (env, low) = Onsets(mix);
        double tempo = Tempo(env);
        var beats = Track(env, Fps * 60 / tempo);
        var (meter, down, _) = Bars(beats, pitched, low);
        var times = beats.Select(f => (f * Hop + N / 2.0) / Rate).ToArray();
        double found = times.Length > 1 ? 60 * (times.Length - 1) / (times[^1] - times[0]) : tempo;
        return new BeatInfo { Version = Version, Beats = times, Bpm = Math.Round(found, 1), Meter = meter, Downbeat = down };
    }

    // ---------------------------------------------------------------- onset strength

    /// <summary>Per frame: the mean rise of 48 log-spaced bands' level (dB), all and under 200 Hz.</summary>
    private static (float[] All, float[] Low) Onsets(float[] x)
    {
        int frames = Math.Max(1, (x.Length - N) / Hop + 1);
        var bands = Bands(48, 40, 8000);
        int lowBands = bands.Count(b => b.Hz < 200);
        var db = new float[frames][];
        var fft = new LeadSplit.Fft(N);
        var re = new float[N];
        var im = new float[N];
        var win = Hann(N);
        float top = -200;
        for (int f = 0; f < frames; f++)
        {
            int s = f * Hop;
            for (int i = 0; i < N; i++) { re[i] = s + i < x.Length ? x[s + i] * win[i] : 0; im[i] = 0; }
            fft.Forward(re, im);
            var row = new float[bands.Length];
            for (int b = 0; b < bands.Length; b++)
            {
                double p = 0;
                foreach (var (bin, w) in bands[b].Weights) p += w * (re[bin] * re[bin] + im[bin] * im[bin]);
                row[b] = (float)(10 * Math.Log10(Math.Max(p, 1e-10)));
                if (row[b] > top) top = row[b];
            }
            db[f] = row;
        }
        var all = new float[frames];
        var low = new float[frames];
        for (int f = 1; f < frames; f++)
        {
            double a = 0, l = 0;
            for (int b = 0; b < bands.Length; b++)
            {
                double d = Math.Max(db[f][b], top - 80) - Math.Max(db[f - 1][b], top - 80);
                if (d <= 0) continue;
                a += d;
                if (b < lowBands) l += d;
            }
            all[f] = (float)(a / bands.Length);
            low[f] = (float)(l / Math.Max(1, lowBands));
        }
        return (Normalise(all), Normalise(low));
    }

    private sealed record Band(double Hz, (int Bin, float W)[] Weights);

    /// <summary>Triangular bands between log-spaced edges (each at least one bin).</summary>
    private static Band[] Bands(int count, double lo, double hi)
    {
        var edges = Enumerable.Range(0, count + 2).Select(i => lo * Math.Pow(hi / lo, i / (double)(count + 1))).ToArray();
        double binHz = (double)Rate / N;
        var list = new Band[count];
        for (int b = 0; b < count; b++)
        {
            double l = edges[b], c = edges[b + 1], h = edges[b + 2];
            var w = new List<(int, float)>();
            for (int k = (int)Math.Floor(l / binHz); k <= (int)Math.Ceiling(h / binHz) && k < N / 2; k++)
            {
                double f = k * binHz;
                double v = f <= c ? (f - l) / (c - l) : (h - f) / (h - c);
                if (v > 0) w.Add((k, (float)v));
            }
            if (w.Count == 0) w.Add(((int)Math.Round(c / binHz), 1f));
            list[b] = new Band(c, w.ToArray());
        }
        return list;
    }

    private static float[] Hann(int n) => Enumerable.Range(0, n).Select(i => (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n))).ToArray();

    private static float[] Normalise(float[] v)
    {
        double mean = v.Average(), sd = Math.Sqrt(v.Select(a => (a - mean) * (a - mean)).Average());
        if (sd <= 0) sd = 1;
        return v.Select(a => (float)(a / sd)).ToArray();
    }

    // ---------------------------------------------------------------- tempo and beats

    /// <summary>The onset strength's autocorrelation between 40 and 240 BPM, weighted by a log-normal around 120.</summary>
    private static double Tempo(float[] env)
    {
        double mean = env.Average();
        var e = env.Select(v => v - mean).ToArray();
        int min = (int)(Fps * 60 / 240), max = Math.Min(e.Length - 1, (int)(Fps * 60 / 40));
        if (max <= min + 2) return 120;
        var score = new double[max + 2];
        for (int lag = min; lag <= max + 1 && lag < e.Length; lag++)
        {
            double s = 0;
            for (int i = 0; i + lag < e.Length; i++) s += e[i] * e[i + lag];
            s /= e.Length - lag;
            double bpm = Fps * 60 / lag, octaves = Math.Log2(bpm / 120);
            score[lag] = s * Math.Exp(-0.5 * octaves * octaves);
        }
        int best = min;
        for (int lag = min; lag <= max; lag++) if (score[lag] > score[best]) best = lag;
        // (between the lags either side)
        double refined = best;
        if (best > min && best < max)
        {
            double a = score[best - 1], b = score[best], c = score[best + 1], d = a - 2 * b + c;
            if (d < 0) refined = best + 0.5 * (a - c) / d;
        }
        return Fps * 60 / refined;
    }

    /// <summary>Ellis' dynamic programme: each frame's best previous beat about a period back, then back from the end.</summary>
    private static int[] Track(float[] env, double period)
    {
        int n = env.Length;
        // the onset strength smoothed over a 32nd of a beat
        double sigma = Math.Max(1, period / 32);
        int r = (int)Math.Ceiling(3 * sigma);
        var local = new double[n];
        for (int i = 0; i < n; i++)
        {
            double s = 0;
            for (int k = -r; k <= r; k++) if (i + k >= 0 && i + k < n) s += env[i + k] * Math.Exp(-0.5 * k * k / (sigma * sigma));
            local[i] = s;
        }
        const double Tightness = 100;
        var cum = new double[n];
        var back = new int[n];
        int lo = (int)Math.Round(period / 2), hi = (int)Math.Round(2 * period);
        for (int i = 0; i < n; i++)
        {
            double best = double.NegativeInfinity;
            int arg = -1;
            for (int p = i - hi; p <= i - lo; p++)
            {
                if (p < 0) continue;
                double l = Math.Log((i - p) / period);
                double s = cum[p] - Tightness * l * l;
                if (s > best) { best = s; arg = p; }
            }
            cum[i] = local[i] + (arg >= 0 ? best : 0);
            back[i] = arg;
        }
        // the last beat: the best score in the last beat's worth (on a peak of the smoothed onsets)
        int last = n - 1;
        double top = double.NegativeInfinity;
        for (int i = Math.Max(0, n - (int)Math.Round(period)); i < n; i++) if (cum[i] > top) { top = cum[i]; last = i; }
        var beats = new List<int>();
        for (int i = last; i >= 0; i = back[i]) beats.Add(i);
        beats.Reverse();
        // weak beats at the ends (silence before the music starts, a fade)
        double rms = Math.Sqrt(local.Select(v => v * v).Average());
        int a = 0, b = beats.Count - 1;
        while (a < b && local[beats[a]] < 0.5 * rms) a++;
        while (b > a && local[beats[b]] < 0.5 * rms) b--;
        return beats.Skip(a).Take(b - a + 1).ToArray();
    }

    // ---------------------------------------------------------------- bars

    /// <summary>
    /// 3 or 4 beats a bar and the first "one": bars start where the harmony changes and the bass and kick land, so each
    /// beat's change (chroma against the last beat's) plus its low-end onset is compared at every phase of 3 and of 4.
    /// </summary>
    private static (int Meter, int Down, double Score) Bars(int[] beats, float[] pitched, float[] low)
    {
        if (beats.Length < 16) return (4, 0, 0);
        var chroma = Chroma(pitched, beats);
        int nb = beats.Length;
        var change = new double[nb];
        for (int b = 1; b < nb; b++)
        {
            double dot = 0;
            for (int k = 0; k < 12; k++) dot += chroma[b][k] * chroma[b - 1][k];
            change[b] = 1 - dot;
        }
        change[0] = change.Skip(1).Average();
        var hit = new double[nb];
        for (int b = 0; b < nb; b++)
        {
            double m = 0;
            for (int k = -3; k <= 3; k++) { int f = beats[b] + k; if (f >= 0 && f < low.Length) m = Math.Max(m, low[f]); }
            hit[b] = m;
        }
        var feature = Z(change).Zip(Z(hit), (c, h) => c + 0.5 * h).ToArray();

        (int Meter, int Down, double Score) best = (4, 0, double.NegativeInfinity);
        foreach (int meter in new[] { 4, 3 })
        {
            for (int phase = 0; phase < meter; phase++)
            {
                double on = 0, off = 0;
                int nOn = 0, nOff = 0;
                for (int b = 0; b < nb; b++)
                {
                    if ((b - phase) % meter == 0) { on += feature[b]; nOn++; } else { off += feature[b]; nOff++; }
                }
                double score = on / Math.Max(1, nOn) - off / Math.Max(1, nOff);
                // (3 needs to win clearly: most songs are in 4)
                if (meter == 3) score -= 0.1;
                if (score > best.Score) best = (meter, phase, score);
            }
        }
        return (best.Meter, best.Down, best.Score);
    }

    private static double[] Z(double[] v)
    {
        double mean = v.Average(), sd = Math.Sqrt(v.Select(a => (a - mean) * (a - mean)).Average());
        return v.Select(a => sd > 0 ? (a - mean) / sd : 0).ToArray();
    }

    /// <summary>Each beat's pitch classes (55 Hz–2 kHz), unit length.</summary>
    private static double[][] Chroma(float[] x, int[] beats)
    {
        var fft = new LeadSplit.Fft(N);
        var re = new float[N];
        var im = new float[N];
        var win = Hann(N);
        double binHz = (double)Rate / N;
        var pc = new int[N / 2];
        for (int k = 0; k < N / 2; k++)
        {
            double f = k * binHz;
            pc[k] = f < 55 || f > 2000 ? -1 : ((int)Math.Round(12 * Math.Log2(f / 440)) % 12 + 12 + 9) % 12;
        }
        var result = new double[beats.Length][];
        for (int b = 0; b < beats.Length; b++)
        {
            int from = beats[b], to = b + 1 < beats.Length ? beats[b + 1] : from + (b > 0 ? beats[b] - beats[b - 1] : 40);
            var c = new double[12];
            // (four frames across the beat are plenty)
            for (int j = 0; j < 4; j++)
            {
                int f = from + (to - from) * j / 4, s = f * Hop;
                for (int i = 0; i < N; i++) { re[i] = s + i >= 0 && s + i < x.Length ? x[s + i] * win[i] : 0; im[i] = 0; }
                fft.Forward(re, im);
                for (int k = 1; k < N / 2; k++) if (pc[k] >= 0) c[pc[k]] += Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
            }
            double norm = Math.Sqrt(c.Sum(v => v * v));
            result[b] = c.Select(v => norm > 0 ? v / norm : 1 / Math.Sqrt(12)).ToArray();
        }
        return result;
    }
}
