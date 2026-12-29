using System.Windows;
using System.Windows.Media;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>(4.33.0b) The screen's brightness (the box's backlight, as DA last set it): the figure, a bar, and what
/// changes it (the System profile's Tools page: knob 1 by default). Drawn only when it changes.</summary>
internal sealed class BrightnessWidget(bool knob = false) : LiveWidget
{
    public override int Fps(LiveData data) => 4;

    public override object? Key(LiveData data) => Read(data);

    /// <summary>(4.33.0f) The screen's, or the round knob's (<c>knob</c>).</summary>
    private (int Brightness, bool ScreenOff, string? BrightnessBy) Read(LiveData data) =>
        knob ? (data.KnobBrightness, data.KnobScreenOff, data.KnobBrightnessBy) : (data.Brightness, data.ScreenOff, data.BrightnessBy);

    public override void Draw(DrawingContext d, Rect r, LiveData all)
    {
        var data = Read(all);
        double top = Titled(d, r, knob ? T("Knob") : T("Brightness"));
        double u = Unit(r);
        string figure = data.ScreenOff ? T("Off") : $"{data.Brightness}%";
        double size = Fit(figure, Math.Clamp(u * 0.34, 16, 90), Black, r.Width - u * 0.2);
        double barH = Math.Clamp(u * 0.09, 6, 18);
        double by = data.BrightnessBy != null && r.Height > 90 ? Math.Clamp(u * 0.075, 9, 15) : 0;
        double barY = r.Bottom - u * 0.1 - barH - (by > 0 ? by * 1.8 : 0);
        Centred(d, figure, r.X + r.Width / 2, top + (barY - top) / 2, size, Black, data.ScreenOff ? Grey : White);
        Bar(d, new Rect(r.X + u * 0.1, barY, r.Width - u * 0.2, barH), data.ScreenOff ? 0 : data.Brightness / 100.0, Cyan);
        if (by > 0) Put(d, data.BrightnessBy!, r.X + r.Width / 2, barY + barH + by * 0.5, by, Semi, Grey, 1, r.Width - u * 0.2);
    }
}

/// <summary>(4.33.0b) The header across a widget page: its name at the top left, and what's being pressed (the binding's
/// Description, for 2 s) on the right; a line under it, a red mark under the name.</summary>
internal sealed class HeaderWidget : LiveWidget
{
    public override int Fps(LiveData data) => 10;

    public override object? Key(LiveData data) => (data.PageName, data.Saying);

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        const double size = 12, spacing = 1.6, left = 14;
        double x = left, cy = r.Height / 2 - 1;
        string name = data.PageName.Trim().ToUpperInvariant();
        foreach (var ch in name)
        {
            var t = Text(ch.ToString(), size, Bold, White);
            if (x + t.WidthIncludingTrailingWhitespace > r.Width * 0.5) break;
            d.DrawText(t, new Point(x, cy - t.Height / 2));
            x += t.WidthIncludingTrailingWhitespace + spacing;
        }
        if (data.Saying is { Length: > 0 } say)
        {
            var t = Text(say, 14, Bold, Cyan);
            double room = r.Width - Math.Max(x, r.Width * 0.3) - 24;
            Put(d, say, r.Right - 10, cy - t.Height / 2, 14, Bold, Cyan, 2, room);
        }
        d.DrawRectangle(B(Navy), null, new Rect(0, r.Height - 1, r.Width, 1));
        d.DrawRoundedRectangle(B(Red), null, new Rect(left, r.Height - 5, 44, 4), 2, 2);
    }
}

/// <summary>(4.33.0g) The box's switches and knobs as they sit on the face (two rows of four switches, two rows of four
/// knobs). Since 4.34.0zd drawn as the desktop binding map: the user's name for each (if any) and what each part does,
/// lit live as it's used. Made for a 2 × 2 page with Show Name off, so it has the whole screen.</summary>
internal sealed class BindingsWidget : LiveWidget
{
    // (4.34.0zd) as the desktop binding map: each switch and knob a box with the user's name for it (if any) and what
    // each part does (its Description, or a linked shortcut's words; "—"), lit while it's used
    private static readonly BoxControl[] Controls = BoxLayout.Controls.Where(c => c.Kind != ControlKind.Button)
        .OrderBy(c => c.Kind == ControlKind.Toggle ? 0 : 1).ThenBy(c => c.Number).ToArray();
    private static readonly string[] Parts = Controls.SelectMany(c => c.Inputs).Select(i => i.Id).ToArray();

    public override int Fps(LiveData data) => 30;

    public override object? Key(LiveData data)
    {
        var lit = new System.Text.StringBuilder(Parts.Length);
        foreach (var id in Parts) lit.Append(data.IsLit(id) ? '1' : '0');
        return lit + "\n" + string.Join("\n", data.Names.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value));
    }

    private static string Words(LiveData data, string inputId) =>
        data.Names.TryGetValue(TouchSync.DisplayKey + inputId, out var w) && !string.IsNullOrWhiteSpace(w) ? w : "—";

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        Card(d, r);
        // (4.34.0ze) little room around the text: one size for every line, as big as the most lines in a box fit
        double pad = 2, gap = 2;
        double colW = (r.Width - pad * 2) / 4, rowH = (r.Height - pad * 2) / 4;
        int most = Controls.Max(c => c.Inputs.Length + (data.Names.TryGetValue(c.Id, out var n) && !string.IsNullOrWhiteSpace(n) ? 1 : 0));
        // (4.34.0zg: 80% of that, between 4.34.0zd's and 4.34.0ze's)
        double size = Math.Clamp((rowH - gap - 4) / most / 1.12 * 0.8, 7, 24);
        double lineH = size * 1.2;
        for (int k = 0; k < Controls.Length && k < 16; k++)
        {
            var c = Controls[k];
            var box = new Rect(r.X + pad + k % 4 * colW + gap / 2, r.Y + pad + k / 4 * rowH + gap / 2, colW - gap, rowH - gap);
            bool any = c.Inputs.Any(i => data.IsLit(i.Id));
            d.DrawRoundedRectangle(null, P(any ? Cyan : Dim, any ? 2 : 1), box, Math.Min(8, box.Height * 0.08), Math.Min(8, box.Height * 0.08));
            var lines = new List<(string Text, Typeface Face, Color Colour)>();
            if (data.Names.TryGetValue(c.Id, out var name) && !string.IsNullOrWhiteSpace(name)) lines.Add((name.Trim(), Bold, Cyan));
            foreach (var i in c.Inputs)
            {
                string w = Words(data, i.Id);
                bool on = data.IsLit(i.Id);
                lines.Add((w, on ? Bold : Semi, on ? Cyan : w == "—" ? Grey : White));
            }
            double y = box.Y + (box.Height - lines.Count * lineH) / 2;
            foreach (var (text, face, colour) in lines)
            {
                // a long line a little smaller to fit (to 70%), only then cut short with …
                double sz = size, room = box.Width - 4;
                while (sz > size * 0.7 && Text(text, sz, face, colour).WidthIncludingTrailingWhitespace > room) sz -= 0.5;
                var t = Text(text, sz, face, colour);
                t.MaxTextWidth = Math.Max(1, room);
                t.MaxLineCount = 1;
                t.Trimming = TextTrimming.CharacterEllipsis;
                t.TextAlignment = TextAlignment.Center;
                d.DrawText(t, new Point(box.X + 2, y + (lineH - t.Height) / 2));
                y += lineH;
            }
        }
    }
}
