using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>A touchscreen page as the box takes it: the picture, the same "lit" (its buttons pressed, its status lights
/// on), and its zones (<c>pages.h</c> in the box's firmware): <c>c,&lt;cell&gt;</c> a button,
/// <c>l,&lt;input&gt;</c> lit while that input is held; each with x, y, w, h.</summary>
internal sealed record TouchPicture(BitmapSource Normal, BitmapSource Lit, List<(char Kind, string Arg, Rect Area)> Zones)
{
    public string ZoneLine(int page) =>
        $"tzones {page} " + string.Join(' ', Zones.Select(z =>
            string.Create(CultureInfo.InvariantCulture, $"{z.Kind},{z.Arg},{(int)z.Area.X},{(int)z.Area.Y},{(int)z.Area.Width},{(int)z.Area.Height}")));
}

/// <summary>
/// The 3.5" touchscreen's pages (480 × 320), drawn here in the round knob's look (<see cref="KnobPage"/>: black, cyan
/// #1EB2E6 and navy, red #FF3020 for what's pressed, Segoe UI Black / Bold): a profile's 4 pages of buttons (since
/// 4.32.0j: the push button under the screen shows its page), each with its name across the top ("Page 2" if it has
/// none; 4.32.0k), its grid of buttons, and the strip along the bottom (the pages' names, this one marked); the System
/// profile's 3 pages show the box's inputs instead (<see cref="Status"/>), lit while they're held.
/// </summary>
internal static class TouchPage
{
    public const int W = 480, H = 320, HeaderH = 40, StripH = 28, StripGap = 6;

    /// <summary>Where the strip of the 4 push buttons starts (the bottom of every page).</summary>
    public const double StripY = H - StripH - StripGap;

    private static readonly Color Acc = Color.FromRgb(255, 48, 32), Sec = Color.FromRgb(30, 178, 230),
        Navy = Color.FromRgb(12, 70, 160), Tile = Color.FromRgb(10, 22, 40), Empty = Color.FromRgb(16, 16, 20),
        White = Color.FromRgb(240, 240, 240), Grey = Color.FromRgb(110, 110, 110);

    private static readonly Typeface Black = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
    private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// <summary>A grid cell's place on a page of buttons.</summary>
    public static Rect CellArea(TouchScreen s, int cell)
    {
        int cols = Math.Clamp(s.Columns, 1, 8), rows = Math.Clamp(s.Rows, 1, 6);
        const double gap = 8;
        const double top = HeaderH + gap;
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
            Header(d, PageNames(p)[index]);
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
            Strip(d, PageNames(p), index, lit, lit ? null : zones);
        });
        return new TouchPicture(Draw(false), Draw(true), zones);
    }

    /// <summary>The System profile's pages of inputs (Buttons 2–4 show them; Button 1 its Tools page, since 4.33.0b).</summary>
    public static string[] SystemPages => new[] { T("All inputs"), T("Switches"), T("Knobs") };

    /// <summary>The pages' names (each page's own, or "Page 2"; the System profile's Tools page, then its 3 of inputs):
    /// at a page's top left and on the strip.</summary>
    public static List<string> PageNames(BoxProfile p) => p.IsSystem
        ? SystemPages.Prepend(p.Screens.Count > 0 && !string.IsNullOrWhiteSpace(p.Screens[0].Name) ? p.Screens[0].Name.Trim() : T("Tools")).ToList()
        : Enumerable.Range(0, BoxProfile.PageCount).Select(i => i < p.Screens.Count && !string.IsNullOrWhiteSpace(p.Screens[i].Name) ? p.Screens[i].Name.Trim() : F("Page {0}", i + 1)).ToList();

    /// <summary>(4.33.0k) Push button b's page n: its own name, or "Page 2" (its first) / "Page 2.3" (its third).</summary>
    public static string PageName(BoxProfile p, int b, int n)
    {
        if (p.IsSystem || n <= 0) return PageNames(p)[b];
        var s = p.Page(b, n);
        return !string.IsNullOrWhiteSpace(s.Name) ? s.Name.Trim() : DefaultName(b, n);
    }

    /// <summary>(4.33.0k) "Page 2", or "Page 2.3" for button 2's third page.</summary>
    public static string DefaultName(int b, int n) => n <= 0 ? F("Page {0}", b + 1) : F("Page {0}.{1}", b + 1, n + 1);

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

    /// <summary>The System profile's pages of inputs (<paramref name="page"/>): every input (0), the switches (1), the
    /// knobs (2), each part lit while it's held (red), or for a moment when a knob's turned (cyan), to check them by; on
    /// the switches' and knobs' pages the inverted ones marked (<paramref name="flippedSwitches"/>,
    /// <paramref name="flippedKnobs"/>: a bit each). <paramref name="index"/> is its place among the pages (1–3).</summary>
    public static TouchPicture Status(BoxProfile p, int page, int index, int flippedSwitches, int flippedKnobs)
    {
        var zones = new List<(char, string, Rect)>();
        var names = PageNames(p);
        BitmapSource Draw(bool lit) => Render(d =>
        {
            Header(d, names[index]);

            void Part(string id, Rect r, string label, bool turn, bool inverted = false)
            {
                if (!lit) zones.Add(('l', id, r));
                var fill = lit ? (turn ? Sec : Acc) : Tile;
                d.DrawRoundedRectangle(Brush(fill), new Pen(Brush(lit ? fill : inverted ? Sec : Navy), inverted && !lit ? 2 : 1.2), Inset(r, 0.6), 6, 6);
                double s = Math.Min(page == 0 ? 16 : 22, r.Height * 0.5);
                var c = lit ? (turn ? Colors.Black : White) : inverted ? Sec : Grey;
                double cy = r.Y + r.Height / 2 - (inverted ? 6 : 0);
                Centred(d, Text(label, s, Black, c), r.X + r.Width / 2, cy);
                if (inverted) Centred(d, Text(T("INV"), 9, Bold, c), r.X + r.Width / 2, cy + s * 0.5 + 8);
            }
            void Hint(string text) => Spaced(d, text.ToUpperInvariant(), W / 2.0, 270, 8, Grey, 1.1);

            bool SwitchInv(int i) => page == 1 && (flippedSwitches >> i & 1) != 0;
            bool KnobInv(int i) => page == 2 && (flippedKnobs >> i & 1) != 0;

            if (page == 0)
            {
                const double x0 = 100, width = W - x0 - 10;
                double sw = (width - 7 * 6) / 8;
                Label(d, T("Switches"), 97);
                for (int i = 0; i < 8; i++)
                {
                    double x = x0 + i * (sw + 6);
                    Part($"Toggle{i + 1}Up", new Rect(x, 58, sw, 36), $"{i + 1}▲", false);
                    Part($"Toggle{i + 1}Down", new Rect(x, 97, sw, 36), $"{i + 1}▼", false);
                }
                Label(d, T("Knobs"), 208);
                for (int i = 0; i < 8; i++)
                {
                    double x = x0 + i * (sw + 6);
                    Part($"Knob{i + 1}Right", new Rect(x, 152, sw, 34), "▶", true);
                    Part($"Knob{i + 1}Press", new Rect(x, 189, sw, 38), (i + 1).ToString(CultureInfo.InvariantCulture), false);
                    Part($"Knob{i + 1}Left", new Rect(x, 230, sw, 34), "◀", true);
                }
            }
            else
            {
                const double x0 = 10, width = W - 20;
                double sw = (width - 7 * 6) / 8;
                for (int i = 0; i < 8; i++)
                {
                    double x = x0 + i * (sw + 6);
                    if (page == 1)
                    {
                        Part($"Toggle{i + 1}Up", new Rect(x, 52, sw, 100), $"{i + 1}▲", false, SwitchInv(i));
                        Part($"Toggle{i + 1}Down", new Rect(x, 156, sw, 100), $"{i + 1}▼", false, SwitchInv(i));
                    }
                    else
                    {
                        Part($"Knob{i + 1}Right", new Rect(x, 52, sw, 64), "▶", true, KnobInv(i));
                        Part($"Knob{i + 1}Press", new Rect(x, 120, sw, 68), (i + 1).ToString(CultureInfo.InvariantCulture), false, KnobInv(i));
                        Part($"Knob{i + 1}Left", new Rect(x, 192, sw, 64), "◀", true, KnobInv(i));
                    }
                }
                Hint(page == 1 ? T("Move a switch, then press knob 8 to invert it") : T("Turn a knob, then press knob 8 to invert it"));
            }
            Strip(d, names, index, lit, lit ? null : zones);
        });
        return new TouchPicture(Draw(false), Draw(true), zones);
    }

    /// <summary>A page's name at its top left, over a line (a red mark under the name; 4.33.0b, centred before).</summary>
    private static void Header(DrawingContext d, string name)
    {
        string head = name.Trim().ToUpperInvariant();
        while (head.Length > 1 && SpacedWidth(head, 12, 1.6) > W - 24) head = head[..^1];
        Spaced(d, head, 14, HeaderH / 2 - 1, 12, White, 1.6, centre: false);
        d.DrawRectangle(Brush(Navy), null, new Rect(0, HeaderH - 1, W, 1));
        d.DrawRoundedRectangle(Brush(Acc), null, new Rect(14, HeaderH - 5, 44, 4), 2, 2);
    }

    /// <summary>The strip along the bottom: the 4 push buttons under the screen, each lit (red) while it's held; the
    /// page showing marked (navy, white).</summary>
    private static void Strip(DrawingContext d, List<string> names, int current, bool lit, List<(char, string, Rect)>? zones)
    {
        const double gap = 8;
        double w = (W - gap * 5) / 4;
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(gap + i * (w + gap), StripY, w, StripH);
            zones?.Add(('l', $"Button{i + 1}", r));
            bool here = i == current;
            d.DrawRoundedRectangle(Brush(lit ? Acc : here ? Navy : Tile), new Pen(Brush(lit ? Acc : here ? Sec : Navy), 1.2), Inset(r, 0.6), 7, 7);
            string name = names[i];
            double size = 13;
            while (size > 8 && Text(name, size, Black, White).WidthIncludingTrailingWhitespace > r.Width - 10) size--;
            Centred(d, Text(name, size, Black, lit || here ? White : Sec), r.X + r.Width / 2, r.Y + r.Height / 2);
        }
    }

    private static void Label(DrawingContext d, string s, double y) => Spaced(d, s.ToUpperInvariant(), 16, y, 9, Grey, 1.2, centre: false);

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
