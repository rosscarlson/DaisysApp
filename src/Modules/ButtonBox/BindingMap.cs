using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using DaisysApp.Shared.Widgets;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>(4.34.0t) What an input does, in words, for the face and the binding map: its Description when it has one,
/// else the other module's shortcut it's linked to, else what it sends ("J1 B5", a key); "—" for nothing.</summary>
internal static class Binding
{
    public static string Short(J2KAction a, BoxProfile? p = null) =>
        a.Kind == ActionKind.Joystick ? F("J{0} B{1}", a.Joystick ?? 1, a.JoyButton)
        // (4.35.1q) a Show screen binding: the screen's name
        : p != null && p.ScreenOf(a) is var s and >= 0 ? "▣ " + p.ScreenName(s)
        : BoxEngine.Describe(a, p);

    public static string Text(BoxProfile p, BoxInput i)
    {
        // (4.34.0w) linked to another module's shortcut: that's what it does, in the words set for it
        if (p.LinkedName(i.Id) is { } linked) return "⇢ " + linked;
        bool has = p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty;
        if (has && !string.IsNullOrWhiteSpace(a!.Description)) return a.Description.Trim();
        return has ? Short(a!, p) : "—";
    }

    /// <summary>(4.34.0v) For the binding map: only its Description (or a linked shortcut's name), else "—".</summary>
    public static string Display(BoxProfile p, BoxInput i)
    {
        if (p.LinkedName(i.Id) is { } linked) return linked;
        if (p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty && !string.IsNullOrWhiteSpace(a.Description)) return a.Description.Trim();
        // (4.35.1q) a Show screen binding: the screen's name
        if (p.ScreenOf(a) is var s and >= 0) return p.ScreenName(s);
        return "—";
    }

    /// <summary>The arrow before an input's line: ↑ ↓ for a switch, ↺ ↻ ● for a knob.</summary>
    public static string Prefix(BoxControl c, BoxInput i) =>
        i.Part switch { "Up" => "↑ ", "Down" => "↓ ", "Left" => "↺ ", "Right" => "↻ ", _ => c.Kind == ControlKind.Knob ? "● " : "" };
}

/// <summary>(4.34.0t) Where the binding map widget is (Core's <see cref="IWidgetPlace"/>, kept in ButtonBox.json).</summary>
public sealed class BindingMapPlace : IWidgetPlace
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Opacity { get; set; } = 0.9;
    public bool Topmost { get; set; } = true;
    public bool ClickThrough { get; set; } = true;
}

/// <summary>
/// (4.34.0t) The binding map: a Core <see cref="Widget"/> (placed, sized, made see-through or click-through, deleted as
/// every widget is) laid out like the box's switches and knobs (two rows of four switches, two rows of four knobs; not
/// the push buttons, not the round knob), each with the user's name for it (if any) and what each part does (<see cref="Binding.Text"/>) in
/// the profile in use, lit while it's used. Follows the profile in use and its changes by itself; scales with its size.
/// </summary>
internal sealed class BindingMapWidget : Widget
{
    // (4.34.0z) narrower, no title, no "Switch 1": the same map, less wide for its height
    private const double CellW = 116, CellH = 78;

    private readonly BoxEngine engine;
    private readonly Func<BoxProfile?> profile;
    private readonly UniformGrid grid = new() { Columns = BoxLayout.Columns, Rows = 4 };
    private readonly Dictionary<string, TextBlock> lines = new();
    private readonly Dictionary<string, (Border Box, BoxControl Control)> boxes = new();
    private string shownKey = "";
    private int ticks;

    public BindingMapWidget(BindingMapPlace place, BoxEngine engine, Func<BoxProfile?> profile, Action save, Action delete)
        : base(place, save, delete, firstSize: new Size(CellW * 4 + 24, CellH * 4 + 24))
    {
        this.engine = engine;
        this.profile = profile;
        Title = T("ButtonBox binding map");
        grid.Width = CellW * BoxLayout.Columns;
        var body = new Viewbox { Child = grid, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
        Body = body;
        Rebuild();
        // (Core's timer: ticks only while the widget shows) what's used lit; the bindings looked at twice a second
        Ui.Every(body, 50, Tick);
    }

    private static IEnumerable<BoxControl> Controls => BoxLayout.Controls.Where(c => c.Kind != ControlKind.Button);

    /// <summary>What it shows now (the profile, the names, every input's words), to rebuild only on a change.</summary>
    private string Key(BoxProfile? p) => p == null ? "" :
        p.Name + "\n" + string.Join("\n", Controls.Select(c => p.NameOf(c) + "|" + string.Join("|", c.Inputs.Select(i => Binding.Display(p, i)))));

    private void Rebuild()
    {
        var p = profile();
        shownKey = Key(p);
        grid.Children.Clear();
        lines.Clear();
        boxes.Clear();
        if (p == null) return;
        foreach (var c in Controls)
        {
            var cell = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            // (4.34.0z) the user's name for it only (not its own "Switch 1")
            string shown = p.NameOf(c);
            if (shown != c.Name)
            {
                // (4.34.0ze) bigger text, lines close together: less room around it in the same box
                var name = new TextBlock { Text = shown, FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight, LineHeight = 17 };
                name.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
                cell.Children.Add(Fit(name));
            }
            foreach (var i in c.Inputs)
            {
                // (4.34.0v) only its Description, centred, no arrows; "—" without one
                string what = Binding.Display(p, i);
                var t = new TextBlock { Text = what, FontSize = 14.5, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight, LineHeight = 16.5,
                    Tag = what == "—" ? "TextSecondaryBrush" : "TextBrush" };
                Light(t, false);
                lines[i.Id] = t;
                cell.Children.Add(Fit(t));
            }
            var box = new Border { Child = cell, Padding = new Thickness(2, 1, 2, 1), Margin = new Thickness(1), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Height = CellH - 2 };
            box.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
            boxes[c.Id] = (box, c);
            grid.Children.Add(box);
        }
    }

    /// <summary>(4.34.0ze) A line made smaller to fit its box when it's long (never larger).</summary>
    private static Viewbox Fit(TextBlock t) => new() { Child = t, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxWidth = CellW - 8 };

    private void Tick()
    {
        if (++ticks % 10 == 0 && Key(profile()) != shownKey) Rebuild();
        foreach (var (id, t) in lines) Light(t, engine.IsLit(id));
        foreach (var (box, c) in boxes.Values)
            box.SetResourceReference(Border.BorderBrushProperty, c.Inputs.Any(i => engine.IsLit(i.Id)) ? "AccentBrush" : "CardBorderBrush");
    }

    private static void Light(TextBlock t, bool on)
    {
        if (t.Tag is not string rest) return;
        t.FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
        t.SetResourceReference(TextBlock.ForegroundProperty, on ? "AccentBrush" : rest);
    }
}
