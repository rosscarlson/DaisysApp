using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>
/// (since 4.24.0) The Track Manager (<see cref="TrackManager"/>), from the Session card's icon beside Share (SimEffects
/// Analysis: the Uploads card's), and opened by itself, behind the game, after a race on a track the app doesn't know.
/// Last Race: its track renamed or added (only the last race raced, until the next) or marked correct; Races: FH4's and
/// FH5's kept since the Track Manager came, any marked correct; Tracks: every track, with its details; Import and
/// Export at the bottom. One window.
/// </summary>
internal sealed class TrackManagerWindow
{
    private static TrackManagerWindow? open;
    private readonly Window window;
    private readonly AnalysisApplet applet;
    private readonly AnalysisSettings settings;
    private readonly TextBlock lastTitle = new() { FontWeight = FontWeights.SemiBold, FontSize = 15, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock lastAbout = Ui.Note(""), lastNote = Ui.Note("", 6), unsent = Ui.Note("");
    private readonly ComboBox nameBox = new() { IsEditable = true, Width = 300, Margin = new Thickness(0, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox typeBox = new() { Width = 140, Margin = new Thickness(0, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox gameBox = new() { Width = 110, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Button rename, correctLast, correct;
    private readonly DataGrid races = Ui.Table(), tracks = Ui.Table();
    private bool filling;

    private sealed record RaceRow(RaceRecord Race, DateTime At, string When, string Game, string Track, string Laps, string Result, string Status, bool Can);

    private sealed record TrackRow(string Game, string Map, string Name, string Type, int Laps, int Racers, int Races, string Start, string Status, DateTime Found)
    {
        public string FoundText => Found.ToString("d", CultureInfo.CurrentCulture);
    }

    public static void Show(FrameworkElement? owner, AnalysisApplet applet, bool activate = true)
    {
        if (open is { window.IsLoaded: true } was)
        {
            was.Fill();
            if (!activate) return;
            if (was.window.WindowState == WindowState.Minimized) was.window.WindowState = WindowState.Normal;
            was.window.Activate();
            return;
        }
        var w = open = new TrackManagerWindow(owner, applet);
        // (opened after a race: behind the game, on the taskbar to be found)
        w.window.ShowActivated = activate;
        w.window.Show();
    }

    private TrackManagerWindow(FrameworkElement? owner, AnalysisApplet applet)
    {
        this.applet = applet;
        settings = applet.Settings;
        window = Ui.Dialog(T("Track Manager"), owner, 1040, 780);
        window.MinWidth = 760;
        window.MinHeight = 520;
        window.ResizeMode = ResizeMode.CanResize;
        window.ShowInTaskbar = true;

        // Last Race: its name (a track of its game, or a new one) and kind; Rename (Add on none), Correct
        AutomationProperties.SetName(nameBox, T("Track name"));
        nameBox.ToolTip = T("A track of its game, or a new name");
        AutomationProperties.SetName(typeBox, T("Type"));
        typeBox.ToolTip = T("Type");
        foreach (var k in MapView.Kinds) typeBox.Items.Add(new ComboBoxItem { Content = MapView.KindName(k), Tag = k });
        rename = Ui.Button(T("Rename"), Rename, accent: true);
        rename.Margin = new Thickness(0, 0, 8, 0);
        correctLast = Ui.Button(T("Correct"), () => { if (TrackManager.LastRecord() is { } r) TrackManager.MarkCorrect(r); }, T("Its track's name is right"));
        var lastRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Children = { nameBox, typeBox, rename, correctLast } };
        var last = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        last.Children.Add(Ui.Header(T("Last Race")));
        last.Children.Add(lastTitle);
        last.Children.Add(lastAbout);
        last.Children.Add(lastRow);
        last.Children.Add(lastNote);

        // Races: any marked correct
        AutomationProperties.SetName(races, T("Races"));
        races.Columns.Add(Ui.Column(T("When"), nameof(RaceRow.When), 130, nameof(RaceRow.At)));
        races.Columns.Add(Ui.Column(T("Game"), nameof(RaceRow.Game), 60));
        races.Columns.Add(Ui.Column(T("Track"), nameof(RaceRow.Track), -2));
        races.Columns.Add(Ui.Column(T("Laps"), nameof(RaceRow.Laps), 70, right: true));
        races.Columns.Add(Ui.Column(T("Result"), nameof(RaceRow.Result), 80));
        races.Columns.Add(Ui.Column(T("Status"), nameof(RaceRow.Status), -1));
        correct = Ui.Button(T("Mark Correct"), () => { if (races.SelectedItem is RaceRow { Can: true } r) TrackManager.MarkCorrect(r.Race); }, T("The picked race's track is right"));
        correct.IsEnabled = false;
        races.SelectionChanged += (_, _) => correct.IsEnabled = races.SelectedItem is RaceRow { Can: true } r && !TrackManager.IsCorrect(r.Race);

        // Tracks: every game's, Game's filter at the top right
        AutomationProperties.SetName(tracks, T("Tracks"));
        tracks.Columns.Add(Ui.Column(T("Game"), nameof(TrackRow.Game), 60));
        tracks.Columns.Add(Ui.Column(T("Map"), nameof(TrackRow.Map), 110));
        tracks.Columns.Add(Ui.Column(T("Name"), nameof(TrackRow.Name), -2));
        tracks.Columns.Add(Ui.Column(T("Type"), nameof(TrackRow.Type), 100));
        tracks.Columns.Add(Ui.Column(T("Laps"), nameof(TrackRow.Laps), 50, right: true));
        tracks.Columns.Add(Ui.Column(T("Racers"), nameof(TrackRow.Racers), 60, right: true));
        tracks.Columns.Add(Ui.Column(T("Races"), nameof(TrackRow.Races), 55, right: true));
        tracks.Columns.Add(Ui.Column(T("Start"), nameof(TrackRow.Start), 110));
        tracks.Columns.Add(Ui.Column(T("Found"), nameof(TrackRow.FoundText), 90, nameof(TrackRow.Found)));
        tracks.Columns.Add(Ui.Column(T("Status"), nameof(TrackRow.Status), 110));
        AutomationProperties.SetName(gameBox, T("Game"));
        gameBox.ToolTip = T("Game");
        gameBox.SelectionChanged += (_, _) => { if (!filling) FillTracks(); };

        var import = Ui.IconButton("", T("Import"), T("Another driver's changes"), Import);
        var export = Ui.IconButton("", T("Export"), T("The changes made here, to send"), Export, accent: true);
        export.Margin = new Thickness(8, 0, 0, 0);
        unsent.VerticalAlignment = VerticalAlignment.Center;
        unsent.Margin = new Thickness(0);
        var bottom = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(import, Dock.Left);
        DockPanel.SetDock(export, Dock.Right);
        bottom.Children.Add(import);
        bottom.Children.Add(export);
        unsent.HorizontalAlignment = HorizontalAlignment.Right;
        bottom.Children.Add(unsent);

        var body = new Grid { Margin = new Thickness(18, 14, 18, 16) };
        foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, new GridLength(1.4, GridUnitType.Star), GridLength.Auto })
            body.RowDefinitions.Add(new RowDefinition { Height = h });
        void At(UIElement e, int row) { Grid.SetRow(e, row); body.Children.Add(e); }
        At(last, 0);
        At(Ui.HeaderRow(T("Races"), correct), 1);
        At(races, 2);
        var tracksHead = Ui.HeaderRow(T("Tracks"), gameBox);
        tracksHead.Margin = new Thickness(0, 14, 0, 10);
        At(tracksHead, 3);
        At(tracks, 4);
        At(bottom, 5);
        window.Content = body;

        void Changed() => Fill();
        TrackManager.Changed += Changed;
        applet.Store.Changed += Changed;
        window.Closed += (_, _) =>
        {
            TrackManager.Changed -= Changed;
            applet.Store.Changed -= Changed;
            if (open == this) open = null;
        };
        Fill();
    }

    private void Fill()
    {
        filling = true;
        FillLast();
        var games = settings.Tracks.Select(t => t.Game).Distinct().OrderBy(g => g).ToList();
        string? picked = gameBox.SelectedItem as string;
        gameBox.ItemsSource = new[] { T("All") }.Concat(games).ToList();
        gameBox.SelectedItem = picked != null && (picked == T("All") || games.Contains(picked)) ? picked : T("All");
        filling = false;
        FillRaces();
        FillTracks();
        int n = TrackManager.Unsent;
        unsent.Text = n == 0 ? "" : F("{0} changes not exported", n);
    }

    private void FillLast()
    {
        var race = TrackManager.LastRecord();
        var info = TrackManager.Last;
        var track = race != null ? settings.TrackById(race.Track) : null;
        lastTitle.Text = race == null ? T("None yet") : track is { Added: true } t && string.IsNullOrWhiteSpace(t.Name) ? T("A track the app doesn't know") : settings.TrackName(race.Track);
        lastAbout.Text = race == null ? "" : string.Join(" · ", new[] { race.Game, When(race.At), LapsText(race), ResultText(race) }.Where(s => s.Length > 0));
        string? cant = TrackManager.CantRename();
        bool can = cant == null && race != null;
        string game = info?.Game ?? "";
        nameBox.ItemsSource = settings.Tracks.Where(x => x.Game == game && x.Key == null && x.Name.Trim().Length > 0 && x.Map == (track?.Map ?? info?.Map))
            .Select(x => x.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (!nameBox.IsKeyboardFocusWithin) nameBox.Text = track is { } named && named.Name.Trim().Length > 0 ? named.Name.Trim() : "";
        string kind = track != null ? MapView.Kind(track) : "Road";
        typeBox.SelectedItem = typeBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == kind);
        nameBox.IsEnabled = typeBox.IsEnabled = rename.IsEnabled = can;
        rename.Content = track is { Added: true } a && string.IsNullOrWhiteSpace(a.Name) ? T("Add") : T("Rename");
        bool correctNow = race != null && TrackManager.IsCorrect(race);
        correctLast.IsEnabled = race != null && TrackManager.CanCorrect(race) && !correctNow && track is not { Added: true, Name.Length: 0 };
        lastNote.Text = cant ?? (race == null ? "" : StatusText(race));
    }

    private void FillRaces()
    {
        var keep = (races.SelectedItem as RaceRow)?.Race;
        var rows = TrackManager.Races().Select(r => new RaceRow(r, r.At, When(r.At), r.Game, settings.TrackName(r.Track), LapsText(r), ResultText(r), StatusText(r), TrackManager.CanCorrect(r))).ToList();
        races.ItemsSource = rows;
        if (keep != null) races.SelectedItem = rows.FirstOrDefault(r => r.Race == keep);
    }

    private void FillTracks()
    {
        string? game = gameBox.SelectedItem is string g && g != T("All") ? g : null;
        var counts = applet.Store.Races.GroupBy(r => r.Track).ToDictionary(x => x.Key, x => x.Count());
        tracks.ItemsSource = settings.Tracks.Where(t => game == null || t.Game == game)
            .OrderBy(t => t.Game).ThenBy(t => t.Map).ThenBy(t => settings.TrackName(t.Id), StringComparer.CurrentCultureIgnoreCase)
            .Select(t => new TrackRow(t.Game, t.Map ?? (AnalysisSettings.Worlds.TryGetValue(t.Game, out var m) ? m[0] : ""), settings.TrackName(t.Id),
                MapView.KindName(MapView.Kind(t)), t.Laps, t.Racers, counts.GetValueOrDefault(t.Id), t.Key != null ? "" : F("{0:0}, {1:0}", t.X, t.Z),
                TrackStatus(t), t.Found)).ToList();
    }

    private static string TrackStatus(Track t)
    {
        string s = t.Key != null ? T("Game's") : t.Added ? T("Added") : T("App's");
        int n = t.Key == null ? TrackManager.Confirmed(t) : 0;
        return n > 0 ? s + " · " + F("Correct ×{0}", n) : s;
    }

    private string StatusText(RaceRecord r)
    {
        var change = TrackManager.Change(r);
        string s = change == null ? "" : change.Kind == TrackReport.Add ? (change.Name.Length == 0 ? T("Not added yet") : F("Added: {0}", change.Name))
            : change.Was == null ? F("Renamed: {0}", change.Name) : F("Renamed: {0} → {1}", change.Was, change.Name);
        if (TrackManager.IsCorrect(r)) s = s.Length == 0 ? T("Correct") : s + " · " + T("Correct");
        return s;
    }

    private static string When(DateTime at) => at.ToString("g", CultureInfo.CurrentCulture);

    private static string LapsText(RaceRecord r) => r.Laps <= 1 ? T("Sprint") : F("{0} laps", r.Laps);

    private string ResultText(RaceRecord r)
    {
        if (!applet.Store.Races.Contains(r)) return T("Left");
        return r.Finish > 0 ? (r.Racers > 1 ? F("P{0} of {1}", r.Finish, r.Racers) : F("P{0}", r.Finish)) : "";
    }

    private void Rename()
    {
        string? type = (typeBox.SelectedItem as ComboBoxItem)?.Tag as string;
        if (TrackManager.Rename(nameBox.Text, type) is { } problem) lastNote.Text = problem;
    }

    private void Export()
    {
        string driver = applet.Driver;
        string safe = string.Concat(driver.Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"TrackChanges-{safe}-{DateTime.Now:yyyy-MM-dd}.json", DefaultExt = ".json", Filter = T("JSON files") + " (*.json)|*.json",
        };
        if (dialog.ShowDialog(window) != true) return;
        try
        {
            int n = TrackManager.Export(dialog.FileName, driver);
            unsent.Text = F("{0} changes exported", n);
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn("Analysis: exporting the track changes", ex);
            unsent.Text = T("The changes couldn't be saved");
        }
    }

    private void Import()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { DefaultExt = ".json", Filter = T("JSON files") + " (*.json)|*.json", Multiselect = true };
        if (dialog.ShowDialog(window) != true) return;
        int added = 0;
        foreach (var path in dialog.FileNames)
        {
            if (TrackManager.Import(path) is not { } n) { unsent.Text = F("{0} isn't a Track Manager export", System.IO.Path.GetFileName(path)); return; }
            added += n;
        }
        unsent.Text = F("{0} changes imported", added);
    }
}
