namespace DaisysApp.Applets.Music.Tracker;

public enum NoteGrid { Auto, Eighths, Swing, Sixteenths, Triplets }

/// <summary>One staff's clef.</summary>
public enum Clef { Treble, Bass }

/// <summary>A notehead as written: MIDI key, its staff step (octave × 7 + letter, C = 0), its alteration, the accidental shown (or none).</summary>
public sealed record Head(int Midi, int Step, int Alter, int? Shown);

/// <summary>
/// A note, chord or rest in a bar, in ticks (12 a beat) from the bar's start; tied on to the next one; part of a
/// triplet. Heads empty: a rest (Whole: a bar's rest).
/// </summary>
public sealed class Piece
{
    public int Tick { get; init; }
    public int Len { get; init; }
    public Head[] Heads { get; set; } = Array.Empty<Head>();
    public bool TieOut { get; set; }
    public bool TieIn { get; set; }
    public bool Whole { get; init; }
    public bool IsRest => Heads.Length == 0;
    public bool Triplet => Len is 4 or 8 || Tick % 3 != 0;
    /// <summary>The written value: 1 whole … 16 a sixteenth (a triplet's as the note it stands for), dotted or not.</summary>
    public (int Value, bool Dot) Shape => Len switch
    {
        48 => (1, false), 36 => (2, true), 24 => (2, false), 18 => (4, true), 12 => (4, false), 9 => (8, true),
        8 => (4, false), 6 => (8, false), 4 => (8, false), 3 => (16, false), _ => (16, false),
    };
}

public sealed class Measure
{
    public int Number { get; init; }
    public double Start { get; init; }
    public double End { get; init; }
    public List<Piece>[] Staves { get; init; } = Array.Empty<List<Piece>>();
}

/// <summary>How the notes are put on the page: the beat (tempo ×, beats a bar, where bar 1 starts), the grid, the key.</summary>
public sealed class ScoreOptions
{
    public double TempoFactor { get; set; } = 1;
    public int Meter { get; set; }          // 0: as found
    public int Shift { get; set; }          // beats bar 1 is moved by
    public NoteGrid Grid { get; set; }
    public int? Fifths { get; set; }        // the concert key's signature (null: found from the notes)
    public bool Minor { get; set; }
    public int Transpose { get; set; }      // semitones from concert to written
    public bool Grand { get; set; }         // two staves (piano, Other)
    public bool Mono { get; set; }          // one note at a time: the loudest where two land together
}

/// <summary>Bars of written notes from notes heard: quantised to the song's beats, split into values that can be written, spelled in the key.</summary>
public sealed class Score
{
    public const int TicksPerBeat = 12;
    public int Meter { get; private init; }
    public int Fifths { get; private init; }
    public int ConcertFifths { get; private init; }
    public bool Minor { get; private init; }
    public NoteGrid Grid { get; private init; }
    public double Bpm { get; private init; }
    public Clef[] Clefs { get; private init; } = { Clef.Treble };
    public List<Measure> Measures { get; } = new();

    private double[] beats = Array.Empty<double>();
    private double firstBar;   // in beats (of 'beats'), where bar 1 starts
    private int firstMeasure;  // Measures[0]'s bar from there

    public int BarTicks => Meter * TicksPerBeat;

    public static Score Build(IReadOnlyList<HeardNote> notes, BeatInfo info, ScoreOptions o, double duration)
    {
        var beats = Beats(info, o.TempoFactor);
        int meter = o.Meter > 0 ? o.Meter : info.Meter is 3 or 4 ? info.Meter : 4;
        int down = (int)Math.Round(info.Downbeat * o.TempoFactor) + o.Shift;
        int phase = ((down % meter) + meter) % meter;
        double firstBar = phase > 0 ? phase - meter : 0;
        double bpm = beats.Length > 1 ? 60 * (beats.Length - 1) / (beats[^1] - beats[0]) : 120;

        // the key: given, or Krumhansl's profiles against how long each pitch class sounds
        var (fifths, minor) = o.Fifths is { } f ? (f, o.Minor) : FindKey(notes);
        int written = TransposeFifths(fifths, o.Transpose);

        var grid = o.Grid == NoteGrid.Auto ? FindGrid(notes, beats) : o.Grid;
        int step = grid switch { NoteGrid.Sixteenths => 3, NoteGrid.Eighths => 6, _ => 4 };
        int Tick(double t)
        {
            double pos = (BeatPos(beats, t) - firstBar) * TicksPerBeat;
            int q = (int)Math.Round(pos / step) * step;
            if (grid == NoteGrid.Swing)
            {
                // long-short pairs are written as even eighths: the triplet's 2nd and 3rd both are the "and"
                int r = ((q % TicksPerBeat) + TicksPerBeat) % TicksPerBeat;
                if (r is 4 or 8) q += 6 - r;
            }
            return q;
        }
        int minLen = grid == NoteGrid.Swing ? 6 : step;

        // the staves: one, or two split at middle C; a one-staff part's clef from where its notes sit
        var writtenNotes = notes.Select(n => (Start: Tick(n.Start), End: Tick(n.End), Midi: n.Midi + o.Transpose, n.Amp)).ToList();
        Clef[] clefs;
        if (o.Grand) clefs = new[] { Clef.Treble, Clef.Bass };
        else
        {
            var sorted = writtenNotes.Select(n => n.Midi).OrderBy(m => m).ToList();
            clefs = new[] { sorted.Count > 0 && sorted[sorted.Count / 2] < 57 ? Clef.Bass : Clef.Treble };
        }

        int bar = meter * TicksPerBeat;
        int lastTick = Math.Max(Tick(duration), writtenNotes.Count > 0 ? writtenNotes.Max(n => Math.Max(n.End, n.Start + minLen)) : 0);
        int firstTick = Math.Min(0, writtenNotes.Count > 0 ? writtenNotes.Min(n => n.Start) : 0);
        int m0 = FloorDiv(firstTick, bar), m1 = Math.Max(m0, FloorDiv(lastTick - 1, bar));

        var score = new Score
        {
            Meter = meter, Fifths = written, ConcertFifths = fifths, Minor = minor, Grid = grid, Bpm = bpm, Clefs = clefs,
            beats = beats, firstBar = firstBar, firstMeasure = m0,
        };
        var staves = new List<Piece>[clefs.Length][];
        for (int s = 0; s < clefs.Length; s++)
        {
            var mine = writtenNotes.Where(n => clefs.Length == 1 || (s == 0 ? n.Midi >= 60 : n.Midi < 60)).ToList();
            if (o.Mono) mine = mine.GroupBy(n => n.Start).Select(g => g.OrderByDescending(n => n.Amp).First()).ToList();
            staves[s] = Voice(mine, minLen, m0 * bar, (m1 + 1) * bar, bar, meter);
        }
        for (int m = m0; m <= m1; m++)
        {
            score.Measures.Add(new Measure
            {
                Number = m - m0 + 1,
                Start = TimeAt(beats, firstBar + (double)m * meter),
                End = TimeAt(beats, firstBar + (double)(m + 1) * meter),
                Staves = staves.Select(s => s[m - m0]).ToArray(),
            });
        }
        score.Spell();
        return score;
    }

    /// <summary>Where a time falls: the bar's index in Measures and ticks into it (−1 before the first).</summary>
    public (int Measure, double Tick) Locate(double t)
    {
        if (Measures.Count == 0) return (-1, 0);
        double ticks = (BeatPos(beats, t) - firstBar) * TicksPerBeat;
        int m = (int)Math.Floor(ticks / BarTicks) - firstMeasure;
        if (m < 0) return (-1, 0);
        if (m >= Measures.Count) return (Measures.Count, 0);
        return (m, ticks - (m + firstMeasure) * (double)BarTicks);
    }

    private static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);

    // ---------------------------------------------------------------- beats

    private static double[] Beats(BeatInfo info, double factor)
    {
        var b = info.Beats;
        if (b.Length < 2) return new[] { 0.0, 0.5 };
        if (factor > 1.5)
        {
            var d = new List<double>(b.Length * 2);
            for (int i = 0; i < b.Length - 1; i++) { d.Add(b[i]); d.Add(0.5 * (b[i] + b[i + 1])); }
            d.Add(b[^1]);
            return d.ToArray();
        }
        if (factor < 0.75) return b.Where((_, i) => i % 2 == 0).ToArray();
        return b;
    }

    /// <summary>A time (s) as a position in beats (0 = the first beat), straight on past either end.</summary>
    private static double BeatPos(double[] b, double t)
    {
        int n = b.Length;
        if (t <= b[0]) return (t - b[0]) / (b[1] - b[0]);
        if (t >= b[n - 1]) return n - 1 + (t - b[n - 1]) / (b[n - 1] - b[n - 2]);
        int i = Array.BinarySearch(b, t);
        if (i < 0) i = ~i - 1;
        return i + (t - b[i]) / (b[i + 1] - b[i]);
    }

    private static double TimeAt(double[] b, double pos)
    {
        int n = b.Length;
        if (pos <= 0) return b[0] + pos * (b[1] - b[0]);
        if (pos >= n - 1) return b[n - 1] + (pos - (n - 1)) * (b[n - 1] - b[n - 2]);
        int i = (int)Math.Floor(pos);
        return b[i] + (pos - i) * (b[i + 1] - b[i]);
    }

    /// <summary>Swung, straight or sixteenths, from where the notes start within the beat.</summary>
    private static NoteGrid FindGrid(IReadOnlyList<HeardNote> notes, double[] beats)
    {
        int straight = 0, swung = 0, sixteenths = 0;
        foreach (var n in notes)
        {
            double p = BeatPos(beats, n.Start), f = p - Math.Floor(p);
            if (f is > 0.42 and < 0.58) straight++;
            else if (f is > 0.6 and < 0.75) swung++;
            else if (f is > 0.18 and < 0.32 or > 0.78 and < 0.9) sixteenths++;
        }
        if (swung > 1.2 * straight && swung > sixteenths) return NoteGrid.Swing;
        if (sixteenths > 0.6 * straight && sixteenths > swung) return NoteGrid.Sixteenths;
        return NoteGrid.Eighths;
    }

    // ---------------------------------------------------------------- notes into bars

    /// <summary>
    /// A staff's notes as one line of chords and rests: chords start where notes do and last to the next start (or their
    /// end), gaps are rests; then cut at the bar lines and into values that can be written, tied.
    /// </summary>
    private static List<Piece>[] Voice(List<(int Start, int End, int Midi, float Amp)> notes, int minLen, int from, int to, int bar, int meter)
    {
        var events = new List<(int S, int E, int[] Midi)>();
        var byStart = notes.Where(n => n.Start >= from && n.Start < to).ToLookup(n => n.Start);
        var starts = byStart.Select(g => g.Key).OrderBy(s => s).ToList();
        for (int i = 0; i < starts.Count; i++)
        {
            int s = starts[i];
            var chord = byStart[s].ToList();
            int end = Math.Max(chord.Max(n => n.End), s + minLen);
            if (i + 1 < starts.Count) end = Math.Min(end, starts[i + 1]);
            end = Math.Min(end, to);
            if (end <= s) continue;
            events.Add((s, end, chord.Select(n => n.Midi).Distinct().OrderBy(m => m).ToArray()));
        }
        // rests between
        var line = new List<(int S, int E, int[] Midi)>();
        int at = from;
        foreach (var e in events)
        {
            if (e.S > at) line.Add((at, e.S, Array.Empty<int>()));
            line.Add(e);
            at = e.E;
        }
        if (at < to) line.Add((at, to, Array.Empty<int>()));

        int count = (to - from) / bar;
        var bars = new List<Piece>[count];
        for (int m = 0; m < count; m++) bars[m] = new List<Piece>();
        foreach (var (s, e, midi) in line)
        {
            int a = s;
            Piece? last = null;
            while (a < e)
            {
                int m = (a - from) / bar, barStart = from + m * bar;
                int b = Math.Min(e, barStart + bar);
                foreach (var (tick, len, whole) in Split(a - barStart, b - barStart, bar, meter, midi.Length == 0))
                {
                    var p = new Piece { Tick = tick, Len = len, Whole = whole, TieIn = last != null && midi.Length > 0 };
                    p.Heads = midi.Select(x => new Head(x, 0, 0, null)).ToArray();
                    if (last != null && midi.Length > 0) last.TieOut = true;
                    bars[m].Add(p);
                    last = p;
                }
                a = b;
            }
        }
        return bars;
    }

    private static readonly int[] Values = { 48, 36, 24, 18, 12, 9, 8, 6, 4, 3 };

    /// <summary>Ticks a to b of a bar as written values: the longest that starts where it may and doesn't hide a beat it shouldn't.</summary>
    private static IEnumerable<(int Tick, int Len, bool Whole)> Split(int a, int b, int bar, int meter, bool rest)
    {
        if (rest && a == 0 && b == bar) { yield return (0, bar, true); yield break; }
        while (a < b)
        {
            int len = 0;
            foreach (int d in Values)
                if (a + d <= b && Fits(a, d, bar, meter)) { len = d; break; }
            if (len == 0) len = b - a;   // (a grid's odd remainder)
            yield return (a, len, false);
            a += len;
        }
    }

    private static bool Fits(int a, int d, int bar, int meter)
    {
        const int B = TicksPerBeat;
        int inBeat = a % B, half = meter == 4 ? 2 * B : -1;
        bool crossesHalf = half > 0 && a < half && a + d > half;
        return d switch
        {
            48 => a == 0 && bar == 48,
            36 => a == 0 && bar >= 36,
            24 => inBeat == 0 && (meter == 4 ? a % 24 == 0 : a + 24 <= bar),
            18 => (inBeat == 0 || inBeat == 6) && !crossesHalf && (inBeat == 0 || a + 18 == (a / B + 2) * B),
            12 => (inBeat == 0 || inBeat == 6) && !crossesHalf && (inBeat == 0 || meter != 4 || a % 24 == 6),
            9 => (inBeat == 0 || inBeat == 3) && inBeat + 9 <= B,
            8 => inBeat % 4 == 0 && inBeat + 8 <= B,
            6 => inBeat % 3 == 0 && inBeat + 6 <= B,
            4 => inBeat % 4 == 0 && inBeat + 4 <= B,
            3 => inBeat % 3 == 0 && inBeat + 3 <= B,
            _ => false,
        };
    }

    // ---------------------------------------------------------------- keys and spelling

    private static readonly double[] MajorProfile = { 6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88 };
    private static readonly double[] MinorProfile = { 6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17 };
    // a major key's signature by its tonic's pitch class (F♯/G♭ as G♭)
    private static readonly int[] FifthsOfMajor = { 0, -5, 2, -3, 4, -1, -6, 1, -4, 3, -2, 5 };

    public static (int Fifths, bool Minor) FindKey(IEnumerable<HeardNote> notes)
    {
        var h = new double[12];
        foreach (var n in notes) h[((n.Midi % 12) + 12) % 12] += (n.End - n.Start) * n.Amp;
        if (h.Sum() <= 0) return (0, false);
        (double R, int Tonic, bool Minor) best = (double.NegativeInfinity, 0, false);
        for (int tonic = 0; tonic < 12; tonic++)
            foreach (bool minor in new[] { false, true })
            {
                var prof = minor ? MinorProfile : MajorProfile;
                double r = Correlation(h, Enumerable.Range(0, 12).Select(i => prof[((i - tonic) % 12 + 12) % 12]).ToArray());
                if (r > best.R) best = (r, tonic, minor);
            }
        int major = best.Minor ? (best.Tonic + 3) % 12 : best.Tonic;
        return (FifthsOfMajor[major], best.Minor);
    }

    private static double Correlation(double[] a, double[] b)
    {
        double ma = a.Average(), mb = b.Average(), s = 0, sa = 0, sb = 0;
        for (int i = 0; i < a.Length; i++) { s += (a[i] - ma) * (b[i] - mb); sa += (a[i] - ma) * (a[i] - ma); sb += (b[i] - mb) * (b[i] - mb); }
        return sa > 0 && sb > 0 ? s / Math.Sqrt(sa * sb) : 0;
    }

    /// <summary>A signature moved by some semitones (−6 … 5: G♭ rather than F♯).</summary>
    public static int TransposeFifths(int fifths, int semitones)
    {
        int f = fifths + 7 * semitones;
        return (((f + 6) % 12) + 12) % 12 - 6;
    }

    private static readonly string[] MajorNames = { "C", "G", "D", "A", "E", "B", "F♯", "C♯" };
    private static readonly string[] MajorFlatNames = { "C", "F", "B♭", "E♭", "A♭", "D♭", "G♭", "C♭" };
    private static readonly string[] MinorNames = { "A", "E", "B", "F♯", "C♯", "G♯", "D♯", "A♯" };
    private static readonly string[] MinorFlatNames = { "A", "D", "G", "C", "F", "B♭", "E♭", "A♭" };

    public static string KeyName(int fifths, bool minor) =>
        (fifths >= 0 ? (minor ? MinorNames : MajorNames)[Math.Min(7, fifths)] : (minor ? MinorFlatNames : MajorFlatNames)[Math.Min(7, -fifths)])
        + (minor ? "m" : "");

    private static readonly int[] LetterPc = { 0, 2, 4, 5, 7, 9, 11 };   // C D E F G A B
    private static readonly int[] SharpOrder = { 3, 0, 4, 1, 5, 2, 6 };  // F C G D A E B
    private static readonly int[] FlatOrder = { 6, 2, 5, 1, 4, 0, 3 };   // B E A D G C F

    /// <summary>Each letter's alteration in a signature.</summary>
    public static int[] KeyAlters(int fifths)
    {
        var alter = new int[7];
        for (int i = 0; i < Math.Abs(fifths); i++) alter[fifths > 0 ? SharpOrder[i] : FlatOrder[i]] = fifths > 0 ? 1 : -1;
        return alter;
    }

    /// <summary>A key's letter and alteration in a signature: the key's own note, else a sharp (sharp keys) or flat.</summary>
    public static (int Letter, int Alter) Spell(int midi, int fifths)
    {
        int pc = ((midi % 12) + 12) % 12;
        var key = KeyAlters(fifths);
        for (int l = 0; l < 7; l++) if (((LetterPc[l] + key[l]) % 12 + 12) % 12 == pc) return (l, key[l]);
        int white = Array.IndexOf(LetterPc, pc);
        if (white >= 0) return (white, 0);
        bool sharps = fifths > 0 || (fifths == 0 && pc is 1 or 6 or 8);
        return sharps ? (Array.IndexOf(LetterPc, pc - 1), 1) : (Array.IndexOf(LetterPc, (pc + 1) % 12), -1);
    }

    /// <summary>Every head's letter, octave and the accidentals a bar needs (cleared at each bar line).</summary>
    private void Spell()
    {
        var key = KeyAlters(Fifths);
        foreach (var m in Measures)
            foreach (var staff in m.Staves)
            {
                var now = new Dictionary<int, int>();
                foreach (var p in staff)
                {
                    p.Heads = p.Heads.Select(h =>
                    {
                        var (letter, alter) = Spell(h.Midi, Fifths);
                        int octave = (h.Midi - alter) / 12 - 1;
                        int step = octave * 7 + letter;
                        int current = now.TryGetValue(step, out int a) ? a : key[letter];
                        int? shown = null;
                        if (!p.TieIn && alter != current) { shown = alter; now[step] = alter; }
                        return new Head(h.Midi, step, alter, shown);
                    }).ToArray();
                }
            }
    }
}
