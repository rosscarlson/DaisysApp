using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaisysApp.Applets.SimEffects.Analysis;

/// <summary>
/// (since 4.24.0) The Track Manager (<see cref="TrackManager"/>), from the Session card's icon beside Share (SimEffects
/// Analysis: the Uploads card's), and opened by itself, behind the game, after a race on a track the app doesn't know.
/// Last Race: its track renamed or added (only the last race raced, until the next) or marked correct. Below it two
/// sides (since 4.25.1): To Drive, FH4's and FH5's tracks not confirmed yet (one picked, driven, then Confirm marks its
/// newest race correct), and Done, those confirmed (Undo puts one back). The last race's track is picked in its side
/// (since 4.26.1). Import and Export at the bottom. One window.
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
    private readonly Button rename, correctLast, confirm, undo;
    private readonly DataGrid todo = Ui.Table(), done = Ui.Table();
    private readonly TextBlock todoHead = Ui.Header(""), doneHead = Ui.Header("");
    private bool filling;
    // (the last race whose track was picked in its side: a new one picks again)
    private DateTime? shown;

    private sealed record TodoRow(Track Track, string Game, string Map, string Name, string Type, int Laps, int Raced)
    {
        public string LapsText => Laps > 0 ? Laps.ToString(CultureInfo.CurrentCulture) : "";
        public string RacedText => Raced > 0 ? Raced.ToString(CultureInfo.CurrentCulture) : "";
    }

    private sealed record DoneRow(Track Track, string Game, string Map, string Name, string Type, int Laps, int Raced, string How, DateTime At, bool CanUndo)
    {
        public string LapsText => Laps > 0 ? Laps.ToString(CultureInfo.CurrentCulture) : "";
        public string RacedText => Raced > 0 ? Raced.ToString(CultureInfo.CurrentCulture) : "";
        public string When => At.ToString("d", CultureInfo.CurrentCulture);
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
        window = Ui.Dialog(T("Track Manager"), owner, 1280, 800);
        window.MinWidth = 900;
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

        // To Drive: the tracks not confirmed yet; Confirm once one's been driven
        AutomationProperties.SetName(todo, T("To Drive"));
        todo.Columns.Add(Ui.Column(T("Game"), nameof(TodoRow.Game), 50));
        todo.Columns.Add(Ui.Column(T("Map"), nameof(TodoRow.Map), 90));
        todo.Columns.Add(Ui.Column(T("Name"), nameof(TodoRow.Name), -1));
        todo.Columns.Add(Ui.Column(T("Type"), nameof(TodoRow.Type), 100));
        todo.Columns.Add(Ui.Column(T("Laps"), nameof(TodoRow.LapsText), 45, nameof(TodoRow.Laps), right: true));
        todo.Columns.Add(Ui.Column(T("Raced"), nameof(TodoRow.RacedText), 55, nameof(TodoRow.Raced), right: true));
        confirm = Ui.Button(T("Confirm"), () => { if (todo.SelectedItem is TodoRow r) TrackManager.Confirm(r.Track); }, T("Driven: its name is right"), accent: true);
        confirm.IsEnabled = false;
        todo.SelectionChanged += (_, _) => confirm.IsEnabled = todo.SelectedItem is TodoRow { Raced: > 0 };
        AutomationProperties.SetName(gameBox, T("Game"));
        gameBox.ToolTip = T("Game");
        gameBox.SelectionChanged += (_, _) => { if (!filling) FillSides(); };

        // Done: the tracks confirmed; Undo puts one back
        AutomationProperties.SetName(done, T("Done"));
        done.Columns.Add(Ui.Column(T("Game"), nameof(DoneRow.Game), 50));
        done.Columns.Add(Ui.Column(T("Map"), nameof(DoneRow.Map), 75));
        done.Columns.Add(Ui.Column(T("Name"), nameof(DoneRow.Name), -1));
        done.Columns.Add(Ui.Column(T("Type"), nameof(DoneRow.Type), 85));
        done.Columns.Add(Ui.Column(T("Laps"), nameof(DoneRow.LapsText), 45, nameof(DoneRow.Laps), right: true));
        done.Columns.Add(Ui.Column(T("Raced"), nameof(DoneRow.RacedText), 55, nameof(DoneRow.Raced), right: true));
        done.Columns.Add(Ui.Column(T("How"), nameof(DoneRow.How), 70));
        done.Columns.Add(Ui.Column(T("When"), nameof(DoneRow.When), 85, nameof(DoneRow.At)));
        undo = Ui.Button(T("Undo"), () => { if (done.SelectedItem is DoneRow r) TrackManager.Undo(r.Track); }, T("Back to drive"));
        undo.IsEnabled = false;
        done.SelectionChanged += (_, _) => undo.IsEnabled = done.SelectedItem is DoneRow { CanUndo: true };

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

        var sides = new Grid();
        sides.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sides.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        sides.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        void Side(int column, TextBlock head, DataGrid grid, params UIElement[] right)
        {
            var side = new DockPanel();
            var row = Ui.HeaderRow(head, right);
            DockPanel.SetDock(row, Dock.Top);
            side.Children.Add(row);
            side.Children.Add(grid);
            Grid.SetColumn(side, column);
            sides.Children.Add(side);
        }
        Side(0, todoHead, todo, gameBox, confirm);
        Side(2, doneHead, done, undo);

        var body = new Grid { Margin = new Thickness(18, 14, 18, 16) };
        foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
            body.RowDefinitions.Add(new RowDefinition { Height = h });
        void At(UIElement e, int row) { Grid.SetRow(e, row); body.Children.Add(e); }
        At(last, 0);
        At(sides, 1);
        At(bottom, 2);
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
        var games = settings.Tracks.Where(t => TrackManager.Editable(t.Game)).Select(t => t.Game).Distinct().OrderBy(g => g).ToList();
        string? picked = gameBox.SelectedItem as string;
        gameBox.ItemsSource = new[] { T("All") }.Concat(games).ToList();
        gameBox.SelectedItem = picked != null && (picked == T("All") || games.Contains(picked)) ? picked : T("All");
        filling = false;
        FillSides();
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
        // (its track confirmed before: in Done, no need to again)
        if (race != null && !correctNow && track != null && TrackManager.Done(track) is { } before)
            lastNote.Text = (lastNote.Text.Length > 0 ? lastNote.Text + " · " : "") + F("Done {0}", before.Made.ToString("d", CultureInfo.CurrentCulture));
    }

    private void FillSides()
    {
        string? game = gameBox.SelectedItem is string g && g != T("All") ? g : null;
        var keepTodo = (todo.SelectedItem as TodoRow)?.Track;
        var keepDone = (done.SelectedItem as DoneRow)?.Track;
        var raced = TrackManager.Races().GroupBy(r => r.Track).ToDictionary(x => x.Key, x => x.Count());
        var all = settings.Tracks.Where(t => TrackManager.Editable(t.Game) && t.Key == null && t.Name.Trim().Length > 0 && (game == null || t.Game == game))
            .OrderBy(t => t.Game).ThenBy(MapOrder).ThenBy(MapOf).ThenBy(t => t.Name.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .Select(t => (Track: t, Done: TrackManager.Done(t))).ToList();
        // (the ones driven first: there to confirm)
        var todoRows = all.Where(x => x.Done == null).Select(x => new TodoRow(x.Track, x.Track.Game, MapOf(x.Track), x.Track.Name.Trim(),
            MapView.KindName(MapView.Kind(x.Track)), x.Track.Laps, raced.GetValueOrDefault(x.Track.Id))).OrderBy(r => r.Raced == 0).ToList();
        var doneRows = all.Where(x => x.Done != null).Select(x => new DoneRow(x.Track, x.Track.Game, MapOf(x.Track), x.Track.Name.Trim(),
            MapView.KindName(MapView.Kind(x.Track)), x.Track.Laps, raced.GetValueOrDefault(x.Track.Id), How(x.Done!), x.Done!.Made, x.Done.Kind == TrackReport.Correct)).ToList();
        todo.ItemsSource = todoRows;
        done.ItemsSource = doneRows;
        todoHead.Text = F("To Drive ({0})", todoRows.Count);
        doneHead.Text = F("Done ({0})", doneRows.Count);
        if (keepTodo != null) todo.SelectedItem = todoRows.FirstOrDefault(r => r.Track == keepTodo);
        if (keepDone != null) done.SelectedItem = doneRows.FirstOrDefault(r => r.Track == keepDone);
        // (a new last race: its track picked in whichever side it's in, to confirm or see it's done)
        if (TrackManager.LastRecord() is { } last && last.At != shown && settings.TrackById(last.Track) is { } lt)
        {
            shown = last.At;
            if (todoRows.FirstOrDefault(r => r.Track == lt) is { } tr) { todo.SelectedItem = tr; todo.ScrollIntoView(tr); }
            if (doneRows.FirstOrDefault(r => r.Track == lt) is { } dr) { done.SelectedItem = dr; done.ScrollIntoView(dr); }
        }
        confirm.IsEnabled = todo.SelectedItem is TodoRow { Raced: > 0 };
        undo.IsEnabled = done.SelectedItem is DoneRow { CanUndo: true };
    }

    private static int MapOrder(Track t) => AnalysisSettings.Worlds.TryGetValue(t.Game, out var m) && t.Map != null && Array.IndexOf(m, t.Map) is >= 0 and var i ? i : 0;

    private static string MapOf(Track t) => t.Map ?? (AnalysisSettings.Worlds.TryGetValue(t.Game, out var m) ? m[0] : "");

    private static string How(TrackReport x) => x.Kind == TrackReport.Correct ? T("Correct") : x.Kind == TrackReport.Add ? T("Added") : T("Renamed");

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
