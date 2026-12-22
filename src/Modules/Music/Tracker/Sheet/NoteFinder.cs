namespace DaisysApp.Applets.Music.Tracker;

/// <summary>A note heard: start and end (s), MIDI key (concert pitch), loudness 0–1.</summary>
public sealed record HeardNote(double Start, double End, int Midi, float Amp);

/// <summary>How notes are read from the model's output: Basic Pitch's thresholds, the shortest note, the range, one at a time.</summary>
public sealed record FindOptions(double Onset, double Frame, double MinMs, int Low, int High, bool Mono, double JoinMs = 0);

/// <summary>
/// Basic Pitch's own note decoding (note_creation.output_to_notes_polyphonic, ported): note starts at the onset peaks
/// over a threshold, each held while its key's "sounding" stays up, then (its "melodia trick") notes grown from what's
/// left, loudest first. Then, for a one-note instrument, the strongest of notes that overlap.
/// </summary>
public static class NoteFinder
{
    private const int EnergyTol = 11;
    private const int K = Transcriber.Keys;

    /// <summary>The notes starting between two times (s).</summary>
    public static List<HeardNote> Find(Posteriors p, double from, double to, FindOptions o)
    {
        // a second either side, so notes crossing the edges come out whole
        int f0 = Math.Max(0, Transcriber.FrameAt(from) - 86), f1 = Math.Min(p.Count, Transcriber.FrameAt(to) + 86);
        int n = f1 - f0;
        var list = new List<HeardNote>();
        if (n < 3) return list;
        var frames = new float[n * K];
        var onsets = new float[n * K];
        int lo = Math.Clamp(o.Low - Transcriber.LowestKey, 0, K), hi = Math.Clamp(o.High - Transcriber.LowestKey + 1, 0, K);
        for (int t = 0; t < n; t++)
            for (int k = lo; k < hi; k++)
            {
                frames[t * K + k] = p.Note[(f0 + t) * K + k] / 255f;
                onsets[t * K + k] = p.Onset[(f0 + t) * K + k] / 255f;
            }
        InferOnsets(onsets, frames, n);

        int minLen = (int)Math.Round(o.MinMs / 1000 * Transcriber.Rate / Transcriber.Hop);
        float frameThresh = (float)o.Frame;
        var remaining = (float[])frames.Clone();
        var found = new List<(int Start, int End, int Key, float Amp)>();

        // onset peaks (higher than the frames either side) over the threshold, latest first
        var peaks = new List<(int T, int K)>();
        for (int t = 1; t < n - 1; t++)
            for (int k = lo; k < hi; k++)
            {
                float v = onsets[t * K + k];
                if (v >= o.Onset && v > onsets[(t - 1) * K + k] && v > onsets[(t + 1) * K + k]) peaks.Add((t, k));
            }
        for (int pi = peaks.Count - 1; pi >= 0; pi--)
        {
            var (start, key) = peaks[pi];
            if (start >= n - 1) continue;
            int i = start + 1, below = 0;
            while (i < n - 1 && below < EnergyTol)
            {
                below = remaining[i * K + key] < frameThresh ? below + 1 : 0;
                i++;
            }
            i -= below;
            if (i - start <= minLen) continue;
            Clear(remaining, start, i, key);
            found.Add((start, i, key, Mean(frames, start, i, key)));
        }

        // the melodia trick: from the loudest of what's left, out both ways while it stays up
        var heap = new PriorityQueue<(int T, int K), float>(Comparer<float>.Create((a, b) => b.CompareTo(a)));
        for (int t = 0; t < n; t++)
            for (int k = lo; k < hi; k++)
                if (remaining[t * K + k] > frameThresh) heap.Enqueue((t, k), remaining[t * K + k]);
        while (heap.TryDequeue(out var c, out float value))
        {
            if (remaining[c.T * K + c.K] != value || value <= frameThresh) continue;   // (already taken)
            int mid = c.T, key = c.K;
            remaining[mid * K + key] = 0;
            int i = mid + 1, below = 0;
            while (i < n - 1 && below < EnergyTol)
            {
                below = remaining[i * K + key] < frameThresh ? below + 1 : 0;
                ClearAt(remaining, i, key);
                i++;
            }
            int end = i - 1 - below;
            i = mid - 1;
            below = 0;
            while (i > 0 && below < EnergyTol)
            {
                below = remaining[i * K + key] < frameThresh ? below + 1 : 0;
                ClearAt(remaining, i, key);
                i--;
            }
            int start = i + 1 + below;
            if (end - start <= minLen) continue;
            found.Add((start, end, key, Mean(frames, start, end, key)));
        }

        foreach (var (s, e, key, amp) in found)
        {
            double ts = Transcriber.Time(f0 + s), te = Transcriber.Time(f0 + e);
            if (ts < from || ts >= to) continue;
            list.Add(new HeardNote(ts, te, key + Transcriber.LowestKey, amp));
        }
        if (o.JoinMs > 0) list = Join(list, o.JoinMs / 1000);
        if (o.Mono) list = OneAtATime(list, o.MinMs / 1000);
        list.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Midi.CompareTo(b.Midi));
        return list;
    }

    /// <summary>Onsets also where a key's "sounding" jumps (over 1 and 2 frames), scaled to the onsets' peak (as Basic Pitch).</summary>
    private static void InferOnsets(float[] onsets, float[] frames, int n)
    {
        var diff = new float[n * K];
        float maxDiff = 0, maxOnset = 0;
        for (int t = 2; t < n; t++)
            for (int k = 0; k < K; k++)
            {
                float d = Math.Min(frames[t * K + k] - frames[(t - 1) * K + k], frames[t * K + k] - frames[(t - 2) * K + k]);
                if (d < 0) d = 0;
                diff[t * K + k] = d;
                if (d > maxDiff) maxDiff = d;
            }
        foreach (var v in onsets) if (v > maxOnset) maxOnset = v;
        if (maxDiff <= 0) return;
        float scale = maxOnset / maxDiff;
        for (int i = 0; i < onsets.Length; i++) onsets[i] = Math.Max(onsets[i], diff[i] * scale);
    }

    private static void Clear(float[] r, int from, int to, int key)
    {
        for (int t = from; t < to; t++)
        {
            r[t * K + key] = 0;
            if (key < K - 1) r[t * K + key + 1] = 0;
            if (key > 0) r[t * K + key - 1] = 0;
        }
    }

    private static void ClearAt(float[] r, int t, int key) => Clear(r, t, t + 1, key);

    private static float Mean(float[] frames, int from, int to, int key)
    {
        double s = 0;
        for (int t = from; t < to; t++) s += frames[t * K + key];
        return (float)(s / Math.Max(1, to - from));
    }

    /// <summary>The same key again after a gap shorter than this: one note.</summary>
    private static List<HeardNote> Join(List<HeardNote> notes, double gap)
    {
        var result = new List<HeardNote>();
        foreach (var g in notes.GroupBy(x => x.Midi))
        {
            HeardNote? cur = null;
            foreach (var x in g.OrderBy(x => x.Start))
            {
                if (cur != null && x.Start - cur.End < gap) cur = cur with { End = Math.Max(cur.End, x.End), Amp = Math.Max(cur.Amp, x.Amp) };
                else { if (cur != null) result.Add(cur); cur = x; }
            }
            if (cur != null) result.Add(cur);
        }
        return result;
    }

    /// <summary>One note at a time: the loudest (for its length) of notes overlapping by more than half; the rest cut short.</summary>
    private static List<HeardNote> OneAtATime(List<HeardNote> notes, double minLength)
    {
        var kept = new List<HeardNote>();
        foreach (var x in notes.OrderByDescending(x => x.Amp * Math.Sqrt(x.End - x.Start)))
        {
            double len = x.End - x.Start;
            bool clash = kept.Any(k => Math.Min(k.End, x.End) - Math.Max(k.Start, x.Start) > 0.5 * Math.Min(len, k.End - k.Start));
            if (!clash) kept.Add(x);
        }
        kept.Sort((a, b) => a.Start.CompareTo(b.Start));
        var result = new List<HeardNote>();
        for (int i = 0; i < kept.Count; i++)
        {
            var x = kept[i];
            if (i + 1 < kept.Count && x.End > kept[i + 1].Start) x = x with { End = kept[i + 1].Start };
            if (x.End - x.Start >= minLength * 0.5) result.Add(x);
        }
        return result;
    }
}
