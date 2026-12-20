using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace DaisysApp.Shell;

/// <summary>What a status shows, its texts already the user's (<see cref="StatusTexts"/>).</summary>
internal sealed record StatusContent(string Glyph, string Text, string? Detail = null, double? Level = null, string? Note = null, UIElement? Drawing = null)
{
    public bool Muted => Glyph == StatusOverlay.Glyphs.Mute;
}

/// <summary>A style's colours and its background's opacity; each style keeps its own (<see cref="StatusSettings.Styles"/>).</summary>
public sealed record StatusColours(string Background, string Text, string Bar, double Opacity);

/// <summary>
/// (since 4.31.1d) A style of the <see cref="StatusOverlay"/>: how a status is drawn (its box, font, icons and level).
/// <see cref="All"/> is the list its card offers; <see cref="Make"/> makes one's drawing (the overlay's, or a preview's).
/// A new one: a <see cref="StatusLook"/> and a line in <see cref="All"/>.
/// </summary>
internal sealed record StatusStyle(string Id, Func<string> Name, StatusColours Colours, Func<StatusLook> Make)
{
    public static readonly StatusStyle[] All =
    {
        new("Standard", () => T("Standard"), new("#000000", "#FFFFFF", "#6CE7FF", 0.6), () => new StandardLook()),
        new("Glass", () => T("Glass"), new("#1B2640", "#FFFFFF", "#4FA3FF", 0.75), () => new GlassLook()),
        new("Pill", () => T("Pill"), new("#17181C", "#FFFFFF", "#3D6BFF", 0.9), () => new PillLook()),
        new("Ring", () => T("Ring"), new("#14141C", "#FFFFFF", "#9B7BFF", 0.85), () => new RingLook()),
        new("Neon", () => T("Neon"), new("#080B1A", "#E8F6FF", "#00E5FF", 0.85), () => new NeonLook()),
        new("Minimal", () => T("Minimal"), new("#000000", "#FFFFFF", "#FFFFFF", 0), () => new MinimalLook()),
    };

    /// <summary>The style with this id; Standard if there's none.</summary>
    public static StatusStyle Of(string? id) => All.FirstOrDefault(s => s.Id == id) ?? All[0];
}

/// <summary>One style's drawing: made once, then filled with each status.</summary>
internal abstract class StatusLook
{
    /// <summary>A bar's and a device drawing's width.</summary>
    protected const double W = 240;

    /// <summary>What's drawn, at one size: scaled into the widget.</summary>
    public FrameworkElement Root { get; protected init; } = null!;

    /// <summary>Whether it grows in as it appears.</summary>
    public virtual bool Pops => true;

    /// <summary>The caller's drawing (a device's inputs), under the rest.</summary>
    protected readonly Border picture = new() { Width = W, Height = 72, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };

    public void Fill(StatusContent c)
    {
        if (picture.Child != c.Drawing)
        {
            // (an element has one parent: taken from where it was)
            if (c.Drawing is FrameworkElement { Parent: Decorator { } was } && was != picture) was.Child = null;
            else if (c.Drawing is FrameworkElement { Parent: Panel { } panel }) panel.Children.Remove(c.Drawing);
            picture.Child = c.Drawing;
        }
        picture.Visibility = c.Drawing == null ? Visibility.Collapsed : Visibility.Visible;
        Show(c);
    }

    protected abstract void Show(StatusContent c);

    /// <summary>Its colours; the background's alpha is its opacity.</summary>
    public abstract void Colour(Color back, Color text, Color bar);

    // ---- what the styles share

    protected static FontFamily Font(string names) => new(names);
    /// <summary>Nunito (SIL Open Font License), in Core's Fonts folder.</summary>
    protected static readonly FontFamily Nunito = new(new Uri("pack://application:,,,/DaisysApp.Core;component/"), "./Fonts/#Nunito, Segoe UI");

    protected static TextBlock Words(FontFamily font, double size, FontWeight weight, double opacity = 1) => new()
    {
        FontFamily = font, FontSize = size, FontWeight = weight, Opacity = opacity, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
    };

    /// <summary>A text, gone when there's none.</summary>
    protected static void Put(TextBlock t, string? text)
    {
        t.Text = text ?? "";
        t.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>A title at the left, its value at the right.</summary>
    protected static DockPanel Line(TextBlock title, TextBlock value)
    {
        DockPanel.SetDock(value, Dock.Right);
        return new DockPanel { Children = { value, title } };
    }

    protected static Brush Solid(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    protected static Brush Gradient(Color a, Color b, double angle = 0)
    {
        var g = new LinearGradientBrush(a, b, angle);
        g.Freeze();
        return g;
    }

    protected static Color Alpha(Color c, double a) => Color.FromArgb((byte)Math.Round(255 * Math.Clamp(a, 0, 1)), c.R, c.G, c.B);

    protected static Color Mix(Color a, Color b, double t) =>
        Color.FromArgb(a.A, (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    protected static double Light(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;

    /// <summary>The colour with its hue turned (greys stay grey): a gradient's other end.</summary>
    protected static Color Turn(Color c, double degrees)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        if (d < 0.02) return c;
        double h = max == r ? (g - b) / d : max == g ? 2 + (b - r) / d : 4 + (r - g) / d;
        h = ((h * 60 + degrees) % 360 + 360) % 360 / 60;
        double x = d * (1 - Math.Abs(h % 2 - 1));
        var (r1, g1, b1) = (int)h switch { 0 => (d, x, 0.0), 1 => (x, d, 0.0), 2 => (0.0, d, x), 3 => (0.0, x, d), 4 => (x, 0.0, d), _ => (d, 0.0, x) };
        return Color.FromArgb(c.A, (byte)(255 * (r1 + min)), (byte)(255 * (g1 + min)), (byte)(255 * (b1 + min)));
    }

    /// <summary>A shadow under a faint background's texts, to read over whatever is behind.</summary>
    protected static Effect? Shadow(Color back) =>
        back.A < 128 ? new DropShadowEffect { ShadowDepth = 0, BlurRadius = 5, Opacity = 0.9, Color = Colors.Black } : null;
}

/// <summary>A level (0–1) drawn by its style; it glides to a new one.</summary>
internal sealed class StatusMeter : FrameworkElement
{
    private static readonly DependencyProperty LevelProperty = DependencyProperty.Register("Level", typeof(double), typeof(StatusMeter),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    private bool known;

    /// <summary>Draws it: where, its size, the level (null: none, for a style that draws something without one).</summary>
    public Action<DrawingContext, Size, double?>? Paint { get; set; }

    public void Set(double? level)
    {
        if (level is not { } l)
        {
            known = false;
            BeginAnimation(LevelProperty, null);
            InvalidateVisual();
            return;
        }
        l = Math.Clamp(l, 0, 1);
        if (known) BeginAnimation(LevelProperty, new DoubleAnimation(l, TimeSpan.FromMilliseconds(160)) { EasingFunction = new QuadraticEase() });
        else
        {
            BeginAnimation(LevelProperty, null);
            SetValue(LevelProperty, l);
        }
        known = true;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc) => Paint?.Invoke(dc, RenderSize, known ? (double)GetValue(LevelProperty) : null);
}

/// <summary>
/// The newer styles' icons, drawn (24 × 24, scaled): filled or in lines, a volume's waves lit up to its level and the
/// others faint. A glyph without a drawing is the icon font's.
/// </summary>
internal sealed class StatusIcon : FrameworkElement
{
    private readonly bool filled;
    private string glyph = "";
    private Brush brush = Brushes.White;

    public StatusIcon(double size, bool filled)
    {
        Width = Height = size;
        this.filled = filled;
        VerticalAlignment = VerticalAlignment.Center;
    }

    public string Glyph { set { glyph = value; InvalidateVisual(); } }
    public Brush Brush { set { brush = value; InvalidateVisual(); } }

    private static Geometry G(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }

    private static readonly Geometry speaker = G("M3,9.5 H6.5 L11.5,5 V19 L6.5,14.5 H3 Z"), cross = G("M15.5,9.5 L20.5,14.5 M20.5,9.5 L15.5,14.5"),
        play = G("M7.5,5 L18.5,12 L7.5,19 Z"), pause = G("M8.5,5.5 V18.5 M15.5,5.5 V18.5"),
        next = G("M5.5,5.5 L15,12 L5.5,18.5 Z"), nextLine = G("M18.5,5.5 V18.5"),
        previous = G("M18.5,5.5 L9,12 L18.5,18.5 Z"), previousLine = G("M5.5,5.5 V18.5"), stop = G("M6.5,6.5 H17.5 V17.5 H6.5 Z");
    private static readonly Geometry[] waves = { G("M14.5,9.2 A4,4 0 0 1 14.5,14.8"), G("M17,6.7 A7.5,7.5 0 0 1 17,17.3"), G("M19.5,4.2 A11,11 0 0 1 19.5,19.8") };

    protected override void OnRender(DrawingContext dc)
    {
        var line = new Pen(brush, filled ? 2 : 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var thick = new Pen(brush, filled ? 4 : 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        var body = filled ? brush : null;
        dc.PushTransform(new ScaleTransform(ActualWidth / 24, ActualHeight / 24));
        int lit = glyph switch
        {
            StatusOverlay.Glyphs.Volume0 => 0, StatusOverlay.Glyphs.Volume1 => 1, StatusOverlay.Glyphs.Volume2 => 2, StatusOverlay.Glyphs.Volume3 => 3, _ => -1,
        };
        if (lit >= 0)
        {
            dc.DrawGeometry(body, line, speaker);
            for (int i = 0; i < 3; i++)
            {
                if (i >= lit) dc.PushOpacity(0.28);
                dc.DrawGeometry(null, line, waves[i]);
                if (i >= lit) dc.Pop();
            }
        }
        else switch (glyph)
        {
            case StatusOverlay.Glyphs.Mute: dc.DrawGeometry(body, line, speaker); dc.DrawGeometry(null, line, cross); break;
            case StatusOverlay.Glyphs.Play or StatusOverlay.Glyphs.PlayPause: dc.DrawGeometry(body, line, play); break;
            case StatusOverlay.Glyphs.Pause: dc.DrawGeometry(null, thick, pause); break;
            case StatusOverlay.Glyphs.Next: dc.DrawGeometry(body, line, next); dc.DrawGeometry(null, line, nextLine); break;
            case StatusOverlay.Glyphs.Previous: dc.DrawGeometry(body, line, previous); dc.DrawGeometry(null, line, previousLine); break;
            case StatusOverlay.Glyphs.Stop: dc.DrawGeometry(body, line, stop); break;
            default:
                var font = TryFindResource("IconFont") as FontFamily ?? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
                var t = new FormattedText(glyph, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 21, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(t, new Point(12 - t.Width / 2, 12 - t.Height / 2));
                break;
        }
        dc.Pop();
    }
}

/// <summary>As it was from the start: the icon font, the app's font, a thin bar on a rounded box.</summary>
internal sealed class StandardLook : StatusLook
{
    private readonly TextBlock icon, title, value, note;
    private readonly Border track, fill, card;
    private readonly StackPanel row;

    public override bool Pops => false;

    public StandardLook()
    {
        icon = new TextBlock { FontSize = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        title = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        value = new TextBlock { FontSize = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        note = new TextBlock { FontSize = 15, Opacity = 0.75, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        fill = new Border { CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left };
        track = new Border { Height = 6, Width = W, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 8, 0, 0), Child = fill };
        var words = new StackPanel { Width = W, VerticalAlignment = VerticalAlignment.Center, Children = { Line(title, value), note, track, picture } };
        row = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, words } };
        Root = card = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 12, 20, 12), Child = row };
    }

    protected override void Show(StatusContent c)
    {
        icon.Text = c.Glyph;
        title.Text = c.Text;
        Put(value, c.Detail);
        Put(note, c.Note);
        track.Visibility = c.Level == null ? Visibility.Collapsed : Visibility.Visible;
        if (c.Level is { } l) fill.Width = Math.Clamp(l, 0, 1) * W;
    }

    public override void Colour(Color back, Color text, Color bar)
    {
        card.Background = Solid(back);
        icon.Foreground = title.Foreground = value.Foreground = note.Foreground = Solid(text);
        fill.Background = Solid(bar);
        track.Background = Solid(Color.FromArgb(70, bar.R, bar.G, bar.B));
        row.Effect = Shadow(back);
    }
}

/// <summary>A sheet of dark glass with a lit edge, the icon on a coloured disc, a thick bar with a knob.</summary>
internal sealed class GlassLook : StatusLook
{
    private readonly TextBlock title, value, note;
    private readonly StatusIcon icon = new(26, true) { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly StatusMeter bar = new() { Width = W, Height = 18, Margin = new Thickness(0, 6, 0, 0) };
    private readonly Border card, sheen, disc;
    private readonly StackPanel row;
    private Color text, accent;
    private bool muted;

    public GlassLook()
    {
        var font = Font("Segoe UI Variable Text, Segoe UI");
        title = Words(font, 18, FontWeights.SemiBold);
        value = Words(font, 18, FontWeights.Normal, 0.85);
        value.Margin = new Thickness(16, 0, 0, 0);
        note = Words(font, 14, FontWeights.Normal, 0.7);
        disc = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center, Child = icon };
        bar.Paint = (dc, size, level) =>
        {
            if (level is not { } l) return;
            const double h = 10, r = 8;
            double y = (size.Height - h) / 2, x = r + l * (size.Width - 2 * r);
            dc.DrawRoundedRectangle(Solid(Alpha(text, 0.16)), null, new Rect(0, y, size.Width, h), h / 2, h / 2);
            var lit = muted ? Solid(Alpha(text, 0.35)) : Gradient(Turn(accent, 35), accent);
            dc.DrawRoundedRectangle(lit, null, new Rect(0, y, Math.Max(h, x), h), h / 2, h / 2);
            dc.DrawEllipse(Solid(Color.FromArgb(60, 0, 0, 0)), null, new Point(x, size.Height / 2 + 1), r + 0.8, r + 0.8);
            dc.DrawEllipse(Solid(muted ? Mix(text, Colors.Gray, 0.5) : text), null, new Point(x, size.Height / 2), r, r);
        };
        var words = new StackPanel { Width = W, VerticalAlignment = VerticalAlignment.Center, Children = { Line(title, value), note, bar, picture } };
        row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 12, 20, 12), Children = { disc, words } };
        sheen = new Border { CornerRadius = new CornerRadius(21) };
        card = new Border { CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1.2), Child = new Grid { Children = { sheen, row } } };
        Root = card;
    }

    protected override void Show(StatusContent c)
    {
        muted = c.Muted;
        icon.Glyph = c.Glyph;
        title.Text = c.Text;
        Put(value, c.Detail);
        Put(note, c.Note);
        bar.Visibility = c.Level == null ? Visibility.Collapsed : Visibility.Visible;
        bar.Set(c.Level);
        Disc();
    }

    private void Disc() => disc.Background = muted ? Solid(Alpha(text, 0.22)) : Gradient(Turn(accent, 35), accent, 60);

    public override void Colour(Color back, Color text, Color bar)
    {
        (this.text, accent) = (text, bar);
        double a = back.A / 255.0;
        card.Background = Gradient(Mix(back, Colors.White, 0.16), back, 90);
        card.BorderBrush = Gradient(Alpha(Colors.White, 0.5 * Math.Max(a, 0.25)), Alpha(Colors.White, 0.1 * Math.Max(a, 0.25)), 70);
        // (light falling across the top)
        var s = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0.35, 1) };
        s.GradientStops.Add(new GradientStop(Alpha(Colors.White, 0.16 * a), 0));
        s.GradientStops.Add(new GradientStop(Alpha(Colors.White, 0.05 * a), 0.5));
        s.GradientStops.Add(new GradientStop(Alpha(Colors.White, 0), 0.51));
        sheen.Background = s;
        title.Foreground = value.Foreground = note.Foreground = Solid(text);
        icon.Brush = Solid(text);
        row.Effect = Shadow(back);
        Disc();
        this.bar.InvalidateVisual();
    }
}

/// <summary>A capsule that is its own bar: it fills behind the texts.</summary>
internal sealed class PillLook : StatusLook
{
    private readonly TextBlock title, value, note;
    private readonly StatusIcon icon = new(28, true) { Margin = new Thickness(0, 0, 14, 0) };
    private readonly StatusMeter level = new();
    private readonly StackPanel content;
    private Color back, text, accent;
    private bool muted;

    public PillLook()
    {
        var font = Font("Segoe UI Variable Display, Segoe UI");
        title = Words(font, 19, FontWeights.SemiBold);
        value = Words(font, 21, FontWeights.Bold);
        value.Margin = new Thickness(16, 0, 0, 0);
        note = Words(font, 14, FontWeights.Normal, 0.75);
        level.Paint = (dc, size, l) =>
        {
            double r = Math.Min(31, size.Height / 2);
            var all = new Rect(size);
            dc.DrawRoundedRectangle(Solid(back), null, all, r, r);
            if (l is not { } at || at <= 0) return;
            dc.PushClip(new RectangleGeometry(all, r, r));
            // (its end is round too, less so at the low end; the capsule cuts its left)
            double w = at * size.Width, end = Math.Min(r, w);
            dc.DrawRoundedRectangle(muted ? Solid(Alpha(text, 0.16)) : Gradient(Readable(Turn(accent, 18)), Readable(accent)), null, new Rect(-r, 0, w + r, size.Height), end, end);
            dc.Pop();
        };
        var line = Line(title, value);
        line.VerticalAlignment = VerticalAlignment.Center;
        var words = new StackPanel { Width = W, VerticalAlignment = VerticalAlignment.Center, Children = { line, note, picture } };
        content = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 9, 26, 9), Children = { icon, words } };
        Root = new Grid { MinHeight = 62, Children = { level, content } };
    }

    /// <summary>The bar's colour, dimmed (or lit) until the texts read on it.</summary>
    private Color Readable(Color c)
    {
        var to = Light(text) > 0.5 ? Colors.Black : Colors.White;
        for (int i = 0; i < 8 && Math.Abs(Light(text) - Light(c)) < 0.42; i++) c = Mix(c, to, 0.12);
        return c;
    }

    protected override void Show(StatusContent c)
    {
        muted = c.Muted;
        icon.Glyph = c.Glyph;
        title.Text = c.Text;
        Put(value, c.Detail);
        Put(note, c.Note);
        level.Set(c.Level);
    }

    public override void Colour(Color back, Color text, Color bar)
    {
        (this.back, this.text, accent) = (back, text, bar);
        title.Foreground = value.Foreground = note.Foreground = Solid(text);
        icon.Brush = Solid(text);
        content.Effect = Shadow(back);
        level.InvalidateVisual();
    }
}

/// <summary>A round gauge with the icon in it, the value large beside it.</summary>
internal sealed class RingLook : StatusLook
{
    private readonly TextBlock title, value, note;
    private readonly StatusIcon icon = new(32, true) { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly StatusMeter ring = new() { Width = 78, Height = 78 };
    private readonly Border card;
    private readonly StackPanel all;
    private Color text, accent;
    private bool muted;

    public RingLook()
    {
        value = Words(Nunito, 32, FontWeights.ExtraBold);
        title = Words(Nunito, 17, FontWeights.Bold);
        note = Words(Nunito, 15, FontWeights.Bold, 0.7);
        value.LineHeight = 35;
        value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        ring.Paint = (dc, size, level) =>
        {
            const double thick = 8, from = 135, sweep = 270;
            var mid = new Point(size.Width / 2, size.Height / 2);
            double r = size.Width / 2 - thick / 2;
            if (level is not { } l)
            {
                dc.DrawEllipse(Solid(Alpha(accent, 0.16)), new Pen(Solid(Alpha(accent, 0.9)), 3), mid, r, r);
                return;
            }
            Pen Round(Brush b) => new(b, thick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawGeometry(null, Round(Solid(Alpha(text, 0.14))), Arc(mid, r, from, sweep));
            if (l <= 0.002) return;
            dc.DrawGeometry(null, Round(muted ? Solid(Alpha(text, 0.4)) : Gradient(Turn(accent, -45), Turn(accent, 30))), Arc(mid, r, from, sweep * l));
        };
        var gauge = new Grid { Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center, Children = { ring, icon } };
        var words = new StackPanel { Width = 200, VerticalAlignment = VerticalAlignment.Center, Children = { value, title, note } };
        picture.HorizontalAlignment = HorizontalAlignment.Center;
        all = new StackPanel { Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { gauge, words } }, picture } };
        Root = card = new Border { CornerRadius = new CornerRadius(26), Padding = new Thickness(14, 12, 14, 12), Child = all };
    }

    private static Geometry Arc(Point mid, double r, double from, double sweep)
    {
        Point At(double degrees) => new(mid.X + r * Math.Cos(degrees * Math.PI / 180), mid.Y + r * Math.Sin(degrees * Math.PI / 180));
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(At(from), false, false);
            c.ArcTo(At(from + sweep), new Size(r, r), 0, sweep > 180, SweepDirection.Clockwise, true, true);
        }
        g.Freeze();
        return g;
    }

    protected override void Show(StatusContent c)
    {
        muted = c.Muted;
        icon.Glyph = c.Glyph;
        Put(value, c.Detail);
        title.Text = c.Text;
        // (under a value the title is its label; alone it's the status itself)
        bool label = !string.IsNullOrEmpty(c.Detail);
        title.FontSize = label ? 17 : 22;
        title.Opacity = label ? 0.75 : 1;
        Put(note, c.Note);
        ring.Set(c.Level);
    }

    public override void Colour(Color back, Color text, Color bar)
    {
        (this.text, accent) = (text, bar);
        card.Background = Solid(back);
        title.Foreground = value.Foreground = note.Foreground = Solid(text);
        icon.Brush = Solid(text);
        all.Effect = Shadow(back);
        ring.InvalidateVisual();
    }
}

/// <summary>A dashboard's readout: cut corners, a lit edge, narrow capitals and a bar of segments that glow.</summary>
internal sealed class NeonLook : StatusLook
{
    private const int Segments = 24;
    private readonly TextBlock title, value, note;
    private readonly StatusIcon icon = new(36, false) { Margin = new Thickness(0, 0, 16, 0) };
    private readonly StatusMeter frame = new(), bar = new() { Width = W, Height = 14, Margin = new Thickness(0, 7, 0, 0) };
    private readonly StackPanel row;
    private Color back, text, accent;
    private bool muted;

    public NeonLook()
    {
        var font = Font("Bahnschrift, Segoe UI");
        title = Words(font, 21, FontWeights.SemiBold);
        value = Words(font, 25, FontWeights.Bold);
        value.Margin = new Thickness(16, 0, 0, 0);
        note = Words(font, 16, FontWeights.Normal, 0.75);
        title.FontStretch = value.FontStretch = note.FontStretch = FontStretches.Condensed;
        frame.Paint = (dc, size, _) =>
        {
            const double cut = 14, o = 1;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(o + cut, o), true, true);
                c.PolyLineTo(new[] { new Point(size.Width - o, o), new Point(size.Width - o, size.Height - o - cut), new Point(size.Width - o - cut, size.Height - o),
                    new Point(o, size.Height - o), new Point(o, o + cut) }, true, false);
            }
            var other = Turn(accent, 110);
            dc.DrawGeometry(Solid(back), new Pen(Gradient(Alpha(accent, 0.9), Alpha(other, 0.9)), 1.5), g);
            // two brighter corners
            dc.DrawLine(new Pen(Solid(accent), 3.5), new Point(o, o + cut + 18), new Point(o, o + cut));
            dc.DrawLine(new Pen(Solid(accent), 3.5), new Point(o, o + cut), new Point(o + cut, o));
            dc.DrawLine(new Pen(Solid(other), 3.5), new Point(size.Width - o, size.Height - o - cut), new Point(size.Width - o - cut, size.Height - o));
            dc.DrawLine(new Pen(Solid(other), 3.5), new Point(size.Width - o, size.Height - o - cut - 18), new Point(size.Width - o, size.Height - o - cut));
        };
        bar.Paint = (dc, size, level) =>
        {
            if (level is not { } l) return;
            const double gap = 3, lean = 4;
            double w = (size.Width - lean - gap * (Segments - 1)) / Segments;
            var other = Turn(accent, 110);
            for (int i = 0; i < Segments; i++)
            {
                double x = i * (w + gap), lit = Math.Clamp(l * Segments - i, 0, 1);
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(x + lean, 0), true, true);
                    c.PolyLineTo(new[] { new Point(x + lean + w, 0), new Point(x + w, size.Height), new Point(x, size.Height) }, false, false);
                }
                var colour = muted ? Mix(text, Colors.Gray, 0.6) : Mix(accent, other, i / (Segments - 1.0));
                dc.DrawGeometry(Solid(Alpha(colour, 0.16 + (muted ? 0.4 : 0.84) * lit)), null, g);
            }
        };
        var words = new StackPanel { Width = W, VerticalAlignment = VerticalAlignment.Center, Children = { Line(title, value), note, bar, picture } };
        row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 12, 22, 14), Children = { icon, words } };
        Root = new Grid { Children = { frame, row } };
    }

    protected override void Show(StatusContent c)
    {
        muted = c.Muted;
        icon.Glyph = c.Glyph;
        title.Text = c.Text.ToUpper(System.Globalization.CultureInfo.CurrentCulture);
        Put(value, c.Detail?.Any(char.IsDigit) == true ? c.Detail : c.Detail?.ToUpper(System.Globalization.CultureInfo.CurrentCulture));
        Put(note, c.Note);
        bar.Visibility = c.Level == null ? Visibility.Collapsed : Visibility.Visible;
        bar.Set(c.Level);
    }

    public override void Colour(Color back, Color text, Color bar)
    {
        (this.back, this.text, accent) = (back, text, bar);
        title.Foreground = note.Foreground = Solid(text);
        value.Foreground = Solid(bar);
        icon.Brush = Solid(bar);
        icon.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 12, Opacity = 0.9, Color = bar };
        value.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 10, Opacity = 0.7, Color = bar };
        this.bar.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 10, Opacity = 0.7, Color = Turn(bar, 55) };
        row.Effect = Shadow(back);
        frame.InvalidateVisual();
        this.bar.InvalidateVisual();
    }
}

/// <summary>No box (until its background is given some opacity): a large light value over a hairline with a dot.</summary>
internal sealed class MinimalLook : StatusLook
{
    private const double Wide = 280;
    private readonly TextBlock title, value, note;
    private readonly StatusIcon icon = new(26, false) { Margin = new Thickness(0, 0, 10, 0) };
    private readonly StatusMeter bar = new() { Width = Wide, Height = 10, Margin = new Thickness(0, 4, 0, 0) };
    private readonly Border card;
    private readonly StackPanel all;
    private Color text, accent;
    private bool muted;

    public MinimalLook()
    {
        var font = Font("Segoe UI Variable Display, Segoe UI");
        title = Words(font, 19, FontWeights.Normal);
        value = Words(font, 38, FontWeights.Light);
        value.Margin = new Thickness(16, 0, 0, 0);
        value.LineHeight = 42;
        value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        note = Words(font, 15, FontWeights.Normal, 0.8);
        bar.Paint = (dc, size, level) =>
        {
            if (level is not { } l) return;
            double y = size.Height / 2, r = 4.5, x = r + l * (size.Width - 2 * r);
            var lit = Solid(muted ? Alpha(accent, 0.5) : accent);
            dc.DrawRectangle(Solid(Alpha(text, 0.35)), null, new Rect(0, y - 0.75, size.Width, 1.5));
            dc.DrawRectangle(lit, null, new Rect(0, y - 1.25, x, 2.5));
            dc.DrawEllipse(lit, null, new Point(x, y), r, r);
        };
        DockPanel.SetDock(icon, Dock.Left);
        DockPanel.SetDock(value, Dock.Right);
        var top = new DockPanel { Children = { icon, value, title } };
        all = new StackPanel { Width = Wide, Children = { top, note, bar, picture } };
        Root = card = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(16, 8, 16, 10), Child = all };
    }

    protected override void Show(StatusContent c)
    {
        muted = c.Muted;
        icon.Glyph = c.Glyph;
        title.Text = c.Text;
        Put(value, c.Detail);
        // (a word or a gain takes more room than a percentage)
        value.FontSize = c.Detail?.Any(char.IsDigit) != true ? 26 : c.Detail.Length > 5 ? 28 : 38;
        Put(note, c.Note);
        bar.Visibility = c.Level == null ? Visibility.Collapsed : Visibility.Visible;
        bar.Set(c.Level);
    }

    public override void Colour(Color back, Color text, Color bar)
    {
        (this.text, accent) = (text, bar);
        card.Background = Solid(back);
        title.Foreground = value.Foreground = note.Foreground = Solid(text);
        icon.Brush = Solid(text);
        all.Effect = Shadow(back);
        this.bar.InvalidateVisual();
    }
}
