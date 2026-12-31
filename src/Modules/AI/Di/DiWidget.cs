using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shared.Widgets;

namespace DaisysApp.Applets.AI;

/// <summary>DI's settings (AiSettings.Di): the widget's place, the whiteboard's, and its shortcuts.</summary>
public sealed class DiSettings : IWidgetPlace
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    /// <summary>None: only the crystal shows.</summary>
    public double Opacity { get; set; }
    public bool Topmost { get; set; } = true;
    public bool ClickThrough { get; set; }

    public string? ToggleKey { get; set; }
    public string? TalkKey { get; set; }
    public string? MuteKey { get; set; }
    public string? BoardKey { get; set; }

    /// <summary>It listens for its wake word while it's open (since 4.35.1m).</summary>
    public bool Wake { get; set; }
    /// <summary>How easily it hears that: 0 (sure of it) or 1.</summary>
    public int Sensitivity { get; set; } = 1;
    /// <summary>What wakes it (since 4.35.1o), and what the two models hear when you say it, once it's been learned (<see cref="WakeTraining"/>).</summary>
    public string WakeWord { get; set; } = AI.WakeWord.Usual;
    public List<string> WakePieces { get; set; } = new();
    public List<string> WakeHeard { get; set; } = new();
    public const double UsualPause = 1.5;
    /// <summary>Silence that ends what you say, in seconds; 0: only a click or key does.</summary>
    public double Pause { get; set; } = UsualPause;
    /// <summary>After an answer to something spoken, it listens a few seconds for more.</summary>
    public bool FollowUp { get; set; }

    /// <summary>Where it speaks: Windows' default device for calls, "" the app's output, or a device's id (and its name, for when it isn't connected).</summary>
    public string VoiceOn { get; set; } = Voice.Calls;
    public string VoiceOnName { get; set; } = "";

    /// <summary>The tokens in its session's context, as last seen.</summary>
    public long Context { get; set; }

    /// <summary>Nothing was asked since it was compacted.</summary>
    public bool Compacted { get; set; }

    /// <summary>The whiteboard's window: left, top, width, height.</summary>
    public double[]? BoardBounds { get; set; }
    public bool BoardTopmost { get; set; } = true;

    /// <summary>The widget is only the flower (since 4.35.1f): a size from before, with room for words, isn't kept.</summary>
    public bool OnlyFlower { get; set; }

    /// <summary>DI's session, carried on when it's opened again (until "new session").</summary>
    public SessionInfo? Session { get; set; }
    /// <summary>That session has used more than the web: it may know things of yours, so pages and pictures aren't fetched without asking.</summary>
    public bool Touched { get; set; }
}

/// <summary>
/// DI ("Daisy's Intelligence"): opened and closed by the flower button beside Search, never by itself. It holds the
/// widget, the whiteboard and the shortcuts (which work only while it's open).
/// </summary>
internal sealed class Di
{
    private readonly AiSettings settings;
    private readonly Func<string?> findExe;
    private readonly PlanUsage usage;
    private readonly Hotkey[] hotkeys;
    private const double Side = 110;
    private Widget? widget;
    private DiAssistant? assistant;
    private DiBoard? board;

    /// <summary>It opened or closed.</summary>
    public event Action? OpenChanged;

    public bool IsOpen => widget != null;

    public Di(AiSettings settings, Func<string?> findExe, PlanUsage usage)
    {
        this.settings = settings;
        this.findExe = findExe;
        this.usage = usage;
        Hotkey Key(string id, string name, Func<string?> get, Action<string?> set, Action pressed) => Hotkeys.Add(new HotkeySpec
        {
            Id = "AI.Di." + id, Module = T("AI"), Target = "DI", Name = name, Where = T("while DI is open"), Plain = true,
            Get = get, Set = v => { set(v); settings.Save(); },
        }, pressed);
        var d = settings.Di;
        hotkeys = new[]
        {
            Key("Toggle", T("Talk / Mute"), () => d.ToggleKey, v => d.ToggleKey = v, () => assistant?.Toggle()),
            Key("Talk", T("Push to Talk"), () => d.TalkKey, v => d.TalkKey = v, () => assistant?.Talk()),
            Key("Mute", T("Push to Mute"), () => d.MuteKey, v => d.MuteKey = v, () => assistant?.Mute()),
            Key("Board", T("Show / Hide Whiteboard"), () => d.BoardKey, v => d.BoardKey = v, () => board?.Toggle()),
        };
        foreach (var h in hotkeys) h.Enabled = false;
    }

    /// <param name="like">The session showing: DI uses its AI and account.</param>
    public void Open(SessionInfo? like)
    {
        if (widget != null) return;
        board = new DiBoard(settings);
        assistant = new DiAssistant(settings, findExe, usage, like, board);
        Place();
        var w = new Widget(settings.Di, settings.Save, Close, card: false, firstSize: new Size(Side, Side)) { Title = "DI", MinWidth = 60, MinHeight = 60 };
        var face = new DiFace(assistant, w);
        face.Whiteboard += () => board?.Open(activate: true);
        face.Settings += () =>
        {
            var window = new HotkeyWindow("DI", hotkeys, w);
            AddListening(window.Extra);
            window.ShowDialog();
        };
        w.Body = face;
        w.Closed += (_, _) => { if (widget == w) Closed(); };
        widget = w;
        foreach (var h in hotkeys) h.Enabled = true;
        w.Show();
        Logging.Log.Here.Info("DI opened");
        OpenChanged?.Invoke();
    }

    /// <summary>What it listens for by itself, under the shortcuts.</summary>
    private void AddListening(StackPanel to)
    {
        var d = settings.Di;
        void Changed() { settings.Save(); assistant?.SetListening(); }
        var grid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        void Row(string name, FrameworkElement what)
        {
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var label = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 10) };
            what.HorizontalAlignment = HorizontalAlignment.Left;
            what.Margin = new Thickness(0, 0, 0, 10);
            AutomationProperties.SetName(what, name);
            Grid.SetRow(label, row);
            Grid.SetRow(what, row);
            Grid.SetColumn(what, 1);
            grid.Children.Add(label);
            grid.Children.Add(what);
        }
        CheckBox Box(bool on, string tip, Action<bool> set)
        {
            var box = new CheckBox { IsChecked = on, ToolTip = tip, VerticalAlignment = VerticalAlignment.Center };
            Ui.OnToggle(box, v => { set(v); Changed(); });
            return box;
        }
        var sensitivity = Ui.Choice(new[] { (T("Low"), 0), (T("Normal"), 1) }, d.Sensitivity, v => { d.Sensitivity = v; Changed(); });
        sensitivity.IsEnabled = d.Wake;
        Row(T("Listen for the Wake Word"), Box(d.Wake, T("While DI is open; the sound stays on this PC"), v => sensitivity.IsEnabled = d.Wake = v));
        Row(T("Wake Word"), WakeRow(Changed));
        Row(T("Sensitivity"), sensitivity);
        Row(T("Stop After a Pause"), Ui.Choice(new[] { (T("Off"), 0.0) }.Concat(new[] { 1, 1.5, 2, 3 }.Select(s => (F("{0} s", s), s))), d.Pause, v => { d.Pause = v; Changed(); }));
        Row(T("Listen After an Answer"), Box(d.FollowUp, T("For 5 seconds, when you asked aloud"), v => d.FollowUp = v));
        var places = new List<(string, string)> { (T("Default communications device"), Voice.Calls), (T("The app's output"), "") };
        places.AddRange(Shared.Audio.AppAudio.Devices(false).Select(x => (x.Name, x.Id)));
        if (places.All(p => p.Item2 != d.VoiceOn)) places.Add((F("{0} (not connected)", d.VoiceOnName), d.VoiceOn));
        Row(T("Voice Plays On"), Ui.Choice(places, d.VoiceOn, v => { (d.VoiceOn, d.VoiceOnName) = (v, places.First(p => p.Item2 == v).Item1); settings.Save(); }, 300));
        to.Children.Add(grid);
    }

    /// <summary>The wake word, and a button to teach DI how you say it.</summary>
    private StackPanel WakeRow(Action changed)
    {
        var d = settings.Di;
        var box = new TextBox { Text = d.WakeWord, Width = 170, MaxLength = 40, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(box, T("Wake Word"));
        var state = Ui.Secondary();
        state.Margin = new Thickness(10, 0, 0, 0);
        state.VerticalAlignment = VerticalAlignment.Center;
        void Show(string? wrong = null) => state.Text = wrong ?? (d.WakePieces.Count > 0 ? T("Trained") : "");
        bool Keep()
        {
            if (box.Text.Trim() == d.WakeWord) { Show(); return true; }
            if (WakeWord.Clean(box.Text) is not { } word) { Show(T("Too short")); return false; }
            box.Text = word;
            if (word == d.WakeWord) { Show(); return true; }
            d.WakeWord = word;
            d.WakePieces.Clear();
            d.WakeHeard.Clear();
            Logging.Log.Here.Info("DI: another wake word");
            Show();
            changed();
            return true;
        }
        box.LostKeyboardFocus += (_, _) => Keep();
        box.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; Keep(); } };
        // (the window closed with the cursor still in it)
        box.Unloaded += (_, _) => Keep();
        var train = Ui.Button(T("Train…"), () =>
        {
            if (!Keep()) return;
            assistant?.Pause(true);
            try { if (new WakeTraining(settings, box).Run()) changed(); }
            finally { assistant?.Pause(false); }
            Show();
        }, T("Say it 5 times so DI learns how you say it. For a name it often misses."));
        train.Margin = new Thickness(8, 0, 0, 0);
        Show();
        return new StackPanel { Orientation = Orientation.Horizontal, Children = { box, train, state } };
    }

    public void Close() => widget?.Close();

    private void Closed()
    {
        widget = null;
        foreach (var h in hotkeys) h.Enabled = false;
        assistant?.Dispose();
        assistant = null;
        board?.Close();
        board = null;
        settings.Save();
        Logging.Log.Here.Info("DI closed");
        OpenChanged?.Invoke();
    }

    /// <summary>
    /// The first time (or if its screen is gone), near the top right of the main screen. Its size is set here, not left
    /// to Core as other widgets' is, since a new one lets clicks through and this one is for clicking.
    /// </summary>
    private void Place()
    {
        var d = settings.Di;
        double left = SystemParameters.VirtualScreenLeft, top = SystemParameters.VirtualScreenTop;
        double scale = Application.Current.MainWindow is { } main ? VisualTreeHelper.GetDpi(main).DpiScaleX : 1;
        if (!d.OnlyFlower)
        {
            d.OnlyFlower = true;
            if (d.Width > 0)
            {
                int side = (int)(Side * scale);
                d.Y += (d.Height - side) / 2;
                (d.Width, d.Height) = (side, side);
            }
        }
        bool seen = d.Width > 0 && d.X + d.Width / 2 > left * scale && d.X + d.Width / 2 < (left + SystemParameters.VirtualScreenWidth) * scale
            && d.Y + d.Height / 2 > top * scale && d.Y + d.Height / 2 < (top + SystemParameters.VirtualScreenHeight) * scale;
        if (seen) return;
        if (d.Width <= 0) (d.Width, d.Height, d.ClickThrough) = ((int)(Side * scale), (int)(Side * scale), false);
        d.X = (int)(SystemParameters.WorkArea.Right * scale) - d.Width - (int)(40 * scale);
        d.Y = (int)(SystemParameters.WorkArea.Top * scale) + (int)(40 * scale);
    }
}

/// <summary>
/// What the widget shows: only the crystal daisy (what it's doing is in its shape and colour; the words are on the
/// whiteboard). A click anywhere listens, the next one stops; the gear and the whiteboard's button show at the bottom
/// while the pointer is over it.
/// </summary>
internal sealed class DiFace : Grid
{
    private readonly DiAssistant assistant;
    private readonly Widget widget;
    private readonly DiFlower flower = new();
    private readonly Border glass = new() { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1) };
    private readonly Button gear, board;

    /// <summary>The gear, or the whiteboard's button, was clicked.</summary>
    public event Action? Settings, Whiteboard;

    public DiFace(DiAssistant assistant, Widget widget)
    {
        this.assistant = assistant;
        this.widget = widget;
        flower.Loudness = () => assistant.Loudness;
        // the Background slider's: dark glass (none to start with)
        glass.Background = Frozen(new LinearGradientBrush(Color.FromRgb(0x1B, 0x27, 0x3D), Color.FromRgb(0x0B, 0x10, 0x1E), 60));
        glass.BorderBrush = Frozen(new LinearGradientBrush(Color.FromArgb(0xC0, 255, 255, 255), Color.FromArgb(0x28, 255, 255, 255), 60));
        Button Small(string glyph, string name, HorizontalAlignment side, Action click)
        {
            var icon = Ui.Icon(glyph, 11);
            icon.Foreground = Brushes.White;
            var b = new Button
            {
                Content = icon, Padding = new Thickness(4), MinWidth = 0, MinHeight = 0, Background = Ui.Brush("#90101828"), BorderBrush = Ui.Brush("#60FFFFFF"),
                HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(2), ToolTip = name, Visibility = Visibility.Hidden, Focusable = false,
            };
            AutomationProperties.SetName(b, name);
            b.Click += (_, _) => click();
            return b;
        }
        gear = Small("\uE713", T("Settings"), HorizontalAlignment.Right, () => Settings?.Invoke());
        board = Small("\uE8BD", T("Whiteboard"), HorizontalAlignment.Left, () => Whiteboard?.Invoke());
        Children.Add(glass);
        Children.Add(flower);
        Children.Add(board);
        Children.Add(gear);

        // (on the window: its barely-there background catches clicks where nothing is drawn)
        widget.MouseLeftButtonDown += (_, e) => { if (widget.Editing) return; e.Handled = true; assistant.Toggle(); };
        widget.MouseEnter += (_, _) => ShowButtons();
        widget.MouseLeave += (_, _) => ShowButtons();
        widget.EditingChanged += ShowButtons;
        widget.BackgroundChanged += ShowGlass;
        assistant.Changed += Show;
        ShowGlass();
        Show();
    }

    private static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }

    private void ShowGlass() => glass.Opacity = widget.BackgroundOpacity;

    private void ShowButtons() => gear.Visibility = board.Visibility = widget.IsMouseOver && !widget.Editing ? Visibility.Visible : Visibility.Hidden;

    private void Show()
    {
        flower.State = assistant.State;
        AutomationProperties.SetName(widget, "DI: " + assistant.Status);
    }
}
