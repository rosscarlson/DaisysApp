using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DaisysApp.Shared;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.1c) The right side of the Status Overlay card: every text the overlay has shown (<see cref="StatusTexts"/>),
/// scrolled. A click edits one in place: Enter (or a click elsewhere) keeps it, Esc doesn't, empty or the red button puts
/// the app's own back. An edited one shows the app's after it, in brackets.
/// </summary>
internal sealed class StatusTextsView : DockPanel
{
    private const string Reset = "\uE72C";
    private readonly StackPanel rows = new();
    private bool editing, stale;

    public StatusTextsView()
    {
        var title = new TextBlock { Text = T("Shown Texts"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6), ToolTip = T("What the overlay has shown; click one to edit it") };
        SetDock(title, Dock.Top);
        Children.Add(title);
        var frame = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(2),
            Child = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
        frame.SetResourceReference(Border.BorderBrushProperty, "ControlBorderStrongBrush");
        Children.Add(frame);
        Loaded += (_, _) => { StatusTexts.Changed -= Fill; StatusTexts.Changed += Fill; editing = false; Fill(); };
        Unloaded += (_, _) => StatusTexts.Changed -= Fill;
    }

    private void Fill()
    {
        // (a text shown while one is edited: listed when that's done)
        if (editing) { stale = true; return; }
        stale = false;
        rows.Children.Clear();
        foreach (var (text, inner) in StatusTexts.Shown()) rows.Children.Add(Row(text, inner));
    }

    private FrameworkElement Row(StatusText t, bool inner)
    {
        string shown = t.Text ?? t.Name;
        var label = new TextBlock { Text = shown, TextTrimming = TextTrimming.CharacterEllipsis };
        if (t.Text != null)
        {
            var was = new System.Windows.Documents.Run($"  ({t.Name})");
            was.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "TextSecondaryBrush");
            label.Inlines.Add(was);
        }
        var pick = new Button { Content = label, Template = Ui.FlatRow, Padding = new Thickness(6, 3, 6, 3), Cursor = Cursors.Hand, Background = Brushes.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = T("Click to edit") };
        AutomationProperties.SetName(pick, t.Under == null ? shown : $"{t.Under}: {shown}");

        var edit = new TextBox { Text = shown };
        AutomationProperties.SetName(edit, F("Text for {0}", t.Name));
        // (it doesn't take the focus, so the box stays open until it's clicked)
        var reset = Ui.IconButton(Reset, "", F("Back to {0}", t.Name));
        reset.SetResourceReference(StyleProperty, "DangerButton");
        reset.Focusable = false;
        reset.Padding = new Thickness(7, 3, 7, 3);
        reset.Margin = new Thickness(4, 0, 0, 0);
        reset.Visibility = t.Text != null ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(reset, F("Back to {0}", t.Name));
        var editRow = new DockPanel { Visibility = Visibility.Collapsed };
        SetDock(reset, Dock.Right);
        editRow.Children.Add(reset);
        editRow.Children.Add(edit);

        void Finish(string? text, bool keep)
        {
            if (!editing || editRow.Visibility != Visibility.Visible) return;
            editing = false;
            pick.Visibility = Visibility.Visible;
            editRow.Visibility = Visibility.Collapsed;
            if (keep && text?.Trim() != shown) StatusTexts.Edit(t, text); // (fills the list again)
            else if (stale) Fill();
        }
        pick.Click += (_, _) =>
        {
            editing = true;
            pick.Visibility = Visibility.Collapsed;
            editRow.Visibility = Visibility.Visible;
            edit.Text = shown;
            edit.Focus();
            edit.SelectAll();
        };
        edit.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Enter or Key.Escape)) return;
            e.Handled = true;
            Finish(edit.Text, e.Key == Key.Enter);
        };
        edit.LostKeyboardFocus += (_, _) => Finish(edit.Text, true);
        reset.Click += (_, _) => Finish(null, true);
        return new Grid { Margin = new Thickness(inner ? 16 : 0, 0, 0, 0), Children = { pick, editRow } };
    }
}
