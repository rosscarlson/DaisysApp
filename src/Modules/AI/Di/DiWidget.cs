using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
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

    /// <summary>The whiteboard's window: left, top, width, height.</summary>
    public double[]? BoardBounds { get; set; }
    public bool BoardTopmost { get; set; } = true;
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
        assistant = new DiAssistant(settings, findExe, usage, like);
        board = new DiBoard(settings);
        assistant.Board += board.Write;
        assistant.BoardEdits = board.TakeEdits;
        Place();
        var w = new Widget(settings.Di, settings.Save, Close, card: false, firstSize: new Size(400, 150)) { Title = "DI", MinWidth = 90 };
        var face = new DiFace(assistant, w);
        face.Settings += () =>
        {
            var keys = new HotkeyWindow("DI", hotkeys, w);
            keys.Extra.Children.Add(Ui.Button(T("Whiteboard"), () => board?.Open(activate: true)));
            ((Button)keys.Extra.Children[0]).HorizontalAlignment = HorizontalAlignment.Left;
            keys.ShowDialog();
        };
        w.Body = face;
        w.Closed += (_, _) => { if (widget == w) Closed(); };
        widget = w;
        foreach (var h in hotkeys) h.Enabled = true;
        w.Show();
        Logging.Log.Here.Info("DI opened");
        OpenChanged?.Invoke();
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
        bool seen = d.Width > 0 && d.X + d.Width / 2 > left * scale && d.X + d.Width / 2 < (left + SystemParameters.VirtualScreenWidth) * scale
            && d.Y + d.Height / 2 > top * scale && d.Y + d.Height / 2 < (top + SystemParameters.VirtualScreenHeight) * scale;
        if (seen) return;
        if (d.Width <= 0) (d.Width, d.Height, d.ClickThrough) = ((int)(400 * scale), (int)(150 * scale), false);
        d.X = (int)(SystemParameters.WorkArea.Right * scale) - d.Width - (int)(40 * scale);
        d.Y = (int)(SystemParameters.WorkArea.Top * scale) + (int)(40 * scale);
    }
}

/// <summary>
/// What the widget shows: the crystal daisy and, beside it (below it in a tall one), what it's doing, for how long, and
/// the words heard or said. A click anywhere listens, the next one stops; the gear shows at the bottom right while the
/// pointer is over it.
/// </summary>
internal sealed class DiFace : Grid
{
    private readonly DiAssistant assistant;
    private readonly Widget widget;
    private readonly DiFlower flower = new();
    private readonly TextBlock doing = new() { FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock caption = new() { TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly StackPanel words = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Border glass = new() { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1) };
    private readonly Button gear;

    /// <summary>The gear was clicked.</summary>
    public event Action? Settings;

    public DiFace(DiAssistant assistant, Widget widget)
    {
        this.assistant = assistant;
        this.widget = widget;
        flower.Loudness = () => assistant.Loudness;
        // (white with a dark edge: it reads over anything, in either theme)
        words.Children.Add(doing);
        words.Children.Add(caption);
        words.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 6, Opacity = 1, Color = Color.FromRgb(6, 12, 28) };
        caption.Foreground = Ui.Brush("#F2F8FF");
        // the Background slider's: dark glass (none to start with)
        glass.Background = Frozen(new LinearGradientBrush(Color.FromRgb(0x1B, 0x27, 0x3D), Color.FromRgb(0x0B, 0x10, 0x1E), 60));
        glass.BorderBrush = Frozen(new LinearGradientBrush(Color.FromArgb(0xC0, 255, 255, 255), Color.FromArgb(0x28, 255, 255, 255), 60));
        var gearIcon = Ui.Icon("\uE713", 12);
        gearIcon.Foreground = Brushes.White;
        gear = new Button
        {
            Content = gearIcon, Padding = new Thickness(4), MinWidth = 0, MinHeight = 0, Background = Ui.Brush("#90101828"), BorderBrush = Ui.Brush("#60FFFFFF"),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 6, 6), ToolTip = T("Shortcuts"), Visibility = Visibility.Hidden, Focusable = false,
        };
        AutomationProperties.SetName(gear, T("Shortcuts"));
        gear.Click += (_, _) => Settings?.Invoke();

        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition());
        RowDefinitions.Add(new RowDefinition());
        RowDefinitions.Add(new RowDefinition());
        foreach (var e in new UIElement[] { glass, gear }) { SetColumnSpan(e, 2); SetRowSpan(e, 2); }
        Children.Add(glass);
        Children.Add(flower);
        Children.Add(words);
        Children.Add(gear);
        SizeChanged += (_, _) => Fit();

        // (on the window: its barely-there background catches clicks where nothing is drawn)
        widget.MouseLeftButtonDown += (_, e) => { if (widget.Editing) return; e.Handled = true; assistant.Toggle(); };
        widget.MouseEnter += (_, _) => ShowGear();
        widget.MouseLeave += (_, _) => ShowGear();
        widget.EditingChanged += ShowGear;
        widget.BackgroundChanged += ShowGlass;
        assistant.Changed += Show;
        ShowGlass();
        Show();
    }

    private static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }

    private void ShowGlass() => glass.Opacity = widget.BackgroundOpacity;

    private void ShowGear() => gear.Visibility = widget.IsMouseOver && !widget.Editing ? Visibility.Visible : Visibility.Hidden;

    private void Show()
    {
        flower.State = assistant.State;
        string clock = assistant.Clock;
        doing.Text = clock.Length > 0 ? assistant.Doing + "  " + clock : assistant.Doing;
        doing.Foreground = Ui.Brush(DiFlower.ColourOf(assistant.State));
        caption.Text = assistant.Caption;
        caption.Visibility = caption.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(widget, $"DI: {doing.Text}{(caption.Text.Length > 0 ? ": " + caption.Text : "")}");
    }

    /// <summary>Wide: the words at the flower's right, as the dashboard's status is; tall: under it. Their size follows the widget's.</summary>
    private void Fit()
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 1 || h < 1) return;
        bool wide = w > h * 1.4;
        double side = wide ? h : Math.Min(w, h * 0.68), size = Math.Clamp(Math.Min(side * 0.1, w * 0.072), 11, 26);
        ColumnDefinitions[0].Width = wide ? new GridLength(side) : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        RowDefinitions[0].Height = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(side);
        RowDefinitions[1].Height = wide ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        SetColumn(words, wide ? 1 : 0);
        SetRow(words, wide ? 0 : 1);
        words.VerticalAlignment = wide ? VerticalAlignment.Center : VerticalAlignment.Top;
        words.Margin = wide ? new Thickness(4, 6, 12, 6) : new Thickness(8, 0, 8, 4);
        doing.TextAlignment = caption.TextAlignment = wide ? TextAlignment.Left : TextAlignment.Center;
        doing.FontSize = size * 1.1;
        caption.FontSize = size;
        caption.LineHeight = size * 1.3;
        double room = (wide ? h : h - side) - size * 1.6 - 12;
        caption.MaxHeight = Math.Max(caption.LineHeight, Math.Floor(room / caption.LineHeight) * caption.LineHeight);
    }
}
