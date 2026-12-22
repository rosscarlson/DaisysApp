using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Music → Tracker's sheet: one instrument's part written out (<see cref="SheetView"/>), with how it's written (for
/// which sax, key, time, beat, grid, one note at a time) above it; bars picked can be tried again another way, looped
/// or saved alone (MusicXML).
/// </summary>
public sealed class SheetPanel : Border
{
    public static readonly (string Text, string Value, int Semitones)[] Instruments =
    {
        (T("Concert"), "concert", 0), (T("Alto sax (E♭)"), "alto", 9), (T("Tenor sax (B♭)"), "tenor", 14),
        (T("Soprano sax (B♭)"), "soprano", 2), (T("Baritone sax (E♭)"), "bari", 21),
    };

    private readonly TrackerSettings settings;
    private readonly Func<int> practiceSemitones;
    private readonly SheetView view = new();
    private readonly ScrollViewer scroller;
    private readonly TextBlock title = Ui.Header("");
    private readonly TextBlock info = Ui.Secondary();
    private readonly TextBlock picked = Ui.Secondary();
    private readonly StackPanel options = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button again, loop, reset;
    private Song? song;
    private string stem = "";
    private Posteriors? posteriors;
    private BeatInfo? beats;
    private SheetState state = new();
    private List<HeardNote> baseNotes = new();
    private Score? score;
    private int lastTop = -1;
    private bool building;

    /// <summary>Play from a time (s).</summary>
    public event Action<double>? Seek;
    /// <summary>Loop between two times (s).</summary>
    public event Action<double, double>? Loop;
    public event Action? Closed;

    public SheetPanel(TrackerSettings settings, Func<int> practiceSemitones)
    {
        this.settings = settings;
        this.practiceSemitones = practiceSemitones;
        var save = Ui.IconButton("\uE74E", T("Save…"), T("MusicXML (MuseScore and the like): the bars picked, or all"), Save);
        var close = Ui.IconButton("\uE711", "", T("Close"), Close);
        var head = Ui.HeaderRow(title, save, Ui.Spaced(close));

        again = Ui.IconButton("\uE72C", T("Try again"), T("Read the bars picked another way (each click the next)"), TryAgain);
        loop = Ui.IconButton("\uE8EE", T("Loop them"), null, () => { if (Picked() is { } r) Loop?.Invoke(r.Start, r.End); });
        reset = Ui.IconButton("\uE7A7", T("As first heard"), null, () => SetTake(0));
        picked.VerticalAlignment = VerticalAlignment.Center;
        picked.Margin = new Thickness(0, 0, 12, 0);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8), Children = { picked, again, Ui.Spaced(loop), Ui.Spaced(reset) } };

        scroller = new ScrollViewer { Content = view, Height = 520, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        view.Picked += (_, _) => ShowPicked();
        view.Seek += t => Seek?.Invoke(t);
        info.Margin = new Thickness(0, 6, 0, 0);

        Child = Ui.Card(new StackPanel { Children = { head, options, info, actions, scroller } }, new Thickness(0, 0, 0, 12));
        Visibility = Visibility.Collapsed;
        ShowPicked();
    }

    public string Stem => stem;
    public string? SongId => song?.Id;
    public bool IsOpen => Visibility == Visibility.Visible;

    /// <summary>Shows a stem's part (its notes found already: <see cref="Separator.Transcribe"/>).</summary>
    public bool Open(Song s, string stemId)
    {
        posteriors = Posteriors.Load(Transcriber.NotesFile(s.Folder, stemId));
        beats = BeatInfo.Load(s.Folder);
        if (posteriors == null || beats == null) return false;
        song = s;
        stem = stemId;
        state = SheetState.Load(s.Folder);
        title.Text = F("Sheet music: {0}", Stems.All.FirstOrDefault(x => x.Id == stemId)?.Name ?? stemId);
        Visibility = Visibility.Visible;
        view.Select(-1, -1);
        lastTop = -1;
        BuildOptions();
        FindNotes();
        return true;
    }

    public void Close()
    {
        Visibility = Visibility.Collapsed;
        song = null;
        posteriors = null;
        score = null;
        view.SetScore(null);
        Closed?.Invoke();
    }

    /// <summary>Where the song is (the bar lit, scrolled to while it plays).</summary>
    public void SetTime(double seconds, bool playing)
    {
        if (score == null || !IsOpen) return;
        view.SetTime(seconds);
        if (!playing) return;
        var (m, _) = score.Locate(seconds);
        if (m < 0 || m >= score.Measures.Count) return;
        if (view.TopOf(m) is { } top && (int)top != lastTop)
        {
            lastTop = (int)top;
            if (top < scroller.VerticalOffset || top + 120 > scroller.VerticalOffset + scroller.ViewportHeight)
                scroller.ScrollToVerticalOffset(Math.Max(0, top - 8));
        }
    }

    /// <summary>The practice key or the sax changed: written again.</summary>
    public void Rewrite()
    {
        if (IsOpen) Build();
    }

    // ---------------------------------------------------------------- the options

    private bool Mono => state.Mono.TryGetValue(stem, out bool m) ? m : Takes.Part(stem).Mono;

    private void BuildOptions()
    {
        building = true;
        options.Children.Clear();
        var instrument = Ui.Choice(Instruments.Select(i => (i.Text, i.Value)), settings.WrittenFor, v => { settings.WrittenFor = v; settings.SaveSoon(); Build(); }, 150);
        instrument.ToolTip = T("Written for");

        var keys = new List<(string, int)> { (T("Key: found"), 99) };
        for (int f = -6; f <= 6; f++) keys.Add(($"{Score.KeyName(f, false)} / {Score.KeyName(f, true)}", f));
        var key = Ui.Choice(keys, state.Fifths ?? 99, v => { state.Fifths = v == 99 ? null : v; Changed(); }, 120);
        key.ToolTip = T("The song's key (concert)");

        var meter = Ui.Choice(new[] { (T("Time: found"), 0), ("4/4", 4), ("3/4", 3), ("2/4", 2) }, state.Meter, v => { state.Meter = v; Changed(); }, 110);
        meter.ToolTip = T("Beats in a bar");

        var tempo = Ui.Choice(new[] { (T("Beat: found"), 1.0), (T("Half as fast"), 0.5), (T("Twice as fast"), 2.0) }, state.Tempo, v => { state.Tempo = v; Changed(); }, 120);
        tempo.ToolTip = T("If the beat came out twice or half the song's");

        var earlier = Ui.IconButton("\uE76B", "", T("Bar 1 a beat earlier"), () => { state.Shift--; Changed(); });
        var later = Ui.IconButton("\uE76C", "", T("Bar 1 a beat later"), () => { state.Shift++; Changed(); });

        var grid = Ui.Choice(new[] { (T("Notes: found"), NoteGrid.Auto), (T("Eighths"), NoteGrid.Eighths), (T("Swing eighths"), NoteGrid.Swing), (T("Sixteenths"), NoteGrid.Sixteenths), (T("Triplets"), NoteGrid.Triplets) },
            state.Grid, v => { state.Grid = v; Changed(); }, 130);
        grid.ToolTip = T("The shortest notes written");

        var mono = Ui.Chip(T("One note at a time"), Mono, T("For a sax, a voice, a bass line"));
        Ui.OnToggle(mono, on => { if (building) return; state.Mono[stem] = on; state.Save(song!.Folder); FindNotes(); });

        foreach (var c in new FrameworkElement[] { instrument, key, meter, tempo, earlier, later, grid, mono })
        {
            c.Margin = new Thickness(0, 0, c == earlier ? 2 : 8, 0);
            c.VerticalAlignment = VerticalAlignment.Center;
            options.Children.Add(c);
        }
        building = false;
    }

    private void Changed()
    {
        if (building || song == null) return;
        state.Save(song.Folder);
        Build();
    }

    // ---------------------------------------------------------------- notes and the score

    /// <summary>The whole part read as first heard, then the stretches tried again put in.</summary>
    private void FindNotes()
    {
        if (posteriors == null || song == null) return;
        baseNotes = NoteFinder.Find(posteriors, 0, song.Duration + 1, Takes.Options(stem, 0, Mono));
        Build();
    }

    private List<HeardNote> Notes()
    {
        var retakes = state.Retakes.TryGetValue(stem, out var r) ? r : new();
        if (retakes.Count == 0 || posteriors == null) return baseNotes;
        var notes = baseNotes.Where(n => !retakes.Any(x => n.Start >= x.Start && n.Start < x.End)).ToList();
        foreach (var x in retakes) notes.AddRange(NoteFinder.Find(posteriors, x.Start, x.End, Takes.Options(stem, x.Take, Mono)));
        notes.Sort((a, b) => a.Start.CompareTo(b.Start));
        return notes;
    }

    private void Build()
    {
        if (song == null || beats == null) return;
        var (from, to) = view.Selection;
        var notes = Notes();
        var o = new ScoreOptions
        {
            TempoFactor = state.Tempo, Meter = state.Meter, Shift = state.Shift, Grid = state.Grid, Fifths = state.Fifths,
            Transpose = Transpose, Grand = Takes.Part(stem).Grand, Mono = Mono,
        };
        score = Score.Build(notes, beats, o, song.Duration);
        view.SetScore(score);
        if (from >= 0 && to < score.Measures.Count) view.Select(from, to);
        string concert = Score.KeyName(score.ConcertFifths, score.Minor);
        string written = Score.KeyName(Score.TransposeFifths(score.ConcertFifths, Transpose), score.Minor);
        string grid = score.Grid switch { NoteGrid.Swing => T("swing"), NoteGrid.Sixteenths => T("sixteenths"), NoteGrid.Triplets => T("triplets"), _ => T("eighths") };
        info.Text = (Transpose % 12 != 0 || settings.WrittenFor != "concert" ? F("Concert {0}, written in {1}", concert, written) : F("In {0}", concert))
            + $" · {score.Meter}/4 · {score.Bpm:0} BPM · {grid} · " + F("{0} notes", notes.Count);
        ShowPicked();
    }

    private int Transpose => (Instruments.FirstOrDefault(i => i.Value == settings.WrittenFor).Semitones) + practiceSemitones();

    // ---------------------------------------------------------------- bars picked

    private (double Start, double End, int From, int To)? Picked()
    {
        var (a, b) = view.Selection;
        if (score == null || a < 0 || b >= score.Measures.Count) return null;
        return (Math.Max(0, score.Measures[a].Start), score.Measures[b].End, a, b);
    }

    private int TakeOf((double Start, double End, int From, int To) r) =>
        state.Retakes.TryGetValue(stem, out var list) && list.FirstOrDefault(x => r.Start + 0.01 >= x.Start && r.Start < x.End) is { } t ? t.Take : 0;

    private void ShowPicked()
    {
        var r = Picked();
        again.IsEnabled = loop.IsEnabled = r != null;
        reset.IsEnabled = r is { } p && TakeOf(p) != 0;
        if (r is not { } q || score == null) { picked.Text = T("No bars picked"); return; }
        string bars = q.From == q.To ? F("Bar {0}", score.Measures[q.From].Number) : F("Bars {0}–{1}", score.Measures[q.From].Number, score.Measures[q.To].Number);
        picked.Text = bars + ": " + Takes.All[TakeOf(q)].Name;
    }

    private void TryAgain()
    {
        if (Picked() is not { } r) return;
        SetTake((TakeOf(r) + 1) % Takes.All.Length);
    }

    private void SetTake(int take)
    {
        if (Picked() is not { } r || song == null) return;
        if (!state.Retakes.TryGetValue(stem, out var list)) state.Retakes[stem] = list = new();
        // what's there already, cut around the bars picked
        var kept = new List<SheetState.Retake>();
        foreach (var x in list)
        {
            if (x.End <= r.Start || x.Start >= r.End) { kept.Add(x); continue; }
            if (x.Start < r.Start) kept.Add(new SheetState.Retake { Start = x.Start, End = r.Start, Take = x.Take });
            if (x.End > r.End) kept.Add(new SheetState.Retake { Start = r.End, End = x.End, Take = x.Take });
        }
        if (take != 0) kept.Add(new SheetState.Retake { Start = r.Start, End = r.End, Take = take });
        state.Retakes[stem] = kept;
        state.Save(song.Folder);
        Build();
    }

    private void Save()
    {
        if (score == null || song == null) return;
        var r = Picked();
        string part = Stems.All.FirstOrDefault(x => x.Id == stem)?.Name ?? stem;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = T("Save the sheet music"),
            FileName = Clean($"{song.Title} - {part}" + (r is { } q ? $" ({F("bars {0}–{1}", score.Measures[q.From].Number, score.Measures[q.To].Number)})" : "")),
            DefaultExt = ".musicxml",
            Filter = "MusicXML|*.musicxml",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            MusicXml.Save(dlg.FileName, score, song.Title, part, r?.From ?? 0, r?.To ?? score.Measures.Count - 1);
            Logging.Log.Here.Info("Music → Tracker: sheet music saved to " + dlg.FileName);
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Error("Music → Tracker: saving sheet music", ex);
            info.Text = F("Couldn't save it: {0}", ex.Message);
        }
    }

    private static string Clean(string name) => string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
