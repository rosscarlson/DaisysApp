using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>A touchscreen page as the box takes it: the picture, the same "lit" (its buttons pressed, its status lights
/// on), and its zones (<c>pages.h</c> in the box's firmware): <c>p,&lt;page&gt;</c> a tab, <c>c,&lt;cell&gt;</c> a button,
/// <c>l,&lt;input&gt;</c> lit while that input is held; each with x, y, w, h.</summary>
internal sealed record TouchPicture(BitmapSource Normal, BitmapSource Lit, List<(char Kind, string Arg, Rect Area)> Zones)
{
    public string ZoneLine(int page) =>
        $"tzones {page} " + string.Join(' ', Zones.Select(z =>
            string.Create(CultureInfo.InvariantCulture, $"{z.Kind},{z.Arg},{(int)z.Area.X},{(int)z.Area.Y},{(int)z.Area.Width},{(int)z.Area.Height}")));
}

/// <summary>
/// The 3.5" touchscreen's pages (480 × 320), drawn here in the round knob's look (<see cref="KnobPage"/>: black, cyan
/// #1EB2E6 and navy, red #FF3020 for what's pressed, Segoe UI Black / Bold): a row of tabs at the top (the profile's
/// pages of buttons, then STATUS), and under it a page's grid of buttons, or the status page (the profile in use and
/// every input of the box, lit while it's held).
/// </summary>
internal static class TouchPage
{
    public const int W = 480, H = 320, TabH = 40, StripH = 28, StripGap = 6;

    /// <summary>Where the strip of the 4 push buttons starts (the bottom of every page).</summary>
    public const double StripY = H - StripH - StripGap;

    private static readonly Color Acc = Color.FromRgb(255, 48, 32), Sec = Color.FromRgb(30, 178, 230),
        Navy = Color.FromRgb(12, 70, 160), Tile = Color.FromRgb(10, 22, 40), Empty = Color.FromRgb(16, 16, 20),
        White = Color.FromRgb(240, 240, 240), Grey = Color.FromRgb(110, 110, 110);

    private static readonly Typeface Black = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
    private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// <summary>The tabs: the pages of buttons, then STATUS.</summary>
    public static List<string> Tabs(BoxProfile p) => p.Screens.Select(s => s.Name).Append(T("Status")).ToList();

    /// <summary>A grid cell's place on a page of buttons.</summary>
    public static Rect CellArea(TouchScreen s, int cell)
    {
        int cols = Math.Clamp(s.Columns, 1, 8), rows = Math.Clamp(s.Rows, 1, 6);
        const double gap = 8, top = TabH + 8;
        double w = (W - gap * (cols + 1)) / cols, h = (StripY - top - gap * rows) / rows;
        return new Rect(gap + cell % cols * (w + gap), top + cell / cols * (h + gap), w, h);
    }

    /// <summary>Page <paramref name="index"/> of a profile: one of its pages of buttons.</summary>
    public static TouchPicture Buttons(BoxProfile p, int index)
    {
        var s = p.Screens[index];
        var zones = new List<(char, string, Rect)>();
        BitmapSource Draw(bool lit) => Render(d =>
        {
            Tabs(d, Tabs(p), index, lit ? null : zones);
            int cells = Math.Clamp(s.Columns, 1, 8) * Math.Clamp(s.Rows, 1, 6);
            for (int c = 0; c < cells; c++)
            {
                var r = CellArea(s, c);
                if (!s.Buttons.TryGetValue(c, out var b) || (string.IsNullOrWhiteSpace(b.Name) && b.Icon == null && b.Action is null or { IsEmpty: true }))
                {
                    d.DrawRoundedRectangle(Brush(Empty), null, r, 10, 10);
                    continue;
                }
                if (!lit) zones.Add(('c', c.ToString(CultureInfo.InvariantCulture), r));
                ButtonTile(d, r, b, lit);
            }
            Strip(d, p, lit, lit ? null : zones);
        });
        return new TouchPicture(Draw(false), Draw(true), zones);
    }

    private static void ButtonTile(DrawingContext d, Rect r, TouchButton b, bool lit)
    {
        d.DrawRoundedRectangle(Brush(lit ? Acc : Tile), new Pen(Brush(lit ? Acc : Navy), 1.5), Inset(r, 0.75), 10, 10);
        bool hasIcon = IconLibrary.GeometryOf(b.Icon) is { } icon && !icon.IsEmpty();
        bool hasName = !string.IsNullOrWhiteSpace(b.Name);
        double iconSize = Math.Min(r.Width * 0.45, r.Height * (hasName ? 0.42 : 0.6));
        double nameY = r.Y + r.Height * (hasIcon ? 0.76 : 0.5);
        if (hasIcon)
        {
            double cy = hasName ? r.Y + r.Height * 0.38 : r.Y + r.Height / 2;
            d.PushTransform(new MatrixTransform(iconSize / 24, 0, 0, iconSize / 24, r.X + r.Width / 2 - iconSize / 2, cy - iconSize / 2));
            d.DrawGeometry(Brush(lit ? White : Sec), null, IconLibrary.GeometryOf(b.Icon));
            d.Pop();
        }
        if (hasName)
        {
            double size = hasIcon ? 15 : 20;
            while (size > 8 && Text(b.Name, size, Black, White).WidthIncludingTrailingWhitespace > r.Width - 12) size--;
            Centred(d, Text(b.Name, size, Black, White), r.X + r.Width / 2, nameY);
        }
    }

    /// <summary>The status page (the last one): the profile in use, and the box's buttons, switches and knobs, each
    /// part lit while it's held (red), or for a moment when a knob's turned (cyan).</summary>
    public static TouchPicture Status(BoxProfile p, int index)
    {
        var zones = new List<(char, string, Rect)>();
        BitmapSource Draw(bool lit) => Render(d =>
        {
            Tabs(d, Tabs(p), index, lit ? null : zones);
            Spaced(d, T("In use").ToUpperInvariant(), 16, 62, 9, Sec, 1.4, centre: false);
            string name = p.Name;
            double size = 22;
            while (size > 10 && Text(name, size, Black, White).WidthIncludingTrailingWhitespace > 300) size--;
            d.DrawText(Text(name, size, Black, White), new Point(16, 70));

            void Part(string id, Rect r, string label, bool turn)
            {
                if (!lit) zones.Add(('l', id, r));
                var fill = lit ? (turn ? Sec : Acc) : Tile;
                d.DrawRoundedRectangle(Brush(fill), new Pen(Brush(lit ? fill : Navy), 1.2), Inset(r, 0.6), 6, 6);
                double s = Math.Min(14, r.Height * 0.5);
                Centred(d, Text(label, s, Black, lit ? (turn ? Colors.Black : White) : Grey), r.X + r.Width / 2, r.Y + r.Height / 2);
            }

            const double x0 = 100, width = W - x0 - 10;
            // switches: up over down (the buttons are the strip at the bottom)
            Label(d, T("Switches"), 131);
            double sw = (width - 7 * 6) / 8;
            for (int i = 0; i < 8; i++)
            {
                double x = x0 + i * (sw + 6);
                Part($"Toggle{i + 1}Up", new Rect(x, 104, sw, 26), $"{i + 1}▲", false);
                Part($"Toggle{i + 1}Down", new Rect(x, 133, sw, 26), $"{i + 1}▼", false);
            }
            // knobs: turn right over press over turn left
            Label(d, T("Knobs"), 211);
            for (int i = 0; i < 8; i++)
            {
                double x = x0 + i * (sw + 6);
                Part($"Knob{i + 1}Right", new Rect(x, 172, sw, 24), "▶", true);
                Part($"Knob{i + 1}Press", new Rect(x, 199, sw, 26), (i + 1).ToString(CultureInfo.InvariantCulture), false);
                Part($"Knob{i + 1}Left", new Rect(x, 228, sw, 24), "◀", true);
            }
            Strip(d, p, lit, lit ? null : zones);
        });
        return new TouchPicture(Draw(false), Draw(true), zones);
    }

    /// <summary>A push button's name on the strip.</summary>
    public static string ButtonName(BoxProfile p, int i) =>
        p.ButtonNames.TryGetValue($"Button{i}", out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : F("Button {0}", i);

    /// <summary>The strip along the bottom of every page: the 4 push buttons under the screen, each lit (red) while
    /// it's held.</summary>
    private static void Strip(DrawingContext d, BoxProfile p, bool lit, List<(char, string, Rect)>? zones)
    {
        const double gap = 8;
        double w = (W - gap * 5) / 4;
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(gap + i * (w + gap), StripY, w, StripH);
            zones?.Add(('l', $"Button{i + 1}", r));
            d.DrawRoundedRectangle(Brush(lit ? Acc : Tile), new Pen(Brush(lit ? Acc : Navy), 1.2), Inset(r, 0.6), 7, 7);
            string name = ButtonName(p, i + 1);
            double size = 13;
            while (size > 8 && Text(name, size, Black, White).WidthIncludingTrailingWhitespace > r.Width - 10) size--;
            Centred(d, Text(name, size, Black, lit ? White : Sec), r.X + r.Width / 2, r.Y + r.Height / 2);
        }
    }

    private static void Label(DrawingContext d, string s, double y) => Spaced(d, s.ToUpperInvariant(), 16, y, 9, Grey, 1.2, centre: false);

    /// <summary>The row of tabs: the one showing white over a red line, the others cyan.</summary>
    private static void Tabs(DrawingContext d, List<string> tabs, int index, List<(char, string, Rect)>? zones)
    {
        double w = (double)W / tabs.Count;
        d.DrawRectangle(Brush(Navy), null, new Rect(0, TabH - 1, W, 1));
        for (int i = 0; i < tabs.Count; i++)
        {
            var r = new Rect(i * w, 0, w, TabH);
            zones?.Add(('p', i.ToString(CultureInfo.InvariantCulture), r));
            string s = tabs[i].ToUpperInvariant();
            while (s.Length > 1 && SpacedWidth(s, 10, 1.4) > w - 14) s = s[..^1];
            Spaced(d, s, r.X + w / 2, TabH / 2 - 1, 10, i == index ? White : Sec, 1.4);
            if (i == index) d.DrawRoundedRectangle(Brush(Acc), null, new Rect(r.X + w / 2 - 22, TabH - 5, 44, 4), 2, 2);
        }
    }

    private static BitmapSource Render(Action<DrawingContext> draw)
    {
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen())
        {
            d.DrawRectangle(Brushes.Black, null, new Rect(0, 0, W, H));
            draw(d);
        }
        var bmp = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    /// <summary>The picture as the box takes it: runs of one colour (as <see cref="KnobPage.Runs"/>).</summary>
    public static byte[] Runs(BitmapSource bmp)
    {
        var px = new byte[W * H * 4];
        bmp.CopyPixels(px, W * 4, 0);
        using var o = new MemoryStream();
        int run = 0;
        ushort last = 0;
        for (int i = 0; i < W * H; i++)
        {
            int b = px[i * 4], g = px[i * 4 + 1], r = px[i * 4 + 2];
            var c = (ushort)((r >> 3) << 11 | (g >> 2) << 5 | b >> 3);
            if (run > 0 && (c != last || run == ushort.MaxValue)) { Write(o, run, last); run = 0; }
            last = c;
            run++;
        }
        Write(o, run, last);
        return o.ToArray();
    }

    /// <summary>A line and the picture's runs after it, as one message.</summary>
    public static byte[] Message(string head, BitmapSource bmp)
    {
        var runs = Runs(bmp);
        return Encoding.ASCII.GetBytes($"{head} {runs.Length}\n").Concat(runs).ToArray();
    }

    private static void Write(Stream o, int run, ushort c)
    {
        o.WriteByte((byte)run);
        o.WriteByte((byte)(run >> 8));
        o.WriteByte((byte)(c >> 8));
        o.WriteByte((byte)c);
    }

    private static Rect Inset(Rect r, double by) => new(r.X + by, r.Y + by, Math.Max(0, r.Width - 2 * by), Math.Max(0, r.Height - 2 * by));

    private static Brush Brush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static FormattedText Text(string s, double size, Typeface face, Color c) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, Brush(c), 1.0);

    private static void Centred(DrawingContext d, FormattedText t, double x, double y) =>
        d.DrawText(t, new Point(x - t.WidthIncludingTrailingWhitespace / 2, y - t.Height / 2));

    private static double SpacedWidth(string s, double size, double spacing) =>
        s.Sum(ch => Text(ch.ToString(), size, Bold, White).WidthIncludingTrailingWhitespace) + spacing * (s.Length - 1);

    /// <summary>Letter-spaced capitals, centred on x (or starting at it).</summary>
    private static void Spaced(DrawingContext d, string s, double x, double y, double size, Color c, double spacing, bool centre = true)
    {
        double cx = centre ? x - SpacedWidth(s, size, spacing) / 2 : x;
        foreach (var ch in s)
        {
            var l = Text(ch.ToString(), size, Bold, c);
            d.DrawText(l, new Point(cx, y - l.Height / 2));
            cx += l.WidthIncludingTrailingWhitespace + spacing;
        }
    }
}
