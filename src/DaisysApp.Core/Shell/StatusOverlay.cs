using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DaisysApp.Settings;
using DaisysApp.Shared.Widgets;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.0, Core 0.69) The Status overlay: a small rounded box on screen that any module tells what just changed
/// (the volume, mute, play / pause…). It fades in, stays <see cref="StatusSettings.Seconds"/> and fades out. It's one of
/// Core's widgets (<see cref="Widget"/>: moved and stretched as every widget is, a right-click or Settings → General →
/// Status Overlay → Edit), its colours and time in Settings → General. Callable from any thread; nothing shows while
/// it's switched off. Core's own <see cref="StatusKeys"/> sends the keyboard's volume and media keys.
/// </summary>
public static class StatusOverlay
{
    /// <summary>Segoe Fluent Icons / MDL2 glyphs, for <see cref="Show"/>.</summary>
    public static class Glyphs
    {
        public const string Volume0 = "", Volume1 = "", Volume2 = "", Volume3 = "", Mute = "",
            Play = "", Pause = "", PlayPause = "", Next = "", Previous = "", Stop = "",
            Microphone = "", MicOff = "", Info = "";
    }

    private const string FileName = "StatusOverlay";
    private static StatusSettings? settings;
    private static Widget? widget;
    private static Border? box;
    private static TextBlock? icon, title, value;
    private static Border? track, fill;
    private static System.Windows.Threading.DispatcherTimer? hold;

    public static StatusSettings Settings => settings ??= Load();

    private static StatusSettings Load()
    {
        var s = JsonStore.Load<StatusSettings>(FileName);
        s.Seconds = Math.Clamp(s.Seconds, 1, 30);
        s.Opacity = Math.Clamp(s.Opacity, 0, 1);
        return s;
    }

    /// <summary>Saves the settings and redraws it in them.</summary>
    public static void Save()
    {
        JsonStore.Save(FileName, Settings);
        OnUi(Restyle);
    }

    /// <summary>Raised (on the UI thread) when it's switched on or off.</summary>
    public static event Action? EnabledChanged;

    /// <summary>Switches it on or off (and the keyboard's keys with it).</summary>
    public static void SetEnabled(bool on)
    {
        Settings.Enabled = on;
        Save();
        StatusKeys.Watch(on && Settings.MediaKeys);
        if (!on) OnUi(() => { if (widget is { Editing: false }) widget.Showing = false; });
        EnabledChanged?.Invoke();
    }

    /// <summary>At the app's start (not in a product): the keyboard's keys, if it's on.</summary>
    public static void Start()
    {
        StatusKeys.Watch(Settings.Enabled && Settings.MediaKeys);
        Logging.Log.App.Info($"Status overlay: {(Settings.Enabled ? "on" : "off")}");
    }

    /// <summary>
    /// Shows a status: <paramref name="glyph"/> (<see cref="Glyphs"/>), <paramref name="text"/> ("Volume"), a
    /// <paramref name="detail"/> at its right ("42%") and, with a <paramref name="level"/> (0–1), a bar under them.
    /// </summary>
    public static void Show(string glyph, string text, string? detail = null, double? level = null)
    {
        if (!Settings.Enabled) return;
        OnUi(() => Present(glyph, text, detail, level));
    }

    /// <summary>A volume (0–1), muted or not; <paramref name="name"/>: what it's the volume of (none: "Volume").</summary>
    public static void Volume(double level, bool muted = false, string? name = null)
    {
        level = Math.Clamp(level, 0, 1);
        string glyph = muted ? Glyphs.Mute : level <= 0 ? Glyphs.Volume0 : level < 0.34 ? Glyphs.Volume1 : level < 0.67 ? Glyphs.Volume2 : Glyphs.Volume3;
        Show(glyph, name ?? T("Volume"), muted ? T("Muted") : F("{0:0}%", level * 100), level);
    }

    /// <summary>Muted or not (with its volume's bar, when it's known).</summary>
    public static void Mute(bool muted, double? level = null, string? name = null)
    {
        if (level is { } l) { Volume(l, muted, name); return; }
        Show(muted ? Glyphs.Mute : Glyphs.Volume3, name ?? T("Volume"), muted ? T("Muted") : T("Unmuted"));
    }

    /// <summary>Playing or paused (null: not known, so Play / Pause); <paramref name="name"/>: what's playing.</summary>
    public static void PlayPause(bool? playing = null, string? name = null) =>
        Show(playing == false ? Glyphs.Pause : Glyphs.Play, name ?? (playing == null ? T("Play / Pause") : playing.Value ? T("Playing") : T("Paused")),
            name != null && playing != null ? (playing.Value ? T("Playing") : T("Paused")) : null);

    /// <summary>Moves and sizes it (as a widget is edited), showing a sample until Done.</summary>
    public static void Edit() => OnUi(() =>
    {
        Present(Glyphs.Volume2, T("Volume"), "50%", 0.5, hold: false);
        widget!.BeginEdit();
    });

    private static void OnUi(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d == null) return;
        if (d.CheckAccess()) a(); else d.BeginInvoke(a);
    }

    private static void Present(string glyph, string text, string? detail, double? level, bool hold = true)
    {
        Make();
        icon!.Text = glyph;
        title!.Text = text;
        value!.Text = detail ?? "";
        value.Visibility = string.IsNullOrEmpty(detail) ? Visibility.Collapsed : Visibility.Visible;
        track!.Visibility = level == null ? Visibility.Collapsed : Visibility.Visible;
        if (level is { } l) fill!.Width = Math.Clamp(l, 0, 1) * BarWidth;
        widget!.Showing = true;
        Fade(1, 120);
        StatusOverlay.hold!.Stop();
        if (hold && !widget.Editing)
        {
            StatusOverlay.hold.Interval = TimeSpan.FromSeconds(Settings.Seconds);
            StatusOverlay.hold.Start();
        }
    }

    private const double BarWidth = 240;

    private static void Fade(double to, int ms, Action? done = null)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { FillBehavior = FillBehavior.HoldEnd };
        if (done != null) a.Completed += (_, _) => done();
        box!.BeginAnimation(UIElement.OpacityProperty, a);
    }

    /// <summary>The widget and what it draws, made the first time something shows.</summary>
    private static void Make()
    {
        if (widget != null) return;
        icon = new TextBlock { FontSize = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        title = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        value = new TextBlock { FontSize = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        var top = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(value, Dock.Right);
        top.Children.Add(value);
        top.Children.Add(title);
        fill = new Border { CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left };
        track = new Border { Height = 6, Width = BarWidth, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 8, 0, 0), Child = fill };
        var words = new StackPanel { Width = BarWidth, VerticalAlignment = VerticalAlignment.Center, Children = { top, track } };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, words } };
        // (drawn at one size and scaled to the widget's, so stretching it makes it bigger)
        box = new Border
        {
            CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 12, 20, 12), Opacity = 0,
            Child = new Viewbox { Child = row, Stretch = Stretch.Uniform },
        };
        hold = new System.Windows.Threading.DispatcherTimer();
        hold.Tick += (_, _) =>
        {
            hold.Stop();
            Fade(0, 450, () => { if (box.Opacity <= 0 && widget is { Editing: false }) widget.Showing = false; });
        };
        widget = new Widget(Settings, Save, card: false, clickThrough: true, firstSize: new Size(300, 80)) { Title = T("Status Overlay"), Body = box };
        widget.BackgroundChanged += Restyle;
        widget.EditingChanged += () =>
        {
            // (Done: it fades away as a status does)
            if (!widget.Editing) { hold.Interval = TimeSpan.FromSeconds(Math.Min(1, Settings.Seconds)); hold.Start(); }
        };
        Restyle();
        widget.Showing = false;
    }

    private static void Restyle()
    {
        if (box == null || widget == null) return;
        var s = Settings;
        var back = ParseColor(s.BackgroundColor, Colors.Black);
        back.A = (byte)Math.Round(255 * widget.BackgroundOpacity);
        box.Background = new SolidColorBrush(back);
        var text = new SolidColorBrush(ParseColor(s.TextColor, Colors.White));
        icon!.Foreground = title!.Foreground = value!.Foreground = text;
        var bar = ParseColor(s.BarColor, Colors.DeepSkyBlue);
        fill!.Background = new SolidColorBrush(bar);
        track!.Background = new SolidColorBrush(Color.FromArgb(70, bar.R, bar.G, bar.B));
        // a shadow under faint backgrounds, to read over whatever is behind
        ((FrameworkElement)box.Child).Effect = back.A < 128
            ? new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 5, Opacity = 0.9, Color = Colors.Black } : null;
    }

    public static Color ParseColor(string? text, Color fallback)
    {
        try { return text != null && ColorConverter.ConvertFromString(text) is Color c ? c : fallback; }
        catch { return fallback; }
    }
}

/// <summary>Saved in %APPDATA%\DaisysApp\StatusOverlay.json: on or off, how long, its colours and its place.</summary>
public sealed class StatusSettings : IWidgetPlace
{
    public bool Enabled { get; set; } = true;
    /// <summary>The keyboard's volume, mute and media keys show it (Core's <see cref="StatusKeys"/>).</summary>
    public bool MediaKeys { get; set; } = true;
    /// <summary>How long a status stays, between fading in and out.</summary>
    public double Seconds { get; set; } = 3;
    public string BackgroundColor { get; set; } = "#000000";
    public string TextColor { get; set; } = "#FFFFFF";
    public string BarColor { get; set; } = "#6CE7FF";

    // the widget's place (IWidgetPlace); Opacity is the background's
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Opacity { get; set; } = 0.6;
    public bool Topmost { get; set; } = true;
    public bool ClickThrough { get; set; } = true;
}
