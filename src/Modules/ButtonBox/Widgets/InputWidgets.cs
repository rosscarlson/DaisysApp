using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static DaisysApp.Applets.ButtonBox.WDraw;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// (4.34.0p) The box's inputs, lit while they're used, to check the box by: every input (<see cref="Page.All"/>), the
/// switches or the knobs (these mark the ones the box reads the other way, its "flips"). The System profile's pages 2–4
/// were these as fixed pictures before; now they're widgets (2 × 2) that go on any page. A page showing one is for
/// checking: the box's inputs only light it (<see cref="TouchSync.Checking"/>), and on a Switches or Knobs widget
/// knob 8's press inverts the switch or knob used last. Drawn on a 480 × 232 plan (the old pages' place under their
/// header) scaled to fit.
/// </summary>
internal sealed class BoxInputsWidget(BoxInputsWidget.Page page) : LiveWidget
{
    public enum Page { All, Switches, Knobs }

    /// <summary>The widget ids that make a page a checking page.</summary>
    public static readonly string[] Ids = { "allinputs", "switches", "knobs" };

    private const double PlanW = 480, PlanH = 232;

    // what each part reads: lit, or not (from the engine), and the flips
    private static readonly string[] Parts = Enumerable.Range(1, 8)
        .SelectMany(i => new[] { $"Toggle{i}Up", $"Toggle{i}Down", $"Knob{i}Right", $"Knob{i}Press", $"Knob{i}Left" }).ToArray();

    public override int Fps(LiveData data) => 30;

    public override object? Key(LiveData data)
    {
        var lit = new System.Text.StringBuilder(Parts.Length);
        foreach (var id in Parts) lit.Append(data.IsLit(id) ? '1' : '0');
        return (lit.ToString(), data.FlipSwitches, data.FlipKnobs);
    }

    public override void Draw(DrawingContext d, Rect r, LiveData data)
    {
        double s = Math.Min(r.Width / PlanW, r.Height / PlanH);
        d.PushTransform(new TranslateTransform(r.X + (r.Width - PlanW * s) / 2, r.Y + (r.Height - PlanH * s) / 2));
        d.PushTransform(new ScaleTransform(s, s));

        void Part(string id, Rect p, string label, bool turn, bool inverted = false)
        {
            bool lit = data.IsLit(id);
            if (lit) Lit(d, p, turn ? Cyan : Red, 6, 0.3);
            else Panel(d, p, 6, inverted ? Cyan : Navy, inverted ? 2 : 1.2);
            double size = Math.Min(page == Page.All ? 16 : 22, p.Height * 0.5);
            var c = lit ? White : inverted ? Cyan : Grey;
            double cy = p.Y + p.Height / 2 - (inverted ? 6 : 0);
            Centred(d, label, p.X + p.Width / 2, cy, size, Black, c);
            if (inverted) Centred(d, T("INV"), p.X + p.Width / 2, cy + size * 0.5 + 8, 9, Bold, c);
        }
        void Label(string text, double y) => Put(d, text.ToUpperInvariant(), 16, y - 7, 10, Bold, Cyan);
        static string N(int i) => (i + 1).ToString(CultureInfo.InvariantCulture);

        if (page == Page.All)
        {
            const double x0 = 100, width = PlanW - x0 - 10;
            double sw = (width - 7 * 6) / 8;
            Label(T("Switches"), 53);
            Label(T("Knobs"), 164);
            for (int i = 0; i < 8; i++)
            {
                double x = x0 + i * (sw + 6);
                Part($"Toggle{i + 1}Up", new Rect(x, 14, sw, 36), $"{N(i)}▲", false);
                Part($"Toggle{i + 1}Down", new Rect(x, 53, sw, 36), $"{N(i)}▼", false);
                Part($"Knob{i + 1}Right", new Rect(x, 108, sw, 34), "▶", true);
                Part($"Knob{i + 1}Press", new Rect(x, 145, sw, 38), N(i), false);
                Part($"Knob{i + 1}Left", new Rect(x, 186, sw, 34), "◀", true);
            }
        }
        else
        {
            const double x0 = 10, width = PlanW - 20;
            double sw = (width - 7 * 6) / 8;
            for (int i = 0; i < 8; i++)
            {
                double x = x0 + i * (sw + 6);
                if (page == Page.Switches)
                {
                    bool inv = (data.FlipSwitches >> i & 1) != 0;
                    Part($"Toggle{i + 1}Up", new Rect(x, 8, sw, 100), $"{N(i)}▲", false, inv);
                    Part($"Toggle{i + 1}Down", new Rect(x, 112, sw, 100), $"{N(i)}▼", false, inv);
                }
                else
                {
                    bool inv = (data.FlipKnobs >> i & 1) != 0;
                    Part($"Knob{i + 1}Right", new Rect(x, 8, sw, 64), "▶", true, inv);
                    Part($"Knob{i + 1}Press", new Rect(x, 76, sw, 68), N(i), false, inv);
                    Part($"Knob{i + 1}Left", new Rect(x, 148, sw, 64), "◀", true, inv);
                }
            }
            string hint = page == Page.Switches ? T("Move a switch, then press knob 8 to invert it") : T("Turn a knob, then press knob 8 to invert it");
            Put(d, hint.ToUpperInvariant(), PlanW / 2, 219, 9, Bold, Grey, 1);
        }
        d.Pop();
        d.Pop();
    }
}
