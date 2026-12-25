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
/// knobs), each with its name in the profile (its own name, dimmer, until it's given one): what's where, at a glance.
/// Made for a 2 × 2 page with Show Name off, so it has the whole screen.</summary>
internal sealed class BindingsWidget : LiveWidget
{
    public override int Fps(LiveData data) => 2;

    public override object? Key(LiveData data) => string.Join("\n", data.Names.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value));

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        Card(d, r);
        var rows = new[] { ControlKind.Toggle, ControlKind.Toggle, ControlKind.Knob, ControlKind.Knob };
        double pad = Math.Max(4, r.Height * 0.02), rowH = (r.Height - pad * 2) / 4, colW = (r.Width - pad * 2) / 4;
        for (int row = 0; row < 4; row++)
        {
            var kind = rows[row];
            int first = row % 2 * 4 + 1;
            // (between the switches and the knobs: a line)
            if (row == 2) d.DrawRectangle(B(Dim), null, new Rect(r.X + pad * 2, r.Y + pad + rowH * 2 - 0.5, r.Width - pad * 4, 1));
            for (int col = 0; col < 4; col++)
            {
                int number = first + col;
                var c = BoxLayout.Controls.First(x => x.Kind == kind && x.Number == number);
                bool named = data.Names.TryGetValue(c.Id, out var name) && !string.IsNullOrWhiteSpace(name);
                var cell = new Rect(r.X + pad + col * colW, r.Y + pad + row * rowH, colW, rowH);
                double icon = Math.Clamp(rowH * 0.28, 8, 26), cx = cell.X + cell.Width / 2, cy = cell.Y + rowH * 0.08 + icon / 2;
                if (kind == ControlKind.Knob)
                {
                    d.DrawEllipse(null, P(named ? Cyan : Grey, 2), new Point(cx, cy), icon / 2, icon / 2);
                    d.DrawLine(P(named ? Cyan : Grey, 2), new Point(cx, cy), new Point(cx, cy - icon / 2 + 2));
                }
                else
                {
                    d.DrawRoundedRectangle(null, P(named ? Cyan : Grey, 2), new Rect(cx - icon * 0.3, cy - icon / 2, icon * 0.6, icon), icon * 0.3, icon * 0.3);
                    d.DrawEllipse(B(named ? Cyan : Grey), null, new Point(cx, cy - icon * 0.2), icon * 0.15, icon * 0.15);
                }
                // the name under it: as big as fits the cell, on up to two lines
                string text = named ? name!.Trim() : c.Name;
                double top = cy + icon / 2 + rowH * 0.06, room = cell.Bottom - top - 2, width = cell.Width - 6;
                double size = Math.Clamp(rowH * 0.24, 8, 22);
                FormattedText t;
                while (true)
                {
                    t = Text(text, size, named ? Bold : Semi, named ? White : Grey);
                    t.MaxTextWidth = width;
                    t.TextAlignment = TextAlignment.Center;
                    t.MaxLineCount = 2;
                    t.Trimming = TextTrimming.CharacterEllipsis;
                    if ((t.Height <= room && t.Width <= width + 0.5) || size <= 8) break;
                    size -= 1;
                }
                d.DrawText(t, new Point(cell.X + 3, top));
            }
        }
    }
}
