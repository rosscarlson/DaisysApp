using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using DaisysApp.Controllers;
using DaisysApp.Shared.Widgets;

namespace DaisysApp.Applets.GameDevices;

/// <summary>
/// The tab: on top, a profile (the one that fits what's plugged in, or another picked) beside what's plugged in now
/// (<see cref="ChangeMap"/>), and the button that makes its order; on the left the profiles, and every device as a block that opens to its details, with its number and a green dot while it has input;
/// the one picked on the right, its picture, its axes and buttons, its Properties, and its axes' calibration under them (<see cref="CalibrationPanel"/>; clicking an axis picks it there).
/// </summary>
internal sealed class DevicesView : Grid
{
    private const string Chevron = "", ChevronUp = "", Warning = "", Check = "", Pencil = "", Gear = "", Controller = "", Reset = "", Restore = "\ue777", Cross = "\ue711", Add = "\ue710";

    private readonly DevicesHub hub;
    private readonly DevicesSettings settings;
    private readonly StackPanel blocks = new(), right = new(), alertBody = new(), profileRows = new(), orderCard = new() { Margin = new Thickness(0, 0, 0, 8) };
    private readonly Dictionary<string, int> pending = new();
    private readonly TextBlock orderNote = Ui.Note("");
    private readonly Button applyOrder, cancelOrder;
    private readonly CheckBox force = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
    private readonly Grid blocksHost;
    private readonly Border dropLine = new() { Height = 2, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private Device? pressed, dragged;
    private Point pressedAt;
    private bool applying;
    private readonly Border alertCard;
    private readonly TextBlock noneText = Ui.Note(T("No game controllers"), 4);
    /// <summary>What the last Restore said (null: nothing went wrong), and whether it's offered to close programs.</summary>
    private string? restoreNote;
    private bool restoring;
    private readonly CheckBox restoreForce = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
    /// <summary>A profile just saved, whose name is to be typed.</summary>
    private string? naming;
    private readonly DeviceArt art = new() { VerticalAlignment = VerticalAlignment.Top, Width = DeviceArt.W, Height = DeviceArt.H };
    private readonly ControllerState reading = new();
    private readonly List<(Device Device, Ellipse Dot)> dots = new();
    private readonly List<(int Axis, ProgressBar Bar, TextBlock Value, TextBlock Name, Button Row)> axisRows = new();
    private readonly CalibrationPanel calibration;
    private readonly List<Border> buttonCaps = new();
    private TextBlock? hatText;
    private bool[] capsDown = new bool[GameControllers.MaxButtons];

    private sealed record Block(Device Device, Border Frame);
    private readonly List<Block> shown = new();

    public DevicesView(DevicesHub hub)
    {
        this.hub = hub;
        settings = hub.Settings;
        Margin = new Thickness(16);
        calibration = new CalibrationPanel(CalibrationSettings.Load(), hub.Window);
        calibration.Changed += ShowAxisStates;
        calibration.Margin = new Thickness(0);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        ColumnDefinitions.Add(new ColumnDefinition());

        restoreForce.Content = T("Close Programs");
        restoreForce.ToolTip = T("Close the programs that have a device open");
        alertCard = Ui.Card(alertBody, new Thickness(0, 0, 0, 12));
        alertCard.SetResourceReference(Border.BorderBrushProperty, "DangerBrush");
        alertCard.Visibility = Visibility.Collapsed;
        SetColumnSpan(alertCard, 3);
        Children.Add(alertCard);

        var refresh = GameControllers.RefreshButton(T("Look for controllers again"));
        refresh.Margin = new Thickness(0);
        // every device's inputs on the Status overlay: green while on
        var toStatus = Ui.IconButton(Controller, "", T("Inputs on Status Overlay"));
        toStatus.Padding = new Thickness(7, 4, 7, 4);
        toStatus.Margin = new Thickness(0, 0, 5, 0);
        toStatus.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(toStatus, T("Inputs on Status Overlay"));
        void Lit()
        {
            if (hub.InputsOnStatus)
            {
                toStatus.SetResourceReference(Control.BackgroundProperty, "SuccessBrush");
                toStatus.SetResourceReference(Control.BorderBrushProperty, "SuccessBrush");
                toStatus.Foreground = Brushes.Black;
            }
            else
            {
                toStatus.ClearValue(Control.BackgroundProperty);
                toStatus.ClearValue(Control.BorderBrushProperty);
                toStatus.ClearValue(Control.ForegroundProperty);
            }
            AutomationProperties.SetItemStatus(toStatus, hub.InputsOnStatus ? "On" : "Off");
        }
        toStatus.Click += (_, _) => { hub.SetInputsOnStatus(!hub.InputsOnStatus); Lit(); };
        Lit();
        applyOrder = Ui.Button(T("Apply Order"), ApplyOrder, T("Windows may ask for administrator rights, and devices drop out for a few seconds"), accent: true);
        cancelOrder = Ui.Button(T("Cancel"), () => { pending.Clear(); orderNote.Text = ""; Render(); });
        force.Content = T("Force");
        force.ToolTip = T("Close the programs that have a device open");
        orderCard.Children.Add(Ui.HeaderRow(orderNote, force, cancelOrder, applyOrder));
        dropLine.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        blocksHost = new Grid { Background = Brushes.Transparent, Children = { blocks, dropLine } };
        blocksHost.PreviewMouseMove += (_, e) => DragMoved(e.GetPosition(blocks));
        blocksHost.PreviewMouseLeftButtonUp += (_, e) => e.Handled = DragEnded(e.GetPosition(blocks));
        // (only its own: taking the mouse from a block's button raises this here too)
        blocksHost.LostMouseCapture += (_, e) => { if (e.OriginalSource == blocksHost) DragCancelled(); };
        var saveNew = Ui.IconButton(Add, "", T("Save what's plugged in now as a profile"), SaveNew);
        saveNew.Padding = new Thickness(7, 4, 7, 4);
        AutomationProperties.SetName(saveNew, T("Save as Profile"));
        var left = new StackPanel { Children = { Ui.HeaderRow(T("Profiles"), saveNew), profileRows, Ui.HeaderRow(T("Devices"), toStatus, refresh), noneText, orderCard, blocksHost } };
        var leftScroll = Scroll(left);
        SetRow(leftScroll, 1);
        Children.Add(leftScroll);
        var rightScroll = Scroll(Ui.Card(right));
        SetRow(rightScroll, 1);
        SetColumn(rightScroll, 2);
        Children.Add(rightScroll);

        hub.Changed += Render;
        hub.Ticked += Tick;
        IsVisibleChanged += (_, _) =>
        {
            calibration.Showing(IsVisible);
            hub.ViewShowing(IsVisible);
        };
        Render();
    }

    private static ScrollViewer Scroll(UIElement content) =>
        new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

    private Device? Selected => hub.Devices.FirstOrDefault(d => d.Key == settings.Selected) ?? hub.Devices.FirstOrDefault();

    private int? NumberOf(Device d) => pending.TryGetValue(d.Key, out int n) ? n : d.Number;

    /// <summary>The numbers that can be given: the ones the devices plugged in have.</summary>
    private List<Device> Movable => hub.Devices.Where(d => d.Connected && d.Number != null).ToList();

    /// <summary>A device goes to this place among the others, which close up: the same numbers, from the top. Nothing
    /// happens until Apply Order.</summary>
    private void MoveTo(Device d, int place)
    {
        var order = Movable.Where(o => o.Key != d.Key).OrderBy(NumberOf).ToList();
        order.Insert(place, d);
        var numbers = Movable.Select(o => o.Number!.Value).Order().ToList();
        for (int i = 0; i < order.Count; i++) Pend(order[i], numbers[i]);
        orderNote.Text = "";
        Render();
    }

    /// <summary>The blocks that can be dropped between while <see cref="dragged"/> moves: all but it, top to bottom.</summary>
    private List<Block> DropBlocks => shown.Where(b => b.Device.Key != dragged?.Key && b.Device.Connected && b.Device.Number != null).ToList();

    /// <summary>The place among those a drop at this height is, and where its line goes.</summary>
    private (int Place, double Y) DropAt(double y)
    {
        var list = DropBlocks;
        double Top(Block b) => b.Frame.TranslatePoint(new Point(), blocks).Y;
        for (int i = 0; i < list.Count; i++)
            if (y < Top(list[i]) + list[i].Frame.ActualHeight / 2) return (i, Math.Max(0, Top(list[i]) - 4));
        return (list.Count, list.Count == 0 ? 0 : Top(list[^1]) + list[^1].Frame.ActualHeight + 2);
    }

    private void DragMoved(Point at)
    {
        if (pressed == null) return;
        if (Mouse.LeftButton != MouseButtonState.Pressed) { DragCancelled(); return; }
        if (dragged == null)
        {
            if (Math.Abs(at.Y - pressedAt.Y) < SystemParameters.MinimumVerticalDragDistance + 2) return;
            dragged = pressed;
            blocksHost.CaptureMouse();
            blocksHost.Cursor = Cursors.SizeNS;
            dropLine.Visibility = Visibility.Visible;
            if (shown.FirstOrDefault(b => b.Device.Key == dragged.Key) is { } b) b.Frame.Opacity = 0.5;
        }
        dropLine.Margin = new Thickness(0, DropAt(at.Y).Y, 0, 0);
    }

    /// <summary>The button came up: true if that ended a drag, which isn't a click.</summary>
    private bool DragEnded(Point at)
    {
        var d = dragged;
        int place = d != null ? DropAt(at.Y).Place : 0;
        DragCancelled();
        if (d == null) return false;
        if (hub.Devices.Contains(d)) MoveTo(d, place);
        return true;
    }

    private void DragCancelled()
    {
        pressed = null;
        if (dragged == null) return;
        var d = dragged;
        dragged = null;
        dropLine.Visibility = Visibility.Collapsed;
        blocksHost.ClearValue(CursorProperty);
        blocksHost.ReleaseMouseCapture();
        if (shown.FirstOrDefault(b => b.Device.Key == d.Key) is { } block) block.Frame.Opacity = 1;
    }

    private void Pend(Device d, int number)
    {
        if (number == d.Number) pending.Remove(d.Key);
        else pending[d.Key] = number;
    }

    private async void ApplyOrder()
    {
        var order = new Dictionary<string, int>(pending);
        pending.Clear();
        applying = true;
        calibration.Paused = true;
        orderNote.Text = T("Applying…");
        Render();
        var problem = await hub.ApplyOrder(order, force.IsChecked == true);
        applying = false;
        calibration.Paused = false;
        orderNote.Text = problem ?? T("Order applied");
        Render();
    }

    /// <summary>Everything again from the list.</summary>
    private void Render()
    {
        if (pending.Keys.Except(Movable.Select(d => d.Key)).Any() || pending.Values.Except(Movable.Select(d => d.Number!.Value)).Any()) pending.Clear();
        orderCard.Visibility = pending.Count > 0 || orderNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        applyOrder.IsEnabled = pending.Count > 0 && !applying;
        cancelOrder.IsEnabled = !applying;
        force.IsEnabled = !applying;
        applyOrder.Visibility = cancelOrder.Visibility = force.Visibility = pending.Count > 0 || applying ? Visibility.Visible : Visibility.Collapsed;
        ShowChange();
        ShowProfiles();
        noneText.Visibility = hub.Devices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        blocks.Children.Clear();
        shown.Clear();
        dots.Clear();
        foreach (var d in hub.Devices.OrderBy(d => NumberOf(d) ?? int.MaxValue)) blocks.Children.Add(MakeBlock(d));
        ShowSelected();
        ShowDevice();
    }

    /// <summary>What's plugged in now, in this order, saved as a new profile, its name open to be typed.</summary>
    private void SaveNew()
    {
        naming = hub.NextName();
        hub.SaveProfile(naming);
    }

    /// <summary>What's plugged in put back as this profile has it.</summary>
    private async void RestoreProfile(DeviceProfile p)
    {
        if (applying) return;
        pending.Clear();
        orderNote.Text = "";
        restoreNote = null;
        applying = restoring = true;
        calibration.Paused = true;
        bool force = restoreForce.IsChecked == true;
        var restore = hub.Restore(p, force);
        Render();
        var problem = await restore;
        applying = restoring = false;
        calibration.Paused = false;
        restoreForce.IsChecked = false;
        restoreNote = problem;
        Render();
    }

    /// <summary>The card on top: a drop-down of the profiles, how what's plugged in differs from the one picked, in each of
    /// Windows' two numberings, and the button that makes its order.</summary>
    private void ShowChange()
    {
        ShowProfile();
        ShowClosed();
    }

    /// <summary>The programs Force closed, at the card's foot: a button each to start it again, one for all, and × to
    /// leave them closed.</summary>
    private void ShowClosed()
    {
        if (hub.Closed.Count == 0) return;
        alertCard.Visibility = Visibility.Visible;
        var row = new WrapPanel { Margin = new Thickness(0, alertBody.Children.Count > 0 ? 12 : 0, 0, 0) };
        void Add(FrameworkElement e)
        {
            e.Margin = new Thickness(0, 0, 8, 4);
            e.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(e);
        }
        Add(new TextBlock { Text = T("Closed:") });
        foreach (var p in hub.Closed)
        {
            var b = Ui.IconButton(Reset, F("Restart {0}", p.Name), p.Why switch
            {
                ClosedProgram.Not.Service => T("A Windows service: restart it in Services, or restart Windows"),
                ClosedProgram.Not.Helper => T("Part of a program that's still running: restart that one"),
                ClosedProgram.Not.Store => T("A Store app: start it from the Start menu"),
                ClosedProgram.Not.Unknown => T("Windows didn't say where this program is"),
                _ => p.Path + (p.Admin ? "\n" + T("As administrator, as it was") : ""),
            }, () => StartAgain(new[] { p }));
            b.IsEnabled = p.CanStart && !applying && !starting;
            ToolTipService.SetShowOnDisabled(b, true);
            Add(b);
        }
        var can = hub.Closed.Where(p => p.CanStart).ToList();
        if (can.Count > 1)
        {
            var all = Ui.IconButton(Reset, T("Restart All"), null, () => StartAgain(can), accent: true);
            all.IsEnabled = !applying && !starting;
            Add(all);
        }
        var no = Ui.IconButton(Cross, "", T("Leave them closed"), hub.ForgetClosed);
        AutomationProperties.SetName(no, T("Leave them closed"));
        no.IsEnabled = !applying && !starting;
        Add(no);
        alertBody.Children.Add(row);
    }

    private bool starting;

    private async void StartAgain(IReadOnlyList<ClosedProgram> programs)
    {
        if (starting || applying) return;
        starting = true;
        Render();
        var problem = await hub.StartAgain(programs);
        starting = false;
        restoreNote = problem;
        Render();
    }

    private void ShowProfile()
    {
        var p = hub.Viewed;
        (restoreForce.Parent as Panel)?.Children.Remove(restoreForce);
        alertBody.Children.Clear();
        alertCard.Visibility = p != null && hub.Devices.Any(d => d.Connected) ? Visibility.Visible : Visibility.Collapsed;
        if (p == null || alertCard.Visibility != Visibility.Visible) return;
        var missing = hub.Missing(p);
        var (numbers, order) = hub.Against(p);
        var mixed = numbers.Now.Where(r => !r.Other && hub.IsMixed(r.Key)).ToList();
        int wrong = numbers.Now.Concat(order.Now).Where(r => r.Wrong).Concat(mixed).Select(r => r.Key).Distinct().Count();
        bool others = numbers.Now.Any(r => r.Other);
        // (a profile only looked at isn't something wrong)
        alertCard.SetResourceReference(Border.BorderBrushProperty, p == settings.Active && missing.Count == 0 && wrong > 0 ? "DangerBrush" : "CardBorderBrush");

        var box = new ComboBox { Width = 190, VerticalAlignment = VerticalAlignment.Center, IsEnabled = !applying };
        AutomationProperties.SetName(box, T("Profile"));
        foreach (var x in hub.Profiles)
        {
            var not = hub.Missing(x);
            var item = new ComboBoxItem { Content = x.Name, Tag = x, IsEnabled = not.Count == 0 };
            if (not.Count > 0) item.ToolTip = T("Not plugged in:") + "\n" + string.Join("\n", not);
            ToolTipService.SetShowOnDisabled(item, true);
            ToolTipService.SetInitialShowDelay(item, 150);
            box.Items.Add(item);
            if (x == p) box.SelectedItem = item;
        }
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is not ComboBoxItem { Tag: DeviceProfile x } || x == hub.Viewed) return;
            restoreNote = null;
            Dispatcher.BeginInvoke(() => hub.View(x));   // (draws the card, and this, again)
        };

        bool fine = missing.Count == 0 && wrong == 0 && !others;
        var icon = Ui.Icon(fine ? Check : Warning, 15);
        icon.Margin = new Thickness(14, 0, 7, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        if (missing.Count == 0 && wrong > 0) icon.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
        else if (!fine) icon.Foreground = Ui.Brush(DaisysApp.Shell.TitleBadges.Amber);
        else icon.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
        var state = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            Text = restoring ? T("Putting the devices in order…") : missing.Count > 0 ? T("Not plugged in:") + " " + string.Join(", ", missing)
                : wrong > 0 ? P(wrong, "{0} device out of place", "{0} devices out of place") : others ? T("In place, with other devices too") : T("Everything in place") };
        state.ToolTip = state.Text;
        var head = new DockPanel();
        DockPanel.SetDock(box, Dock.Left);
        DockPanel.SetDock(icon, Dock.Left);
        head.Children.Add(box);
        if (!restoring) head.Children.Add(icon);
        else state.Margin = new Thickness(14, 0, 0, 0);
        head.Children.Add(state);

        var buttons = new List<UIElement>();
        if (!restoring && missing.Count == 0 && wrong > 0)
        {
            restoreForce.Visibility = restoreNote != null ? Visibility.Visible : Visibility.Collapsed;
            buttons.Add(restoreForce);
            if (p == settings.Active)
                buttons.Add(ConfirmButton.Make(F("Update {0}", p.Name), () => { restoreNote = null; hub.SaveProfile(p.Name); },
                    F("{0} takes the order as it is now", p.Name) + (mixed.Count > 0 ? "\n" + T("A game that can't find the wheel needs it set up again") : "")));
            var make = Ui.IconButton(Restore, F("Force {0} Order", p.Name), T("Puts the devices in this profile's order. Each one moved drops out for a few seconds"), () => RestoreProfile(p), accent: true);
            make.IsEnabled = !applying;
            buttons.Add(make);
        }
        else if (!restoring && !fine && hub.Alerts.Count > 0)
            buttons.Add(Ui.Button(T("Save as Profile"), SaveNew, T("Save what's plugged in now as a profile")));
        foreach (var b in buttons.OfType<Button>()) b.Margin = new Thickness(8, 0, 0, 0);
        var row = Ui.HeaderRow(head, buttons.ToArray());
        row.Margin = new Thickness(0);
        alertBody.Children.Add(row);
        if (restoring)
        {
            var bar = Ui.Bar(4);
            bar.IsIndeterminate = true;
            bar.Margin = new Thickness(0, 10, 0, 0);
            alertBody.Children.Add(bar);
            return;
        }
        if (restoreNote != null)
        {
            var note = Ui.Note(restoreNote, 8);
            note.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
            alertBody.Children.Add(note);
        }
        if (missing.Count > 0 || wrong == 0) return;
        if (mixed.Count > 0)
        {
            var note = Ui.Note(F("{0}: Windows mixed up its parts, so games may not find it", string.Join(", ", mixed.Select(r => r.Name).Distinct())), 10);
            note.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
            note.ToolTip = T("Force puts them back in order, Update keeps them as they are");
            alertBody.Children.Add(note);
        }
        // the numbering that's wrong as a picture, one that's all right as a line over it
        var maps = new WrapPanel();
        alertBody.Children.Add(maps);
        foreach (var (title, tip, sides) in new[]
                 {
                     (T("Joystick Numbers"), T("The number each device has: what older games go by"), numbers),
                     (T("DirectInput Order"), T("The order games and Windows' Game Controllers list the devices in"), order),
                 })
        {
            if (!sides.Same) { maps.Children.Add(new ChangeMap(title, tip, sides, p.Name)); continue; }
            var line = ChangeMap.Title(title, tip, true);
            line.Margin = new Thickness(0, 12, 0, 0);
            alertBody.Children.Insert(alertBody.Children.IndexOf(maps), line);
        }
    }

    /// <summary>A row per profile: the one in use ticked (bold while it matches), its devices in its tooltip, Rename (the
    /// pencil, or a double-click on its name: Enter keeps it, Esc doesn't), Delete.</summary>
    private void ShowProfiles()
    {
        profileRows.Children.Clear();
        if (hub.Profiles.Count == 0) profileRows.Children.Add(Ui.Note(T("None saved"), new Thickness(0, 0, 0, 8)));
        foreach (var p in hub.Profiles)
        {
            bool active = p == settings.Active;
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var delete = Widget.DeleteButton(() => hub.DeleteProfile(p), p.Name);
            delete.ToolTip = T("Delete");
            DockPanel.SetDock(delete, Dock.Right);
            row.Children.Add(delete);
            var rename = Ui.IconButton(Pencil, "", T("Rename"));
            rename.Padding = new Thickness(8, 4, 8, 4);
            rename.Margin = new Thickness(0, 0, 4, 0);
            AutomationProperties.SetName(rename, F("Rename {0}", p.Name));
            DockPanel.SetDock(rename, Dock.Right);
            row.Children.Add(rename);
            var tick = Ui.Icon(active ? Check : "", 13);
            tick.Width = 18;
            tick.VerticalAlignment = VerticalAlignment.Center;
            tick.SetResourceReference(TextBlock.ForegroundProperty, hub.Alerts.Count == 0 ? "SuccessBrush" : "TextSecondaryBrush");
            DockPanel.SetDock(tick, Dock.Left);
            row.Children.Add(tick);
            var name = new TextBlock { Text = p.Name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
                FontWeight = active && hub.Alerts.Count == 0 ? FontWeights.SemiBold : FontWeights.Normal, Background = Brushes.Transparent };
            var edit = new TextBox { Text = p.Name, Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(edit, T("Profile name"));
            void Editing(bool on)
            {
                name.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
                edit.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                if (!on) return;
                edit.Text = p.Name;
                edit.Focus();
                edit.SelectAll();
            }
            bool done = false;
            void Finish(bool keep)
            {
                if (done) return;
                done = true;
                if (!keep || !hub.RenameProfile(p, edit.Text) || edit.Text.Trim() == p.Name) Editing(false);   // (renamed: drawn again)
                done = false;
            }
            rename.Click += (_, _) => Editing(true);
            name.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { e.Handled = true; Editing(true); } };
            edit.KeyDown += (_, e) =>
            {
                if (e.Key is Key.Enter or Key.Escape) { e.Handled = true; Finish(e.Key == Key.Enter); }
            };
            edit.LostKeyboardFocus += (_, _) => { if (edit.IsVisible) Finish(true); };
            row.Children.Add(new Grid { Children = { name, edit } });
            row.ToolTip = string.Join("\n", p.Slots.OrderBy(x => x.Number ?? int.MaxValue).ThenBy(x => x.Position)
                .Select(x => $"{DevicesHub.Show(x.Number)}: {hub.NameOf(x.Key)}"));
            AutomationProperties.SetName(row, active ? F("{0} (in use)", p.Name) : p.Name);
            profileRows.Children.Add(row);
            if (p.Name == naming)
            {
                naming = null;
                Dispatcher.BeginInvoke(() => Editing(true), System.Windows.Threading.DispatcherPriority.Input);
            }
        }
        profileRows.Children.Add(new Border { Height = 8 });
    }

    private void ShowSelected()
    {
        var pick = Selected;
        foreach (var b in shown)
        {
            if (b.Device.Key == pick?.Key) b.Frame.SetResourceReference(Border.BackgroundProperty, "RowSelectedBrush");
            else b.Frame.ClearValue(Border.BackgroundProperty);
        }
    }

    // ---------------------------------------------------------------- a device's block

    private FrameworkElement MakeBlock(Device d)
    {
        var alerts = hub.Alerts.Where(a => a.Key == d.Key).ToList();
        var dot = new Ellipse { Width = 10, Height = 10, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = T("Green while it has input"), StrokeThickness = 1 };
        dot.SetResourceReference(Shape.StrokeProperty, "ControlBorderStrongBrush");
        dots.Add((d, dot));

        int? shownNumber = NumberOf(d);
        var number = new TextBlock { Text = DevicesHub.Show(shownNumber), FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var chip = new Border { Width = 26, Height = 24, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 9, 0), Child = number, BorderThickness = new Thickness(pending.ContainsKey(d.Key) ? 2 : 0),
            ToolTip = shownNumber is >= 1 and <= 4 ? T("Joystick number: older games use the first four") : T("Joystick number") };
        chip.SetResourceReference(Border.BackgroundProperty, shownNumber is >= 1 and <= 4 ? "AccentBrush" : "ControlBrush");
        chip.SetResourceReference(Border.BorderBrushProperty, "DangerBrush");
        if (shownNumber is >= 1 and <= 4) number.SetResourceReference(TextBlock.ForegroundProperty, "AccentForegroundBrush");

        var nameText = new TextBlock { Text = d.Name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var head = new DockPanel();
        DockPanel.SetDock(dot, Dock.Left);
        DockPanel.SetDock(chip, Dock.Left);
        head.Children.Add(dot);
        head.Children.Add(chip);
        if (alerts.Count > 0)
        {
            var warn = Ui.Icon(Warning, 13);
            warn.Margin = new Thickness(6, 0, 0, 0);
            warn.ToolTip = string.Join("\n", alerts.Select(a => a.Text));
            warn.SetResourceReference(TextBlock.ForegroundProperty, alerts.Any(a => a.Order) ? "ErrorTextBrush" : "TextSecondaryBrush");
            DockPanel.SetDock(warn, Dock.Right);
            head.Children.Add(warn);
        }
        head.Children.Add(nameText);

        var pick = new Button { Content = head, Template = Ui.FlatRow, Padding = new Thickness(6), Cursor = Cursors.Hand, Background = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = d.Connected && d.Number != null ? T("Drag to change its number, right-click to rename") : T("Right-click to rename") };
        AutomationProperties.SetName(pick, d.Name);
        pick.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (applying || !d.Connected || d.Number == null) return;
            pressed = d;
            pressedAt = e.GetPosition(blocks);
        };
        pick.Click += (_, _) =>
        {
            settings.Selected = d.Key;
            settings.Save();
            ShowSelected();
            ShowDevice();
        };

        var edit = new TextBox { Text = d.Name, Margin = new Thickness(6, 6, 6, 6) };
        AutomationProperties.SetName(edit, T("Name"));
        // (renamed: back to Windows' name; it doesn't take the focus, so the box stays open until it's clicked)
        var reset = Ui.IconButton(Reset, "", F("Back to {0}", d.Known.WindowsName));
        reset.SetResourceReference(StyleProperty, "DangerButton");
        reset.Focusable = false;
        reset.Padding = new Thickness(7, 4, 7, 4);
        reset.Margin = new Thickness(0, 6, 6, 6);
        reset.Visibility = d.Known.Name != null ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(reset, T("Default name"));
        reset.Click += (_, _) => hub.Rename(d, "");   // (draws every block again)
        var editRow = new DockPanel { Visibility = Visibility.Collapsed };
        DockPanel.SetDock(reset, Dock.Right);
        editRow.Children.Add(reset);
        editRow.Children.Add(edit);
        void Editing(bool on)
        {
            pick.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
            editRow.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            if (!on) return;
            edit.Text = d.Name;
            edit.Focus();
            edit.SelectAll();
        }
        bool done = false;
        void Finish(bool keep)
        {
            if (done) return;
            done = true;
            if (keep && edit.Text.Trim() != d.Name) hub.Rename(d, edit.Text);   // (draws every block again)
            else Editing(false);
            done = false;
        }
        pick.MouseDoubleClick += (_, e) => { e.Handled = true; Editing(true); };
        pick.MouseRightButtonUp += (_, e) => { e.Handled = true; Editing(true); };
        edit.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Escape) { e.Handled = true; Finish(e.Key == Key.Enter); }
        };
        edit.LostKeyboardFocus += (_, _) => { if (edit.IsVisible) Finish(true); };

        var details = new ContentControl { Visibility = settings.Expanded.Contains(d.Key) ? Visibility.Visible : Visibility.Collapsed };
        if (details.Visibility == Visibility.Visible) details.Content = Details(d, () => Editing(true));
        var fold = Ui.IconButton(settings.Expanded.Contains(d.Key) ? ChevronUp : Chevron, "", T("Details"));
        fold.Padding = new Thickness(6, 4, 6, 4);
        fold.VerticalAlignment = VerticalAlignment.Center;
        fold.Margin = new Thickness(0, 0, 4, 0);
        AutomationProperties.SetName(fold, F("Details of {0}", d.Name));
        fold.Click += (_, _) =>
        {
            bool open = settings.Expanded.Add(d.Key);
            if (!open) settings.Expanded.Remove(d.Key);
            settings.Save();
            details.Content = open ? Details(d, () => Editing(true)) : null;
            details.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            ((TextBlock)((StackPanel)fold.Content).Children[0]).Text = open ? ChevronUp : Chevron;
        };

        var top = new DockPanel();
        DockPanel.SetDock(fold, Dock.Right);
        top.Children.Add(fold);
        top.Children.Add(new Grid { Children = { pick, editRow } });
        var frame = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(2), Margin = new Thickness(0, 0, 0, 6),
            Child = new StackPanel { Children = { top, details } }, Opacity = d.Connected ? 1 : 0.6 };
        frame.SetResourceReference(Border.BorderBrushProperty, alerts.Any(a => a.Order) ? "DangerBrush" : "CardBorderBrush");
        shown.Add(new Block(d, frame));
        return frame;
    }

    /// <summary>The block opened: the type at the top right, then what Windows says about the device.</summary>
    private FrameworkElement Details(Device d, Action rename)
    {
        var items = new List<(string, string)> { (F("Auto: {0}", DeviceKinds.Name(d.Detected)), "") };
        items.AddRange(DeviceKinds.All.Select(k => (DeviceKinds.Name(k), k.ToString())));
        var type = Ui.Choice(items, d.Known.Kind?.ToString() ?? "", v =>
        {
            d.Known.Kind = Enum.TryParse<DeviceKind>(v, out var k) ? k : null;
            d.Known.Roles.Clear();
            hub.Saved(d);
            if (d.Key == Selected?.Key) ShowDevice();
        }, 180);
        AutomationProperties.SetName(type, F("Type of {0}", d.Name));
        var renameButton = Ui.IconButton(Pencil, "", T("Rename"), rename);
        renameButton.Padding = new Thickness(6, 4, 6, 4);
        var header = Ui.Header(T("Details"), new Thickness(0));
        var s = new StackPanel { Margin = new Thickness(8, 6, 8, 8), Children = { Ui.HeaderRow(header, renameButton, type) } };
        var alert = new CheckBox { Content = T("Alert on Change"), IsChecked = d.Known.Alert, Margin = new Thickness(0, 4, 0, 4), ToolTip = T("Warn when it's missing, new or moves") };
        AutomationProperties.SetName(alert, F("Alert on Change for {0}", d.Name));
        alert.Click += (_, _) => hub.SetAlert(d, alert.IsChecked == true);
        s.Children.Add(alert);
        void Line(string label, string value)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var v = new TextBlock { Text = value, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = value };
            SetColumn(v, 1);
            g.Children.Add(Ui.Secondary(label));
            g.Children.Add(v);
            g.Margin = new Thickness(0, 1, 0, 1);
            s.Children.Add(g);
        }
        Line(T("Number"), DevicesHub.Show(d.Number));
        Line(T("DirectInput order"), d.Position.ToString());
        if (settings.Active?.Slots.FirstOrDefault(n => n.Key == d.Key) is { } normal) Line(T("Profile"), F("Number {0}, order {1}", DevicesHub.Show(normal.Number), normal.Position));
        Line(T("Windows' name"), d.Known.WindowsName);
        Line(T("VID:PID"), $"{d.Known.Vid:X4}:{d.Known.Pid:X4}");
        if (d.Info is not { } c)
        {
            Line(T("State"), T("Not connected"));
            return s;
        }
        Line(T("Joystick API"), d.InJoystickApi ? T("Yes") : T("No: older games can't see it"));
        var axes = Enumerable.Range(0, 8).Where(a => c.HasAxis[a]).Select(DeviceKinds.AxisShort).ToList();
        Line(T("Axes"), axes.Count == 0 ? T("None") : $"{axes.Count}: {string.Join(" ", axes)}");
        Line(T("Buttons"), c.Buttons.ToString());
        Line(T("Hats"), c.Povs.ToString());
        Line(T("Force feedback"), c.ForceFeedback ? T("Yes") : T("No"));
        if (c.VJoy) Line(T("Virtual"), "vJoy");
        return s;
    }

    // ---------------------------------------------------------------- the device picked

    private void ShowDevice()
    {
        right.Children.Clear();
        axisRows.Clear();
        buttonCaps.Clear();
        hatText = null;
        var d = Selected;
        if (d == null)
        {
            calibration.Show(null);
            right.Children.Add(Ui.Header(T("Device")));
            right.Children.Add(Ui.Note(T("Pick a device")));
            return;
        }
        var properties = Ui.IconButton(Gear, "", T("Properties"), () =>
        {
            if (d.Info is not { } c) return;
            int occurrence = hub.Devices.Where(x => x.Info?.Name == c.Name).OrderBy(x => x.Position).ToList().FindIndex(x => x.Key == d.Key);
            _ = JoyProperties.Open(c.Name, Math.Max(0, occurrence));
        });
        properties.Padding = new Thickness(8, 5, 8, 5);
        properties.IsEnabled = d.Connected;
        var name = Ui.Header(d.Name, new Thickness(0));
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        if (d.Known.Name != null)
        {
            // renamed: Windows' name after it
            var was = new System.Windows.Documents.Run($"  ({d.Known.WindowsName})") { FontWeight = FontWeights.Normal };
            was.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "TextSecondaryBrush");
            name.Inlines.Add(was);
            name.ToolTip = $"{d.Name} ({d.Known.WindowsName})";
        }
        // (Apply and Cancel are the calibration's, shown while it has changes; made once, so taken from the row before)
        foreach (var b in new[] { calibration.Cancel, calibration.Apply }) (b.Parent as Panel)?.Children.Remove(b);
        right.Children.Add(Ui.HeaderRow(name, calibration.Cancel, calibration.Apply, properties));
        bool calibrates = d.Info is { VJoy: false } ci && ci.HasAxis.Any(a => a);
        calibration.Show(calibrates ? d.Info : null);
        if (!d.Connected) right.Children.Add(Ui.Note(T("Not connected"), new Thickness(0, 0, 0, 6)));
        // the picture at its full size on the left, its axes on the rest; the picture is one element, moved in here again
        art.Show(d, hub);
        (art.Parent as Panel)?.Children.Remove(art);
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        top.ColumnDefinitions.Add(new ColumnDefinition());
        var axes = new StackPanel();
        SetColumn(axes, 2);
        top.Children.Add(art);
        top.Children.Add(axes);
        right.Children.Add(top);
        if (d.Info is not { } c) return;

        var roles = DeviceKinds.Roles(d.Kind);
        var assigned = d.Roles;
        foreach (int axis in Enumerable.Range(0, 8).Where(a => c.HasAxis[a]))
            axes.Children.Add(AxisRow(d, axis, roles, assigned));
        int buttons = d.Buttons;
        if (d.Kind is DeviceKind.HShifter or DeviceKind.SeqShifter or DeviceKind.AllInOne && buttons > 1)
        {
            var gear = Ui.Choice(Enumerable.Range(1, buttons).Select(b => (b.ToString(), b - 1)), d.FirstGear, v => { d.Known.FirstGear = v; hub.Saved(d); }, 80);
            AutomationProperties.SetName(gear, T("First gear button"));
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            var label = Ui.Secondary(d.Kind == DeviceKind.SeqShifter ? T("Up button (Down is the next)") : T("First gear button (R is seventh, 7 eighth)"));
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(10, 0, 0, 0);
            DockPanel.SetDock(gear, Dock.Left);
            row.Children.Add(gear);
            row.Children.Add(label);
            axes.Children.Add(row);
        }
        if (calibrates)
        {
            right.Children.Add(Rule());
            right.Children.Add(calibration);
        }
        if (c.Buttons > 0 || c.Povs > 0) right.Children.Add(Rule());
        if (c.Buttons > 0)
        {
            right.Children.Add(Ui.Header(T("Buttons"), new Thickness(0, 0, 0, 6)));
            var wrap = new WrapPanel();
            Array.Clear(capsDown);
            for (int i = 0; i < buttons; i++)
            {
                var cap = new Border { Width = 28, Height = 24, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 3, 3),
                    Child = new TextBlock { Text = (i + 1).ToString(), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                cap.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
                buttonCaps.Add(cap);
                wrap.Children.Add(cap);
            }
            // how many it really has: Windows often says more (128 for 32)
            var count = Ui.Choice(Enumerable.Range(1, c.Buttons).Reverse().Select(n => (n.ToString(), n)), buttons, n =>
            {
                d.Known.ButtonCount = n == c.Buttons ? null : n;
                hub.Saved(d);
                Dispatcher.BeginInvoke(ShowDevice);
            }, 64);
            count.Margin = new Thickness(4, 0, 0, 3);
            count.VerticalAlignment = VerticalAlignment.Center;
            count.ToolTip = T("Buttons it has");
            AutomationProperties.SetName(count, T("Buttons it has"));
            wrap.Children.Add(count);
            right.Children.Add(wrap);
        }
        if (c.Povs > 0)
        {
            hatText = Ui.Secondary();
            hatText.Margin = new Thickness(0, 8, 0, 0);
            right.Children.Add(hatText);
        }
        ShowAxisStates();
    }

    /// <summary>A thin line between the parts.</summary>
    private static Border Rule()
    {
        var line = new Border { Height = 1, Margin = new Thickness(0, 12, 0, 12) };
        line.SetResourceReference(Border.BackgroundProperty, "CardBorderBrush");
        return line;
    }

    /// <summary>The axis being calibrated picked, the ones moving in the accent colour (which pedal is which), the ones
    /// with changes not applied yet green.</summary>
    private void ShowAxisStates()
    {
        foreach (var (axis, _, _, name, row) in axisRows)
        {
            if (axis == calibration.Selected) row.SetResourceReference(Control.BackgroundProperty, "RowSelectedBrush");
            else row.Background = Brushes.Transparent;
            string brush = calibration.Moving(axis) ? "AccentBrush" : calibration.Has(axis) ? "SuccessBrush" : "TextSecondaryBrush";
            if (name.Tag as string == brush) continue;
            name.Tag = brush;
            name.SetResourceReference(TextBlock.ForegroundProperty, brush);
        }
    }

    private UIElement AxisRow(Device d, int axis, Role[] roles, Dictionary<string, int> assigned)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = Ui.Secondary(DeviceKinds.AxisName(axis));
        name.VerticalAlignment = VerticalAlignment.Center;
        var bar = Ui.Bar(10);
        bar.Maximum = 100;
        bar.VerticalAlignment = VerticalAlignment.Center;
        var value = new TextBlock { TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        SetColumn(bar, 1);
        SetColumn(value, 2);
        g.Children.Add(name);
        g.Children.Add(bar);
        g.Children.Add(value);
        // (a click on its name or bar picks it for the calibration below; its drop-down and Invert keep theirs)
        var row = new Button { Content = g, Template = Ui.FlatRow, Padding = new Thickness(6, 3, 6, 3), Margin = new Thickness(-6, 3, -6, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = T("Calibrate"), Focusable = false };
        AutomationProperties.SetName(row, F("Calibrate {0}", DeviceKinds.AxisName(axis)));
        row.Click += (_, _) => calibration.Select(axis);
        axisRows.Add((axis, bar, value, name, row));
        if (roles.Length == 0) return row;

        string current = assigned.FirstOrDefault(p => p.Value == axis).Key ?? "";
        var items = new List<(string, string)> { (T("Not used"), "") };
        items.AddRange(roles.Select(r => (r.Name, r.Id)));
        var box = Ui.Choice(items, current, id =>
        {
            // this axis does it now: what was on it or doing it moves off, and every other role stays as it shows
            var now = d.Roles;
            foreach (var (role, a) in now) d.Known.Roles[role] = a;
            foreach (var (role, a) in now) if (a == axis) d.Known.Roles[role] = -1;
            if (id != "") d.Known.Roles[id] = axis;
            hub.Saved(d);
            Dispatcher.BeginInvoke(ShowDevice);
        }, 160);
        box.Margin = new Thickness(10, 0, 0, 0);
        AutomationProperties.SetName(box, F("{0} does", DeviceKinds.AxisName(axis)));
        var invert = new CheckBox { Content = T("Invert"), IsChecked = d.Known.Inverted.Contains(axis), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), ToolTip = T("Show it the other way round, here only") };
        AutomationProperties.SetName(invert, F("Invert {0}", DeviceKinds.AxisName(axis)));
        Ui.OnToggle(invert, on =>
        {
            if (on) d.Known.Inverted.Add(axis);
            else d.Known.Inverted.Remove(axis);
            hub.Saved(d);
        });
        SetColumn(box, 3);
        SetColumn(invert, 4);
        g.Children.Add(box);
        g.Children.Add(invert);
        return row;
    }

    // ---------------------------------------------------------------- live

    private void Tick()
    {
        if (!IsVisible) return;
        foreach (var (d, dot) in dots)
        {
            bool on = hub.Active(d);
            if (dot.Tag is true == on) continue;
            dot.Tag = on;
            if (on) dot.SetResourceReference(Shape.FillProperty, "SuccessBrush");
            else dot.ClearValue(Shape.FillProperty);
        }
        var pick = Selected;
        if (pick == null) return;
        art.Show(pick, hub);
        calibration.Tick();
        if (!hub.Read(pick, reading)) return;
        foreach (var (axis, bar, value, _, _) in axisRows)
        {
            double v = pick.Shown(axis, reading.Axes[axis]);
            bar.Value = double.IsNaN(v) ? 0 : v * 100;
            value.Text = double.IsNaN(v) ? "" : $"{v * 100:0}%";
        }
        for (int i = 0; i < buttonCaps.Count; i++)
        {
            if (reading.Buttons[i] == capsDown[i]) continue;
            capsDown[i] = reading.Buttons[i];
            buttonCaps[i].SetResourceReference(Border.BackgroundProperty, capsDown[i] ? "SuccessBrush" : "ControlBrush");
        }
        if (hatText != null)
            hatText.Text = T("Hats") + ": " + string.Join("  ", reading.Povs.Take(pick.Info?.Povs ?? 0).Select(p => p < 0 ? T("Centred") : $"{p / 100}°"));
    }
}
