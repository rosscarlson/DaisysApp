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
    public static string Short(J2KAction a) => a.Kind == ActionKind.Joystick ? F("J{0} B{1}", a.Joystick ?? 1, a.JoyButton) : BoxEngine.Describe(a);

    public static string Text(BoxProfile p, BoxInput i)
    {
        // (4.34.0w) linked to another module's shortcut: that's what it does, in the words set for it
        if (p.LinkedName(i.Id) is { } linked) return "⇢ " + linked;
        bool has = p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty;
        if (has && !string.IsNullOrWhiteSpace(a!.Description)) return a.Description.Trim();
        return has ? Short(a!) : "—";
    }

    /// <summary>(4.34.0v) For the binding map: only its Description (or a linked shortcut's name), else "—".</summary>
    public static string Display(BoxProfile p, BoxInput i)
    {
        if (p.LinkedName(i.Id) is { } linked) return linked;
        if (p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty && !string.IsNullOrWhiteSpace(a.Description)) return a.Description.Trim();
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
/// the push buttons, not the round knob), each with its name and what each part does (<see cref="Binding.Text"/>) in
/// the profile in use, lit while it's used. Follows the profile in use and its changes by itself; scales with its size.
/// </summary>
internal sealed class BindingMapWidget : Widget
{
    private const double CellW = 150, CellH = 92;

    private readonly BoxEngine engine;
    private readonly Func<BoxProfile?> profile;
    private readonly TextBlock title = new() { FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 6) };
    private readonly UniformGrid grid = new() { Columns = BoxLayout.Columns, Rows = 4 };
    private readonly Dictionary<string, TextBlock> lines = new();
    private readonly Dictionary<string, (Border Box, BoxControl Control)> boxes = new();
    private string shownKey = "";
    private int ticks;

    public BindingMapWidget(BindingMapPlace place, BoxEngine engine, Func<BoxProfile?> profile, Action save, Action delete)
        : base(place, save, delete, firstSize: new Size(CellW * 4 + 40, CellH * 4 + 60))
    {
        this.engine = engine;
        this.profile = profile;
        Title = T("ButtonBox binding map");
        var panel = new DockPanel { Width = CellW * BoxLayout.Columns, LastChildFill = true };
        DockPanel.SetDock(title, Dock.Top);
        panel.Children.Add(title);
        panel.Children.Add(grid);
        var body = new Viewbox { Child = panel, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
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
        title.Text = p?.Name ?? "";
        if (p == null) return;
        foreach (var c in Controls)
        {
            var cell = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            string shown = p.NameOf(c);
            var name = new TextBlock { Text = shown, FontSize = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 2) };
            name.SetResourceReference(TextBlock.ForegroundProperty, shown == c.Name ? "TextSecondaryBrush" : "AccentBrush");
            cell.Children.Add(name);
            foreach (var i in c.Inputs)
            {
                // (4.34.0v) only its Description, centred, no arrows; "—" without one
                string what = Binding.Display(p, i);
                var t = new TextBlock { Text = what, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center,
                    Tag = what == "—" ? "TextSecondaryBrush" : "TextBrush" };
                Light(t, false);
                lines[i.Id] = t;
                cell.Children.Add(t);
            }
            var box = new Border { Child = cell, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(2), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Height = CellH - 4 };
            box.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
            boxes[c.Id] = (box, c);
            grid.Children.Add(box);
        }
    }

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
