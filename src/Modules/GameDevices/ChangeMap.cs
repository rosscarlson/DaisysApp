using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DaisysApp.Shell;

namespace DaisysApp.Applets.GameDevices;

/// <summary>
/// What changed, as a picture: what's plugged in now on the left, the profile on the right, each by joystick
/// number, a line from each device to its place there. Grey: where it belongs; red, with an arrow to green: it moved (in
/// DirectInput's order: its place there is beside its name, as the number can be the same); amber: it's only on one side.
/// </summary>
internal sealed class ChangeMap : Grid
{
    private const double RowH = 28, Gap = 4, LinesW = 130;

    public ChangeMap(List<DevicesHub.Row> now, List<DevicesHub.Row> profile, string name)
    {
        MaxWidth = 900;
        HorizontalAlignment = HorizontalAlignment.Left;
        Margin = new Thickness(0, 10, 0, 0);
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 385 });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LinesW) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 385 });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Put(Ui.Header(T("Now"), new Thickness(0, 0, 0, 6)), 0, 0);
        Put(Ui.Header(name, new Thickness(0, 0, 0, 6)), 0, 2);

        var left = new StackPanel();
        var right = new StackPanel();
        var lines = new Canvas { Width = LinesW, IsHitTestVisible = false };
        foreach (var r in now) left.Children.Add(Line(r, r.Moved || r.Renumbered ? "DangerBrush" : null, r.Other ? F("Not in {0}", name) : Place(r)));
        foreach (var r in profile) right.Children.Add(Line(r, r.Moved || r.Renumbered ? "SuccessBrush" : null, r.Other ? T("Not plugged in") : Place(r)));
        // (the ones that moved last, over the rest)
        foreach (var (r, i) in now.Select((r, i) => (r, i)).OrderBy(x => x.r.Moved || x.r.Renumbered))
        {
            int j = profile.FindIndex(p => p.Key == r.Key);
            if (j >= 0) Connect(lines, Middle(i), Middle(j), r.Moved || r.Renumbered);
        }
        Put(left, 1, 0);
        Put(lines, 1, 1);
        Put(right, 1, 2);
    }

    /// <summary>Its place in DirectInput's order, if that's what changed.</summary>
    private static string Place(DevicesHub.Row r) => r.Moved ? F("DirectInput {0}", r.Position) : "";

    private static double Middle(int row) => row * (RowH + Gap) + RowH / 2;

    private void Put(UIElement e, int row, int column)
    {
        SetRow(e, row);
        SetColumn(e, column);
        Children.Add(e);
    }

    /// <summary>A device: its number, its name and, if it's only on this side or moved, that.</summary>
    private static Border Line(DevicesHub.Row r, string? brush, string note)
    {
        var number = new TextBlock { Text = DevicesHub.Show(r.Number), FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var chip = new Border { Width = 26, CornerRadius = new CornerRadius(4, 0, 0, 4), Margin = new Thickness(0, 0, 9, 0), Child = number, ToolTip = T("Joystick number") };
        chip.SetResourceReference(Border.BackgroundProperty, r.Renumbered && brush != null ? brush : "CardBorderBrush");
        if (r.Renumbered) number.Foreground = brush == "SuccessBrush" ? Brushes.Black : Brushes.White;
        var row = new DockPanel();
        DockPanel.SetDock(chip, Dock.Left);
        row.Children.Add(chip);
        if (note.Length > 0)
        {
            var why = new TextBlock { Text = note, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
            if (r.Other) why.Foreground = Ui.Brush(TitleBadges.Amber);
            else why.SetResourceReference(TextBlock.ForegroundProperty, brush == "SuccessBrush" ? brush : "ErrorTextBrush");
            DockPanel.SetDock(why, Dock.Right);
            row.Children.Add(why);
        }
        row.Children.Add(new TextBlock { Text = r.Name, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            FontWeight = brush != null ? FontWeights.SemiBold : FontWeights.Normal });
        var frame = new Border { Height = RowH, Margin = new Thickness(0, 0, 0, Gap), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(brush != null || r.Other ? 1.5 : 1), Child = row };
        frame.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
        if (r.Other) frame.BorderBrush = Ui.Brush(TitleBadges.Amber);
        else frame.SetResourceReference(Border.BorderBrushProperty, brush ?? "CardBorderBrush");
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
