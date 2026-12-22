using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using DaisysApp.Shared.Audio;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Music → Tracker: a song opened (or dropped) is split into its instruments; each gets a row (mute, solo, volume) and a
/// lane along the song; under them the speed and pitch; the songs split before at the bottom.
/// </summary>
public sealed class TrackerView : UserControl
{
    private readonly TrackerSettings settings;
    private readonly Separator separator;
    private readonly StemPlayer player;
    private readonly SheetPanel sheet;

    private readonly TextBlock songTitle = new() { FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock songInfo = Ui.Secondary();
    private readonly StackPanel busyRow = new() { Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
    private readonly TextBlock busyText = new() { Margin = new Thickness(0, 0, 0, 4) };
    private readonly ProgressBar busyBar = Ui.Bar(6);
    private readonly TextBlock message = Ui.Secondary("", wrap: true);
    private readonly Border mixerCard, practiceCard;
    private readonly Grid lanes = new();
    private readonly Timeline timeline = new();
    private readonly Button playButton;
    private readonly TextBlock time = new() { VerticalAlignment = VerticalAlignment.Center, FontFamily = new System.Windows.Media.FontFamily("Consolas"), Margin = new Thickness(12, 0, 12, 0) };
    private readonly ToggleButton loopChip;
    private readonly TextBlock loopText = Ui.Secondary();
    private readonly StackPanel library = new();
    private readonly List<(Stem Stem, ToggleButton Mute, ToggleButton Solo, Slider Volume, TextBlock Value, FrameworkElement Lane, Button? Sheet)> rows = new();
    private bool loading;

    public TrackerView(TrackerSettings settings, Separator separator, StemPlayer player)
    {
        this.settings = settings;
        this.separator = separator;
        this.player = player;
        player.Master = settings.Master;
        sheet = new SheetPanel(settings, () => settings.Semitones);
        ApplyPitch();

        // ---- the song
        var open = Ui.IconButton("\uE8E5", T("Open…"), T("A song to split (MP3, M4A, FLAC, WAV…), or drop one here"), OpenFile, accent: true);
        var head = Ui.HeaderRow(T("Song"), open);
        var cancel = Ui.IconButton("\uE711", T("Cancel"), null, () => separator.Cancel());
        cancel.HorizontalAlignment = HorizontalAlignment.Left;
        cancel.Margin = new Thickness(0, 8, 0, 0);
        busyRow.Children.Add(busyText);
        busyRow.Children.Add(busyBar);
        busyRow.Children.Add(cancel);
        message.Margin = new Thickness(0, 6, 0, 0);
        var songCard = Ui.Card(new StackPanel { Children = { head, songTitle, songInfo, busyRow, message } }, new Thickness(0, 0, 0, 12));

        // ---- the mixer: transport, then a row per instrument with its lane, the timeline over the lanes
        playButton = Ui.IconButton("\uE768", "", T("Play / pause (Space)"), PlayPause, accent: true);
        playButton.Width = 44;
        var back = Ui.IconButton("\uEB9E", "", T("Back 5 s"), () => Skip(-5));
        var forward = Ui.IconButton("\uEB9D", "", T("Forward 5 s"), () => Skip(5));
        var start = Ui.IconButton("\uE892", "", T("To the start (of the loop, while looping)"), ToStart);
        loopChip = Ui.Chip(T("Loop"), false, T("Drag across the lanes to mark the part to loop"));
        loopChip.Margin = new Thickness(0);
        loopChip.VerticalAlignment = VerticalAlignment.Center;
        Ui.OnToggle(loopChip, on => { if (loading || player.Song == null) return; player.Song.Loop = on && player.Song.LoopEnd > player.Song.LoopStart; player.Song.SaveSoon(); Refresh(); });
        var clearLoop = Ui.IconButton("\uE894", "", T("Clear the loop"), () =>
        {
            if (player.Song is not { } s) return;
            s.Loop = false; s.LoopStart = s.LoopEnd = -1; s.SaveSoon(); Refresh();
        });
        loopText.Margin = new Thickness(8, 0, 8, 0);
        loopText.VerticalAlignment = VerticalAlignment.Center;
        var master = VolumeSlider(settings.Master, 1.5, v => { settings.Master = v; player.Master = v; settings.SaveSoon(); });
        master.Width = 120;
        var transport = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var right = new StackPanel { Orientation = Orientation.Horizontal, Children = { Ui.Icon("\uE767"), Ui.Spaced(master) } };
        DockPanel.SetDock(right, Dock.Right);
        transport.Children.Add(right);
        transport.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { start, Ui.Spaced(back), Ui.Spaced(playButton), Ui.Spaced(forward), time, loopChip, loopText, clearLoop },
        });
        lanes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(366) });
        lanes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        timeline.Seek += t => { player.Position = t; Refresh(); };
        timeline.Marked += (a, b) =>
        {
            if (player.Song is not { } s) return;
            s.LoopStart = a; s.LoopEnd = b; s.Loop = true; s.SaveSoon();
            if (player.Position < a || player.Position > b) player.Position = a;
            Refresh();
        };
        mixerCard = Ui.Card(new StackPanel { Children = { transport, lanes } }, new Thickness(0, 0, 0, 12));
        mixerCard.Visibility = Visibility.Collapsed;

        // ---- an instrument's sheet music
        sheet.Seek += t => { player.Position = t; Refresh(); };
        sheet.Loop += (a, b) =>
        {
            if (player.Song is not { } s) return;
            s.LoopStart = a; s.LoopEnd = b; s.Loop = true; s.SaveSoon();
            player.Position = a;
            Refresh();
        };
        sheet.Closed += () => { foreach (var r in rows) if (r.Sheet != null) r.Sheet.Opacity = 1; };

        // ---- speed and pitch
        practiceCard = Ui.Card(Practice(), T("Practice"), new Thickness(0, 0, 0, 12));
        practiceCard.Visibility = Visibility.Collapsed;

        var libraryCard = Ui.Card(library, T("Songs"));

        Content = Ui.Page(new StackPanel { Children = { songCard, mixerCard, sheet, practiceCard, libraryCard } });
        AllowDrop = true;
        Drop += OnDrop;
        DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };

        separator.Changed += ShowBusy;
        player.Ended += () => Dispatcher.BeginInvoke(() => { if (player.Song != null) { player.Stop(); Refresh(); } });
        Ui.Every(this, 50, Tick);
        ShowSong();
        ShowLibrary();
        ShowBusy();
    }

    /// <summary>Opens the song open last (at the start).</summary>
    public void OpenLast()
    {
        if (settings.LastSong is { } id && Song.Load(Path.Combine(MusicPaths.Songs, id)) is { Complete: true } s) Load(s);
    }

    // ---------------------------------------------------------------- songs

    private void OpenFile()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = T("Open a song"),
            Filter = T("Songs") + "|*.mp3;*.m4a;*.aac;*.flac;*.wav;*.wma;*.ogg;*.opus;*.mp4|" + T("All files") + "|*.*",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) _ = Split(dlg.FileName);
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files) _ = Split(files[0]);
    }

    private async Task Split(string path)
    {
        if (separator.Busy) return;
        message.Text = "";
        var song = await separator.Split(path);
        if (song != null)
        {
            Load(song);
            ShowLibrary();
        }
        ShowBusy();
    }

    private async void Load(Song song)
    {
        if (song.NeedsSax)
        {
            if (player.Song?.Id == song.Id) player.Close();
            await separator.FindSax(song);
            ShowBusy();
        }
        try
        {
            player.Open(song);
            settings.LastSong = song.Id;
            settings.Save();
            Logging.Log.Here.Info($"Music → Tracker: opened {song.Title}");
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Error("Music → Tracker: opening " + song.Title, ex);
            message.Text = F("Couldn't open it: {0}", ex.Message);
        }
        ShowSong();
    }

    private void ShowSong()
    {
        var s = player.Song;
        if (sheet.IsOpen && sheet.SongId != s?.Id) sheet.Close();
        mixerCard.Visibility = practiceCard.Visibility = s != null ? Visibility.Visible : Visibility.Collapsed;
        songTitle.Text = s?.Title ?? T("No song open");
        songInfo.Text = s == null ? T("Open or drop a song")
            : F("{0} · split on the {1} in {2:0} s", Clock(s.Duration), s.Engine == "cuda" ? T("GPU") : T("CPU"), s.SplitSeconds);
        BuildRows();
        Refresh();
    }

    private void BuildRows()
    {
        lanes.Children.Clear();
        lanes.RowDefinitions.Clear();
        rows.Clear();
        if (player.Song is not { } song) return;
        loading = true;
        var peaks = Peaks.Read(Path.Combine(song.Folder, "peaks.bin"));
        foreach (int i in Stems.Shown)
        {
            var stem = Stems.All[i];
            if (i >= Stems.FromModel && !File.Exists(Path.Combine(song.Folder, stem.Id + ".wav"))) continue;   // (a sax that couldn't be made)
            int r = lanes.RowDefinitions.Count;
            lanes.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var dot = new System.Windows.Shapes.Ellipse { Width = 10, Height = 10, Fill = Ui.Brush(stem.Color), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var name = new TextBlock { Text = stem.Name, Width = 62, VerticalAlignment = VerticalAlignment.Center };
            if (stem.Id == LeadSplit.Id) name.ToolTip = T("The lead line, taken out of Other");
            if (stem.Id == "other") name.ToolTip = T("Everything else: strings, synths, other horns…");
            var mute = Ui.Chip("M", song.Muted.Contains(stem.Id), T("Mute"));
            var solo = Ui.Chip("S", song.Solo.Contains(stem.Id), T("Solo"));
            mute.Padding = solo.Padding = new Thickness(8, 2, 8, 2);
            mute.VerticalAlignment = solo.VerticalAlignment = VerticalAlignment.Center;
            var value = new TextBlock { Width = 40, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var volume = VolumeSlider(song.Volume(stem.Id), 1.5, v =>
            {
                if (player.Song is not { } s) return;
                s.Volumes[stem.Id] = v;
                s.SaveSoon();
            });
            volume.Width = 110;
            volume.ValueChanged += (_, _) => value.Text = $"{volume.Value * 100:0}%";
            value.Text = $"{volume.Value * 100:0}%";
            Ui.OnToggle(mute, on => { if (loading || player.Song is not { } s) return; if (on) s.Muted.Add(stem.Id); else s.Muted.Remove(stem.Id); s.SaveSoon(); Dim(); });
            Ui.OnToggle(solo, on => { if (loading || player.Song is not { } s) return; if (on) s.Solo.Add(stem.Id); else s.Solo.Remove(stem.Id); s.SaveSoon(); Dim(); });
            Button? sheetButton = null;
            if (stem.Id != "drums")
            {
                sheetButton = Ui.IconButton("\uEC4F", "", T("Sheet music"), () => _ = OpenSheet(stem.Id));
                sheetButton.Padding = new Thickness(6, 2, 6, 2);
                sheetButton.Margin = new Thickness(4, 0, 0, 0);
                sheetButton.VerticalAlignment = VerticalAlignment.Center;
            }
            var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 12, 3), Children = { dot, name, mute, solo } };
            if (sheetButton != null) controls.Children.Add(sheetButton);
            else controls.Children.Add(new Border { Width = 36 });
            controls.Children.Add(volume);
            controls.Children.Add(value);
            Grid.SetRow(controls, r);
            lanes.Children.Add(controls);

            FrameworkElement lane = peaks != null && i < peaks.Length ? new Lane(peaks[i], stem.Color) : new Border { Height = 34 };
            lane.Margin = new Thickness(0, 3, 0, 3);
            Grid.SetRow(lane, r);
            Grid.SetColumn(lane, 1);
            lanes.Children.Add(lane);
            rows.Add((stem, mute, solo, volume, value, lane, sheetButton));
        }
        Grid.SetColumn(timeline, 1);
        Grid.SetRowSpan(timeline, lanes.RowDefinitions.Count);
        lanes.Children.Add(timeline);
        loading = false;
        Dim();
    }

    /// <summary>Lanes not heard (muted, or out of a solo) dimmed.</summary>
    private void Dim()
    {
        if (player.Song is not { } s) return;
        foreach (var r in rows)
        {
            bool heard = s.Solo.Count > 0 ? s.Solo.Contains(r.Stem.Id) : !s.Muted.Contains(r.Stem.Id);
            r.Lane.Opacity = heard ? 0.9 : 0.25;
        }
    }

    private void ShowLibrary()
    {
        library.Children.Clear();
        var songs = Song.All();
        if (songs.Count == 0) { library.Children.Add(Ui.Secondary(T("None split yet."))); return; }
        foreach (var s in songs)
        {
            var song = s;
            var title = new TextBlock { Text = s.Title, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var info = Ui.Secondary($"{Clock(s.Duration)} · {s.Added:d}");
            info.Margin = new Thickness(12, 0, 12, 0);
            info.VerticalAlignment = VerticalAlignment.Center;
            var delete = ConfirmButton.Make(T("Delete"), () =>
            {
                if (player.Song?.Id == song.Id) { player.Close(); ShowSong(); }
                try { Directory.Delete(song.Folder, true); } catch (Exception ex) { Logging.Log.Here.Warn("Music → Tracker: couldn't delete " + song.Title + ": " + ex.Message); }
                ShowLibrary();
            });
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            DockPanel.SetDock(delete, Dock.Right);
            DockPanel.SetDock(info, Dock.Right);
            row.Children.Add(delete);
            row.Children.Add(info);
            var openButton = new Button { Content = title, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 4, 8, 4), ToolTip = s.Source };
            openButton.Click += (_, _) => { if (player.Song?.Id != song.Id) { player.Stop(); Load(song); } };
            row.Children.Add(openButton);
            library.Children.Add(row);
        }
    }

    private void ShowBusy()
    {
        bool busy = separator.Busy;
        busyRow.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        busyText.Text = busy ? $"{separator.Title}: {separator.Status}" + (separator.Fraction is { } f ? $" {f:P0}" : "") : "";
        busyBar.IsIndeterminate = busy && separator.Fraction == null;
        busyBar.Value = (separator.Fraction ?? 0) * 100;
        if (!busy && separator.Status.Length > 0) message.Text = separator.Status;
        if (settings.Badge)
            TitleBadges.Set("Music", busy && separator.Splitting ? (separator.Fraction is { } p ? F("Splitting {0:P0}", p) : T("Splitting")) : null, separator.Title, null, "Music/Tracker");
    }

    // ---------------------------------------------------------------- playing

    public void PlayPause()
    {
        if (player.Song == null) return;
        try
        {
            if (player.IsPlaying) player.Pause();
            else player.Play(settings.Output.Length > 0 ? settings.Output : null);
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Error("Music → Tracker: playing", ex);
            message.Text = F("Couldn't play: {0}", ex.Message);
        }
        Refresh();
    }

    public void Skip(double seconds)
    {
        if (player.Song == null) return;
        player.Position += seconds;
        Refresh();
    }

    public void ToStart()
    {
        if (player.Song is not { } s) return;
        player.Position = s.Loop && s.LoopStart >= 0 ? s.LoopStart : 0;
        Refresh();
    }

    public void ToggleLoop()
    {
        if (player.Song is not { } s || s.LoopEnd <= s.LoopStart) return;
        s.Loop = !s.Loop;
        s.SaveSoon();
        Refresh();
    }

    public void ToggleMute(string stem)
    {
        if (player.Song is not { } s) return;
        if (!s.Muted.Remove(stem)) s.Muted.Add(stem);
        s.SaveSoon();
        loading = true;
        foreach (var r in rows) if (r.Stem.Id == stem) r.Mute.IsChecked = s.Muted.Contains(stem);
        loading = false;
        Dim();
    }

    private void Tick()
    {
        if (player.Song == null) return;
        Refresh();
    }

    private void Refresh()
    {
        var s = player.Song;
        if (s == null) return;
        double pos = player.Position;
        time.Text = $"{Clock(pos)} / {Clock(s.Duration)}";
        ((StackPanel)playButton.Content).Children.OfType<TextBlock>().First().Text = player.IsPlaying ? "\uE769" : "\uE768";
        bool marked = s.LoopStart >= 0 && s.LoopEnd > s.LoopStart;
        loading = true;
        loopChip.IsChecked = s.Loop && marked;
        loopChip.IsEnabled = marked;
        loading = false;
        loopText.Text = marked ? $"{Clock(s.LoopStart)} – {Clock(s.LoopEnd)}" : "";
        timeline.Set(s.Duration, pos, s.LoopStart, s.LoopEnd, s.Loop);
        sheet.SetTime(pos, player.IsPlaying);
    }

    /// <summary>A stem's sheet music: its notes found first if they haven't been (a few seconds); again to close it.</summary>
    private async Task OpenSheet(string stem)
    {
        if (player.Song is not { } song || separator.Busy) return;
        if (sheet.IsOpen && sheet.Stem == stem) { sheet.Close(); return; }
        message.Text = "";
        bool ready = Posteriors.Load(Transcriber.NotesFile(song.Folder, stem)) != null && BeatInfo.Load(song.Folder) is { Version: BeatFinder.Version };
        if (!ready)
        {
            var job = separator.Transcribe(song, stem);
            ShowBusy();
            ready = await job;
            ShowBusy();
        }
        if (!ready || player.Song?.Id != song.Id) return;
        if (!sheet.Open(song, stem)) { message.Text = T("Couldn't write it out"); return; }
        foreach (var r in rows) if (r.Sheet != null) r.Sheet.Opacity = r.Stem.Id == stem ? 0.55 : 1;
        sheet.SetTime(player.Position, false);
    }

    private static string Clock(double seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    private static Slider VolumeSlider(double value, double max, Action<double> changed)
    {
        var s = new Slider { Minimum = 0, Maximum = max, Value = Math.Clamp(value, 0, max), SmallChange = 0.05, LargeChange = 0.1, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        s.ValueChanged += (_, _) => changed(s.Value);
        s.MouseDoubleClick += (_, _) => s.Value = 1;
        s.ToolTip = T("Double-click: 100%");
        return s;
    }

    // ---------------------------------------------------------------- speed, pitch, output

    private FrameworkElement Practice()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(260) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tempoValue = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var tempo = new Slider { Minimum = 0.5, Maximum = 1.5, Value = Math.Clamp(settings.Tempo, 0.5, 1.5), SmallChange = 0.05, LargeChange = 0.05, TickFrequency = 0.05, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        void ShowTempo() => tempoValue.Text = $"{tempo.Value * 100:0}%";
        tempo.ValueChanged += (_, _) => { settings.Tempo = tempo.Value; player.Tempo = tempo.Value; settings.SaveSoon(); ShowTempo(); };
        player.Tempo = tempo.Value;
        ShowTempo();
        AddRow(grid, 0, T("Speed"), tempo, tempoValue, Ui.Button(T("Reset"), () => tempo.Value = 1));

        var pitchValue = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var pitch = new Slider { Minimum = -12, Maximum = 12, Value = Math.Clamp(settings.Semitones, -12, 12), SmallChange = 1, LargeChange = 1, TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        var centsValue = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var cents = new Slider { Minimum = -50, Maximum = 50, Value = Math.Clamp(settings.Cents, -50, 50), SmallChange = 1, LargeChange = 5, TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        void ShowPitch()
        {
            pitchValue.Text = settings.Semitones == 0 ? "0" : settings.Semitones.ToString("+0;-0");
            centsValue.Text = settings.Cents == 0 ? "0" : settings.Cents.ToString("+0;-0") + "¢";
        }
        pitch.ValueChanged += (_, _) => { settings.Semitones = (int)pitch.Value; ApplyPitch(); settings.SaveSoon(); ShowPitch(); };
        cents.ValueChanged += (_, _) => { settings.Cents = (int)cents.Value; ApplyPitch(); settings.SaveSoon(); ShowPitch(); };
        ShowPitch();
        pitch.ToolTip = T("Semitones");
        cents.ToolTip = T("Cents: to tune the song to you");
        AddRow(grid, 1, T("Key"), pitch, pitchValue, Ui.Button(T("Reset"), () => pitch.Value = 0));
        AddRow(grid, 2, T("Tune"), cents, centsValue, Ui.Button(T("Reset"), () => cents.Value = 0));

        var devices = new List<(string, string)> { (T("App's output"), "") };
        devices.AddRange(AppAudio.Devices(false).Select(d => (d.Name, d.Id)));
        if (settings.Output.Length > 0 && devices.All(d => d.Item2 != settings.Output)) devices.Add((T("(not connected)"), settings.Output));
        var output = Ui.Choice(devices, settings.Output, id =>
        {
            settings.Output = id;
            settings.Save();
            if (player.IsPlaying) { player.Stop(); PlayPause(); }
        }, 260);
        output.ToolTip = T("App's output: Settings → General → Audio");
        AddRow(grid, 3, T("Output"), output, null, null);
        return grid;
    }

    private void ApplyPitch()
    {
        player.Semitones = settings.Semitones + settings.Cents / 100.0;
        sheet.Rewrite();
    }

    private static void AddRow(Grid grid, int row, string label, FrameworkElement control, FrameworkElement? value, FrameworkElement? reset)
    {
        while (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        control.Margin = new Thickness(0, 4, 12, 4);
        foreach (var (e, c) in new[] { ((FrameworkElement?)l, 0), (control, 1), (value, 2), (reset, 3) })
        {
            if (e == null) continue;
            Grid.SetRow(e, row);
            Grid.SetColumn(e, c);
            if (c == 3) e.HorizontalAlignment = HorizontalAlignment.Left;
            grid.Children.Add(e);
        }
    }

    /// <summary>Space plays and pauses while the tab's open (not while typing).</summary>
    public void OnKey(KeyEventArgs e)
    {
        if (e.Key != Key.Space || player.Song == null || Keyboard.FocusedElement is TextBox) return;
        PlayPause();
        e.Handled = true;
    }
}
