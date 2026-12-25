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
/// there's no widget (since 4.31.1 made with Make Widget, and deleted as any widget). Core's own <see cref="StatusKeys"/>
/// sends the keyboard's volume and media keys.
/// </summary>
public static class StatusOverlay
{
    /// <summary>Segoe Fluent Icons / MDL2 glyphs, for <see cref="Show"/>.</summary>
    public static class Glyphs
    {
        public const string Volume0 = "", Volume1 = "", Volume2 = "", Volume3 = "", Mute = "",
            Play = "", Pause = "", PlayPause = "", Next = "", Previous = "", Stop = "",
            Microphone = "", MicOff = "", Info = "", Keyboard = "", Controller = "";
    }

    private const string FileName = "StatusOverlay";
    private static StatusSettings? settings;
    private static Widget? widget;
    /// <summary>What fades: the style's drawing, scaled to the widget.</summary>
    private static Viewbox? box;
    /// <summary>The style in use's drawing (since 4.31.1d: <see cref="StatusStyle"/>).</summary>
    private static StatusLook? look;
    private static StatusContent? shown;
    private static System.Windows.Threading.DispatcherTimer? hold;

    public static StatusSettings Settings => settings ??= Load();

    private static StatusSettings Load()
    {
        var s = JsonStore.Load<StatusSettings>(FileName);
        s.Seconds = Math.Clamp(s.Seconds, 1, 30);
        s.Opacity = Math.Clamp(s.Opacity, 0, 1);
        s.Style = StatusStyle.Of(s.Style).Id;
        s.Styles ??= new();
        return s;
    }

    /// <summary>(since 4.31.1d) Another style, in the colours it was left in (its own to begin with); the one before keeps its.</summary>
    internal static void SetStyle(StatusStyle style)
    {
        var s = Settings;
        if (s.Style == style.Id) return;
        s.Styles[s.Style] = Colours(StatusStyle.Of(s.Style));
        var c = Colours(style);
        s.Style = style.Id;
        (s.BackgroundColor, s.TextColor, s.BarColor, s.Opacity) = (c.Background, c.Text, c.Bar, c.Opacity);
        JsonStore.Save(FileName, s);
        OnUi(() =>
        {
            if (box == null) return;
            Dress();
            if (shown is { } last) look!.Fill(last);
            Restyle();
        });
    }

    /// <summary>A style's colours as they are now: the user's, else its own.</summary>
    internal static StatusColours Colours(StatusStyle style) =>
        style.Id == Settings.Style ? new(Settings.BackgroundColor, Settings.TextColor, Settings.BarColor, Settings.Opacity)
            : Settings.Styles.TryGetValue(style.Id, out var c) ? c : style.Colours;

    /// <summary>Saves the settings and redraws it in them.</summary>
    public static void Save()
    {
        JsonStore.Save(FileName, Settings);
        OnUi(Restyle);
    }

    /// <summary>Raised (on the UI thread) when the widget is made or deleted.</summary>
    public static event Action? MadeChanged;

    /// <summary>Whether there's a widget (statuses show only then).</summary>
    public static bool Made => Settings.Made;

    /// <summary>Makes the widget (a new one opens to be placed, showing a sample until Done).</summary>
    public static void MakeWidget()
    {
        Settings.Made = true;
        Save();
        Keys();
        Edit();
        MadeChanged?.Invoke();
    }

    /// <summary>Deletes the widget, as its strip's Delete does (its colours and time are kept).</summary>
    public static void DeleteWidget() => OnUi(() =>
    {
        Settings.Made = false;
        Settings.Width = 0; // (a new one is placed afresh)
        Save();
        Keys();
        hold?.Stop();
        var w = widget;
        widget = null;
        w?.Close();
        MadeChanged?.Invoke();
    });

    /// <summary>The keyboard's keys watched while there's a widget and they're on.</summary>
    public static void Keys() => StatusKeys.Watch(Settings.Made && Settings.MediaKeys);

    /// <summary>At the app's start (not in a product): the keyboard's keys, if there's a widget.</summary>
    public static void Start()
    {
        Keys();
        Logging.Log.App.Info($"Status overlay: {(Settings.Made ? "made" : "none")}");
    }

    /// <summary>
    /// Shows a status: <paramref name="glyph"/> (<see cref="Glyphs"/>), <paramref name="text"/> ("Volume"), a
    /// <paramref name="detail"/> at its right ("42%") and, with a <paramref name="level"/> (0–1), a bar under them.
    /// </summary>
    public static void Show(string glyph, string text, string? detail = null, double? level = null)
    {
        if (!Settings.Made) return;
        OnUi(() => Present(glyph, text, detail, level, null, null));
    }

    /// <summary>
    /// (since 4.31.1a, Core 0.70) As <see cref="Show(string, string, string?, double?)"/>, with a smaller
    /// <paramref name="noteText"/> line under them and a <paramref name="drawing"/> under that (in the bar's place, 240 ×
    /// 72; drawn as it likes, in <see cref="TextBrush"/> and <see cref="BarBrush"/>). The drawing is the caller's: an
    /// element can be on screen in one place only, so it's taken from wherever it was. On the UI thread when there's a
    /// drawing.
    /// </summary>
    public static void Show(string glyph, string text, string? detail, double? level, string? noteText, UIElement? drawing)
    {
        if (!Settings.Made) return;
        OnUi(() => Present(glyph, text, detail, level, noteText, drawing));
    }

    /// <summary>
    /// (since 4.31.1c, Core 0.71) The user's text for <paramref name="name"/> (edited in the overlay's card), else itself;
    /// it's added to the card's list. <see cref="Show(string, string, string?, double?)"/> does this for its text, and for
    /// a detail without a number; a note made of parts ("Button 5", "X Axis" 42%) names each part with this, under its
    /// text (<paramref name="under"/>; <paramref name="id"/>: what that is, if its name can change). On the UI thread.
    /// </summary>
    public static string Named(string name, string? under = null, string? id = null) => StatusTexts.Named(name, under, id);

    /// <summary>(Core 0.75) Whether a binding's press shows (its bell ticked).</summary>
    public static bool ShowsShortcut(string id) => Settings.ShortcutIds.Contains(id, StringComparer.OrdinalIgnoreCase);

    /// <summary>(Core 0.75) Shows a binding's press, or stops; saved.</summary>
    public static void ShowShortcut(string id, bool on)
    {
        if (ShowsShortcut(id) == on) return;
        Settings.ShortcutIds.RemoveAll(i => i.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (on) Settings.ShortcutIds.Add(id);
        JsonStore.Save(FileName, Settings);
    }

    /// <summary>A shortcut pressed (Core's shortcuts send those whose bell is ticked): its key and what it did.</summary>
    public static void Shortcut(string key, bool button, string? what)
    {
        if (!Settings.Shortcuts) return;
        if (!Settings.Made) return;
        OnUi(() => Present(button ? Glyphs.Controller : Glyphs.Keyboard, key, null, null, what == null ? null : Named(what, key), null));
    }

    /// <summary>The overlay's text colour, for a drawing shown in it.</summary>
    public static Brush TextBrush => Frozen(ParseColor(Settings.TextColor, Colors.White));

    /// <summary>The overlay's bar colour, for a drawing shown in it.</summary>
    public static Brush BarBrush => Frozen(ParseColor(Settings.BarColor, Colors.DeepSkyBlue));

    private static Brush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    /// <summary>A volume (0–1), muted or not; <paramref name="name"/>: what it's the volume of (none: "Volume").</summary>
    public static void Volume(double level, bool muted = false, string? name = null)
    {
        level = Math.Clamp(level, 0, 1);
        string glyph = muted ? Glyphs.Mute : level <= 0 ? Glyphs.Volume0 : level < 0.34 ? Glyphs.Volume1 : level < 0.67 ? Glyphs.Volume2 : Glyphs.Volume3;
        Show(glyph, name ?? T("Volume"), muted ? T("Muted") : F("{0:0}%", level * 100), level);
    }

    /// <summary>A gain in dB (Voicemeeter's), with its bar at <paramref name="level"/> (0–1).</summary>
    internal static void Gain(double db, bool muted, string name, double level)
    {
        level = Math.Clamp(level, 0, 1);
        string glyph = muted ? Glyphs.Mute : level <= 0 ? Glyphs.Volume0 : level < 0.34 ? Glyphs.Volume1 : level < 0.67 ? Glyphs.Volume2 : Glyphs.Volume3;
        Show(glyph, name, muted ? T("Muted") : F("{0:+0.0;-0.0;0.0} dB", db), level);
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
        if (!Settings.Made) return;
        Present(Glyphs.Volume2, T("Volume"), "50%", 0.5, null, null, hold: false);
        widget!.BeginEdit();
    });

    private static void OnUi(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d == null) return;
        if (d.CheckAccess()) a(); else d.BeginInvoke(a);
    }

    private static void Present(string glyph, string text, string? detail, double? level, string? noteText, UIElement? drawing, bool hold = true)
    {
        Build();
        // (words, "Muted": the user's too; a number is the value itself)
        string name = Named(text);
        shown = new StatusContent(glyph, name, detail == null || detail.Any(char.IsDigit) ? detail : Named(detail, text), level, noteText, drawing);
        look!.Fill(shown);
        if (look.Pops && box!.Opacity < 0.05) Pop();
        widget!.Showing = true;
        Fade(1, 120);
        StatusOverlay.hold!.Stop();
        if (hold && !widget.Editing)
        {
            StatusOverlay.hold.Interval = TimeSpan.FromSeconds(Settings.Seconds);
            StatusOverlay.hold.Start();
        }
    }

    /// <summary>Grows in as it appears.</summary>
    private static void Pop()
    {
        var grow = new ScaleTransform(1, 1);
        look!.Root.RenderTransformOrigin = new Point(0.5, 0.5);
        look.Root.RenderTransform = grow;
        var a = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        grow.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        grow.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    private static void Fade(double to, int ms, Action? done = null)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { FillBehavior = FillBehavior.HoldEnd };
        if (done != null) a.Completed += (_, _) => done();
        box!.BeginAnimation(UIElement.OpacityProperty, a);
    }

    /// <summary>The widget and what it draws, made the first time something shows.</summary>
    private static void Build()
    {
        if (widget != null) return;
        // (drawn at one size and scaled to fit the widget, so stretching it makes it bigger; the box only as big as what
        // it shows, so a taller status, a device's, fits the same widget)
        box = new Viewbox { Stretch = Stretch.Uniform, Opacity = 0 };
        Dress();
        hold = new System.Windows.Threading.DispatcherTimer();
        hold.Tick += (_, _) =>
        {
            hold.Stop();
            var b = box;
            Fade(0, 450, () => { if (b.Opacity <= 0 && widget is { Editing: false } w && w.Body == b) w.Showing = false; });
        };
        widget = new Widget(Settings, Save, DeleteWidget, card: false, clickThrough: true, firstSize: new Size(300, 80)) { Title = T("Status Overlay"), Body = box };
        widget.BackgroundChanged += Restyle;
        widget.EditingChanged += () =>
        {
            // (Done: it fades away as a status does)
            if (widget is { Editing: false }) { hold.Interval = TimeSpan.FromSeconds(Math.Min(1, Settings.Seconds)); hold.Start(); }
        };
        Restyle();
        widget.Showing = false;
    }

    /// <summary>The drawing of the style in use.</summary>
    private static void Dress()
    {
        look = StatusStyle.Of(Settings.Style).Make();
        box!.Child = look.Root;
    }

    private static void Restyle()
    {
        if (look == null || widget == null) return;
        Colour(look, Colours(StatusStyle.Of(Settings.Style)) with { Opacity = widget.BackgroundOpacity });
    }

    /// <summary>Colours a style's drawing (the overlay's, a preview's).</summary>
    internal static void Colour(StatusLook look, StatusColours c)
    {
        var back = ParseColor(c.Background, Colors.Black);
        back.A = (byte)Math.Round(255 * Math.Clamp(c.Opacity, 0, 1));
        look.Colour(back, ParseColor(c.Text, Colors.White), ParseColor(c.Bar, Colors.DeepSkyBlue));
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
    /// <summary>There's a widget (Make Widget; its Delete takes it away). Since 4.31.1: 4.31.0's Enabled showed one
    /// that hadn't been placed.</summary>
    public bool Made { get; set; }
    /// <summary>The keyboard's volume, mute and media keys show it (Core's <see cref="StatusKeys"/>).</summary>
    public bool MediaKeys { get; set; } = true;
    /// <summary>A shortcut pressed shows its key (since 4.31.1a); since 4.33.0d only those in <see cref="ShortcutIds"/>.</summary>
    public bool Shortcuts { get; set; } = true;
    /// <summary>(since 4.33.0d) The bindings (<see cref="Shared.Hotkeys.Hotkey.Id"/>) whose press shows: ticked by the
    /// bell beside a shortcut's ×; none at first.</summary>
    public List<string> ShortcutIds { get; set; } = new();
    /// <summary>How long a status stays, between fading in and out.</summary>
    public double Seconds { get; set; } = 3;
    /// <summary>How it's drawn (<see cref="StatusStyle"/>, since 4.31.1d); the colours and opacity below are that style's.</summary>
    public string Style { get; set; } = "Standard";
    /// <summary>The colours each style was left in, by its id.</summary>
    public Dictionary<string, StatusColours> Styles { get; set; } = new();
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
