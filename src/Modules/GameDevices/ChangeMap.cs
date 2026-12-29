using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DaisysApp.Shell;

namespace DaisysApp.Applets.GameDevices;

/// <summary>
/// One of Windows' two numberings as a picture: what's plugged in now on the left, a profile on the right, each side sorted
/// by its own numbers, a line from each device to its place there. Grey: right as it is; red, with an arrow to green:
/// wrong; amber: it's only on one side.
/// </summary>
internal sealed class ChangeMap : Grid
{
    private const double RowH = 28, Gap = 4, LinesW = 100, ListW = 225;

    public ChangeMap(string title, string tip, DevicesHub.Sides sides, string name)
    {
        var (now, profile) = sides;
        HorizontalAlignment = HorizontalAlignment.Left;
        Margin = new Thickness(0, 12, 40, 0);
        foreach (double w in new[] { ListW, LinesW, ListW }) ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
        for (int i = 0; i < 3; i++) RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var head = Title(title, tip, sides.Same);
        SetColumnSpan(head, 3);
        Put(head, 0, 0);
        TextBlock Side(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6), TextTrimming = TextTrimming.CharacterEllipsis };
        Put(Side(T("Now")), 1, 0);
        Put(Side(name), 1, 2);

        var left = new StackPanel();
        var right = new StackPanel();
        var lines = new Canvas { Width = LinesW, IsHitTestVisible = false };
        foreach (var r in now) left.Children.Add(Line(r, r.Wrong ? "DangerBrush" : null, r.Other ? F("Not in {0}", name) : ""));
        foreach (var r in profile) right.Children.Add(Line(r, r.Wrong ? "SuccessBrush" : null, r.Other ? T("Not plugged in") : ""));
        // (the ones that moved last, over the rest)
        foreach (var (r, i) in now.Select((r, i) => (r, i)).OrderBy(x => x.r.Wrong))
        {
            int j = profile.FindIndex(p => p.Key == r.Key);
            if (j >= 0) Connect(lines, Middle(i), Middle(j), r.Wrong);
        }
        Put(left, 2, 0);
        Put(lines, 2, 1);
        Put(right, 2, 2);
    }

    /// <summary>The numbering's name, and a green tick when it's all as the profile has it (on its own, that's all that's shown).</summary>
    public static StackPanel Title(string title, string tip, bool same)
    {
        var text = Ui.Header(title, new Thickness(0));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8), ToolTip = tip, Background = Brushes.Transparent, Children = { text } };
        if (!same) return row;
        var tick = Ui.Icon("\ue73e", 13);
        tick.Margin = new Thickness(8, 0, 5, 0);
        tick.VerticalAlignment = VerticalAlignment.Center;
        tick.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
        var all = Ui.Secondary(T("All in place"));
        all.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(tick);
        row.Children.Add(all);
        return row;
    }

    private static double Middle(int row) => row * (RowH + Gap) + RowH / 2;

    private void Put(UIElement e, int row, int column)
    {
        SetRow(e, row);
        SetColumn(e, column);
        Children.Add(e);
    }

    /// <summary>A device: its number, its name and, if it's only on this side, that.</summary>
    private static Border Line(DevicesHub.Row r, string? brush, string note)
    {
        var number = new TextBlock { Text = DevicesHub.Show(r.Number), FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var chip = new Border { Width = 26, CornerRadius = new CornerRadius(4, 0, 0, 4), Margin = new Thickness(0, 0, 9, 0), Child = number };
        chip.SetResourceReference(Border.BackgroundProperty, r.Wrong && brush != null ? brush : "CardBorderBrush");
        if (r.Wrong) number.Foreground = brush == "SuccessBrush" ? Brushes.Black : Brushes.White;
        var row = new DockPanel();
        DockPanel.SetDock(chip, Dock.Left);
        row.Children.Add(chip);
        if (note.Length > 0)
        {
            var why = new TextBlock { Text = note, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
            why.Foreground = Ui.Brush(TitleBadges.Amber);
            DockPanel.SetDock(why, Dock.Right);
            row.Children.Add(why);
        }
        row.Children.Add(new TextBlock { Text = r.Name, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            FontWeight = brush != null ? FontWeights.SemiBold : FontWeights.Normal });
        var frame = new Border { Height = RowH, Margin = new Thickness(0, 0, 0, Gap), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(brush != null || r.Other ? 1.5 : 1), Child = row };
        frame.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
        if (r.Other) frame.BorderBrush = Ui.Brush(TitleBadges.Amber);
        else frame.SetResourceReference(Border.BorderBrushProperty, brush ?? "CardBorderBrush");
        frame.ToolTip = r.Name;
        AutomationProperties.SetName(frame, r.Name);
        return frame;
    }

    /// <summary>A curve from a place on the left to one on the right.</summary>
    private static void Connect(Canvas on, double from, double to, bool moved)
    {
        const double x0 = 4;
        double x1 = LinesW - (moved ? 11 : 4), mid = LinesW / 2;
        var figure = new PathFigure(new Point(x0, from), new[] { new BezierSegment(new Point(mid, from), new Point(mid, to), new Point(x1, to), true) }, false);
        var line = new Path { Data = new PathGeometry(new[] { figure }), StrokeThickness = moved ? 2.5 : 1.5, Opacity = moved ? 1 : 0.6 };
        line.SetResourceReference(Shape.StrokeProperty, moved ? "SuccessBrush" : "ControlBorderStrongBrush");
        on.Children.Add(line);
        if (!moved) return;
        var head = new Polygon { Points = new PointCollection { new(LinesW - 2, to), new(LinesW - 13, to - 6), new(LinesW - 13, to + 6) } };
        head.SetResourceReference(Shape.FillProperty, "SuccessBrush");
        on.Children.Add(head);
    }
}
