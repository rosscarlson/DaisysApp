using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// The tab: on / off and the box's connection, the profile showing (its games) and the profiles on the left; the box's
/// face in the middle, drawn as it's built (the touchscreen, then a row of buttons, two of switches, two of knobs, the
/// round knob, showing the page of the profile in use), each control showing what it does; the control picked on the right, a line per input. Click a
/// control (or press it on the box) to pick it; double-click it, or Change, to set what it does (Button2Key's window,
/// with Press a joystick button first).
/// </summary>
internal sealed class ButtonBoxView : UserControl
{
    private const double LeftWidth = 300, Cell = 96;

    private readonly ButtonBoxSettings settings;
    private readonly BoxEngine engine;
    private readonly KnobSync knob;
    private List<BoxProfile> profiles;

    private readonly ToggleButton onOff = new() { MinWidth = 70, Padding = new Thickness(12, 4, 12, 4) };
    private readonly TextBlock connection = Ui.Secondary(wrap: true), activity = Ui.Secondary(wrap: true), knobState = Ui.Secondary(wrap: true);
    private readonly ListBox profileList = new() { MaxHeight = 260 };
    private readonly Border profileCard = Ui.Card(new StackPanel());
    private readonly StackPanel face = new() { Width = Cell * BoxLayout.Columns + 32 };
    private readonly Border details = Ui.Card(new StackPanel());
    private readonly Dictionary<string, (Ellipse Hole, BoxControl Control)> holes = new();
    private string selected = BoxLayout.Controls[0].Id;
    private bool pausedForTab, filling;
    private long seenSince = Environment.TickCount64;

    public ButtonBoxView(ButtonBoxSettings settings, BoxEngine engine, KnobSync knob, List<BoxProfile> profiles)
    {
        this.settings = settings;
        this.engine = engine;
        this.knob = knob;
        this.profiles = profiles;

        // on / off, and the box
        onOff.SetResourceReference(StyleProperty, "ChipToggle");
        onOff.ToolTip = T("Off: its keys, macros and the rest aren't sent (the box's joystick buttons are its own and still work)");
        AutomationProperties.SetName(onOff, T("ButtonBox on"));
        onOff.Click += (_, _) => { settings.Enabled = onOff.IsChecked == true; settings.Save(); engine.Refresh(); ShowStatus(); };
        var look = Ui.IconButton("", "", T("Look for the box again"), engine.Link.LookAgain);
        look.Margin = new Thickness(8, 0, 0, 0);
        var onLine = new StackPanel { Orientation = Orientation.Horizontal };
        onLine.Children.Add(onOff);
        onLine.Children.Add(look);
        var status = new StackPanel();
        status.Children.Add(Ui.Header(T("ButtonBox on or off")));
        status.Children.Add(onLine);
        connection.Margin = new Thickness(0, 8, 0, 0);
        status.Children.Add(connection);
        activity.Margin = new Thickness(0, 4, 0, 0);
        status.Children.Add(activity);
        var autoSwitch = new CheckBox { Content = new TextBlock { Text = T("Switch to a game's profile when the game starts"), TextWrapping = TextWrapping.Wrap },
            IsChecked = settings.AutoSwitch, Margin = new Thickness(0, 8, 0, 0) };
        autoSwitch.Click += (_, _) => { settings.AutoSwitch = autoSwitch.IsChecked == true; settings.Save(); engine.Refresh(); };
        status.Children.Add(autoSwitch);
        // the round knob: its address, and whether it's there
        var knobLine = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var knobLabel = new TextBlock { Text = T("Knob"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        DockPanel.SetDock(knobLabel, Dock.Left);
        knobLine.Children.Add(knobLabel);
        var host = new TextBox { Text = settings.KnobHost, ToolTip = T("The knob's name or address on the network") };
        AutomationProperties.SetName(host, T("Knob address"));
        host.LostKeyboardFocus += (_, _) =>
        {
            if (host.Text.Trim() == settings.KnobHost) return;
            settings.KnobHost = host.Text.Trim();
            settings.Save();
            knob.Link.Host = settings.KnobHost;
            ShowStatus();
        };
        knobLine.Children.Add(host);
        status.Children.Add(knobLine);
        knobState.Margin = new Thickness(0, 4, 0, 0);
        status.Children.Add(knobState);

        // the profiles
        var list = new StackPanel();
        list.Children.Add(Ui.Header(T("Profiles")));
        profileList.SelectionChanged += (_, _) =>
        {
            if (filling || profileList.SelectedItem is not ListBoxItem { Tag: BoxProfile p }) return;
            Choose(p.Name);
        };
        list.Children.Add(profileList);
        var tools = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        tools.Children.Add(Ui.Spaced(Ui.Button(T("New"), () => Add(new BoxProfile { Name = BoxProfileStore.FreeName(T("New profile"), this.profiles) }))));
        tools.Children.Add(Ui.Spaced(Ui.Button(T("Copy"), () => { var c = Showing.Clone(); c.Name = BoxProfileStore.FreeName(Showing.Name, this.profiles); c.KnobTitle = null; Add(c); })));
        tools.Children.Add(Ui.Spaced(Ui.Button(T("Rename"), Rename)));
        var delete = new Button { Content = T("Delete") };
        ConfirmButton.Arm(delete, Delete, skip: null);
        tools.Children.Add(Ui.Spaced(delete));
        list.Children.Add(tools);
        // the order: the list's and the knob's
        var order = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        order.Children.Add(Ui.Spaced(Ui.IconButton("\uE74A", T("Up"), T("Earlier in the list and on the knob"), () => Move(-1))));
        order.Children.Add(Ui.Spaced(Ui.IconButton("\uE74B", T("Down"), T("Later in the list and on the knob"), () => Move(1))));
        list.Children.Add(order);

        var left = new StackPanel();
        left.Children.Add(Ui.Card(status));
        left.Children.Add(profileCard);
        left.Children.Add(Ui.Card(list));

        var faceCard = Ui.Card(face);
        faceCard.HorizontalAlignment = HorizontalAlignment.Left;
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        right.Children.Add(faceCard);
        details.Width = 340;
        details.Margin = new Thickness(12, 0, 0, 0);
        details.VerticalAlignment = VerticalAlignment.Top;
        right.Children.Add(details);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LeftWidth) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(new ScrollViewer { Content = left, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var rightScroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetColumn(rightScroll, 2);
        grid.Children.Add(rightScroll);
        Content = grid;

        Ui.Every(this, 40, Tick, shown: on => { if (on) Render(); else SetTabPause(false); });
        engine.ActiveChanged += () => { knob.Update(this.profiles); if (IsVisible) Render(); };
        engine.Link.Changed += ShowStatus;
        knob.Link.Changed += ShowStatus;
        knob.Picked += Choose;
        knob.Update(profiles);
        ShowStatus();
    }

    public IReadOnlyList<BoxProfile> Profiles => profiles;

    private BoxProfile Showing => profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles[0];

    /// <summary>Makes a profile the one in use (and showing).</summary>
    public void Choose(string name)
    {
        settings.Active = name;
        settings.Save();
        engine.Refresh();
        knob.Update(profiles);
        if (IsVisible) Render();
    }

    private void ShowStatus()
    {
        onOff.IsChecked = settings.Enabled;
        onOff.Content = settings.Enabled ? T("On") : T("Off");
        connection.Text = engine.Link.Port is { } port
            ? F("Box connected on {0} (firmware {1})", port, engine.Link.Firmware ?? "?")
            : T("Box not connected: plug its USB-C into this PC");
        knobState.Text = knob.Link.Firmware is { } fw ? F("Knob connected (firmware {0})", fw) : T("Knob not connected");
    }

    // ---- live ----

    private void Tick()
    {
        // nothing is sent while the tab is in front: press a control on the box to find it
        SetTabPause(Window.GetWindow(this)?.IsActive == true);
        if (engine.PressedSince(seenSince) is { } id && BoxLayout.ControlOf(id) is { } c)
        {
            seenSince = Environment.TickCount64;
            if (c.Id != selected) { selected = c.Id; Render(); }
        }
        foreach (var (hole, control) in holes.Values)
        {
            bool on = control.Inputs.Any(i => engine.IsLit(i.Id));
            hole.SetResourceReference(Shape.FillProperty, on ? "AccentBrush" : "WindowBrush");
        }
        activity.Text = engine.LastSent is { } sent ? F("Last sent: {0} at {1:T}", sent, engine.LastSentAt) : "";
    }

    private void SetTabPause(bool pause)
    {
        if (pause == pausedForTab) return;
        pausedForTab = pause;
        if (pause) engine.Pause(); else engine.Resume();
    }

    // ---- drawing ----

    private void Render()
    {
        FillProfiles();
        ShowProfile();
        DrawFace();
        ShowDetails();
    }

    private void FillProfiles()
    {
        filling = true;
        profileList.Items.Clear();
        foreach (var p in profiles)
        {
            var item = new ListBoxItem { Content = p.Name, Tag = p, Padding = new Thickness(6, 5, 6, 5) };
            AutomationProperties.SetName(item, p.Name);
            profileList.Items.Add(item);
            if (p == Showing) profileList.SelectedItem = item;
        }
        filling = false;
    }

    private void ShowProfile()
    {
        var p = Showing;
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = p.Name, FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = p.Name });
        s.Children.Add(new TextBlock { Text = T("Games"), Margin = new Thickness(0, 12, 0, 4) });
        s.Children.Add(Ui.ProgramList(p.Programs, () => Save(p), T("Take {0} off this profile")));
        var all = new Button { Content = T("All joystick buttons"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0),
            ToolTip = T("Every input a button of joystick 1, in order (1–44)") };
        ConfirmButton.Arm(all, () => { p.AllJoystick(); Save(p); Render(); });
        s.Children.Add(all);

        // its page on the round knob
        var onKnob = new CheckBox { Content = T("A page on the knob"), IsChecked = p.OnKnob, Margin = new Thickness(0, 16, 0, 0),
            ToolTip = T("Turn the knob to it and press to make this the profile in use") };
        onKnob.Click += (_, _) => { p.OnKnob = onKnob.IsChecked == true; Save(p); Render(); };
        s.Children.Add(onKnob);
        if (p.OnKnob)
        {
            s.Children.Add(Field(T("Name on the knob"), p.KnobTitle ?? "", p.Title, v => p.KnobTitle = v.Length > 0 ? v : null, p));
            s.Children.Add(Field(T("Line under it"), p.KnobCaption ?? "", T("e.g. Sim racing"), v => p.KnobCaption = v.Length > 0 ? v : null, p));
            var icon = Ui.Button(p.KnobIcon is { } i ? F("Icon: {0}", i) : T("Pick an icon…"), () =>
            {
                var w = new IconPickerWindow(p.KnobIcon, Ui.Brush("#1EB2E6"), Brushes.Black) { Owner = Window.GetWindow(this) };
                if (w.ShowDialog() != true) return;
                p.KnobIcon = w.Result;
                Save(p);
                Render();
            });
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            icon.Margin = new Thickness(0, 8, 0, 0);
            s.Children.Add(icon);
            if (knob.Picture(p) is { } picture)
                s.Children.Add(Round(picture, 200, new Thickness(0, 12, 0, 0)));
        }
        profileCard.Child = s;
    }

    private void DrawFace()
    {
        face.Children.Clear();
        holes.Clear();
        var p = Showing;

        // the touchscreen (the module will draw it later)
        var screen = new Border { Height = 210, Margin = new Thickness(24, 4, 24, 14), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1) };
        screen.SetResourceReference(Border.BackgroundProperty, "WindowBrush");
        screen.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
        screen.Child = Centred(T("Touchscreen"));
        face.Children.Add(screen);

        foreach (var row in BoxLayout.Controls.Chunk(BoxLayout.Columns))
        {
            var line = new UniformGrid { Columns = BoxLayout.Columns, Margin = new Thickness(0, 0, 0, 12) };
            foreach (var c in row) line.Children.Add(ControlCell(p, c));
            face.Children.Add(line);
        }

        // the round knob: the page of the profile showing (the one in use)
        var round = new Grid { Width = 170, Height = 170, Margin = new Thickness(0, 6, 0, 8), HorizontalAlignment = HorizontalAlignment.Center, ToolTip = T("The round knob") };
        var disc = new Ellipse { StrokeThickness = 6 };
        disc.SetResourceReference(Shape.FillProperty, "WindowBrush");
        disc.SetResourceReference(Shape.StrokeProperty, "CardBorderBrush");
        round.Children.Add(disc);
        if (knob.Picture(p) is { } picture) round.Children.Add(Round(picture, 158, new Thickness(0)));
        else round.Children.Add(Centred(T("Not on the knob")));
        face.Children.Add(round);
    }

    /// <summary>A knob page, round as on the knob.</summary>
    private static FrameworkElement Round(System.Windows.Media.Imaging.BitmapSource picture, double size, Thickness margin) =>
        new Image
        {
            Source = picture, Width = size, Height = size, Margin = margin, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Clip = new EllipseGeometry(new Point(size / 2, size / 2), size / 2, size / 2),
        };

    /// <summary>A labelled text box, saved as it's left (or on Enter).</summary>
    private FrameworkElement Field(string label, string value, string hint, Action<string> set, BoxProfile p)
    {
        var s = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        s.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 2) });
        var box = new TextBox { Text = value, ToolTip = hint };
        AutomationProperties.SetName(box, label);
        box.LostKeyboardFocus += (_, _) =>
        {
            if (box.Text.Trim() == value) return;
            set(box.Text.Trim());
            Save(p);
            Render();
        };
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Keyboard.ClearFocus(); };
        s.Children.Add(box);
        return s;
    }

    private static TextBlock Centred(string text)
    {
        var t = Ui.Secondary(text);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    private FrameworkElement ControlCell(BoxProfile p, BoxControl c)
    {
        double size = c.Kind switch { ControlKind.Button => 46, ControlKind.Toggle => 26, _ => 34 };
        var hole = new Ellipse { Width = size, Height = size, StrokeThickness = c.Id == selected ? 3 : 1, Margin = new Thickness(0, 0, 0, 4) };
        hole.SetResourceReference(Shape.FillProperty, "WindowBrush");
        hole.SetResourceReference(Shape.StrokeProperty, c.Id == selected ? "AccentBrush" : "CardBorderBrush");
        holes[c.Id] = (hole, c);

        var cell = new StackPanel { Width = Cell - 4, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = c.Name };
        var holeBox = new Grid { Height = 48 };
        holeBox.Children.Add(hole);
        hole.VerticalAlignment = VerticalAlignment.Center;
        cell.Children.Add(holeBox);
        foreach (var i in c.Inputs)
        {
            string prefix = i.Part switch { "Up" => "↑ ", "Down" => "↓ ", "Left" => "↺ ", "Right" => "↻ ", _ => c.Kind == ControlKind.Knob ? "● " : "" };
            var what = p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty ? Short(a) : "—";
            var t = new TextBlock { Text = prefix + what, FontSize = 10.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            if (what == "—") t.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            cell.Children.Add(t);
        }
        AutomationProperties.SetName(cell, c.Name);
        cell.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) Edit(p, c.Inputs[0]);
            else if (selected != c.Id) { selected = c.Id; DrawFace(); ShowDetails(); }
        };
        return cell;
    }

    /// <summary>What an input does, short enough for under a control: "J1 B5", or the action's summary.</summary>
    private static string Short(J2KAction a) => a.Kind == ActionKind.Joystick ? F("J{0} B{1}", a.Joystick ?? 1, a.JoyButton) : a.Summary();

    private void ShowDetails()
    {
        var p = Showing;
        var c = BoxLayout.Controls.First(x => x.Id == selected);
        var s = new StackPanel();
        s.Children.Add(Ui.Header(c.Name));
        foreach (var i in c.Inputs)
        {
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            var change = Ui.Button(T("Change…"), () => Edit(p, i));
            DockPanel.SetDock(change, Dock.Right);
            row.Children.Add(change);
            bool set = p.Inputs.TryGetValue(i.Id, out var a) && !a.IsEmpty;
            if (set)
            {
                var clear = Ui.IconButton("", "", T("Clear"), () => { p.Inputs.Remove(i.Id); Save(p); Render(); });
                clear.Margin = new Thickness(0, 0, 6, 0);
                DockPanel.SetDock(clear, Dock.Right);
                row.Children.Add(clear);
            }
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = BoxLayout.PartName(i), FontWeight = FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = set ? a!.Summary() : T("Nothing"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0) });
            row.Children.Add(text);
            s.Children.Add(row);
        }
        s.Children.Add(Ui.Note(c.Kind switch
        {
            ControlKind.Toggle => T("A switch springs back to the middle: Up and Down are each held while it's pushed."),
            ControlKind.Knob => T("Each click of a turn is a short press."),
            _ => T("Held, it's held: keys set to Repeat press again and again."),
        }, 12));
        details.Child = s;
    }

    // ---- editing ----

    private void Edit(BoxProfile p, BoxInput i)
    {
        selected = BoxLayout.ControlOf(i.Id)!.Id;
        p.Inputs.TryGetValue(i.Id, out var action);
        // a new one: the input's own joystick button; and for keys (from nothing or a joystick button) the press that
        // suits it: a button repeats while held, a knob's click taps
        action = action?.Clone() ?? new J2KAction { Kind = ActionKind.Joystick, Joystick = 1, JoyButton = BoxLayout.Inputs.ToList().FindIndex(x => x.Id == i.Id) + 1 };
        if (action.Kind == ActionKind.Joystick)
            action.Mode = BoxLayout.IsTurn(i.Id) ? PressMode.Tap : i.Id.StartsWith("Button") ? PressMode.Repeat : PressMode.Hold;
        int joysticks = engine.Link.Port != null ? engine.Link.Joysticks : 4;
        var w = new BindingWindow(BoxLayout.Describe(i.Id), action, profiles.Select(x => x.Name), joysticks: joysticks) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        if (w.Result is { } r) p.Inputs[i.Id] = r; else p.Inputs.Remove(i.Id);
        Save(p);
        Render();
    }

    private void Save(BoxProfile p)
    {
        BoxProfileStore.Save(p);
        engine.SetProfiles(profiles);
        knob.Update(profiles);
    }

    /// <summary>The profile showing, earlier (-1) or later (1) in the list and on the knob.</summary>
    private void Move(int by)
    {
        var p = Showing;
        int i = profiles.IndexOf(p), j = i + by;
        if (j < 0 || j >= profiles.Count) return;
        (profiles[i], profiles[j]) = (profiles[j], profiles[i]);
        // the order is each profile's place (saved where it changed)
        for (int k = 0; k < profiles.Count; k++)
            if (profiles[k].Order != k) { profiles[k].Order = k; BoxProfileStore.Save(profiles[k]); }
        engine.SetProfiles(profiles);
        knob.Update(profiles);
        Render();
    }

    private void Add(BoxProfile p)
    {
        p.Order = profiles.Count == 0 ? 0 : profiles.Max(x => x.Order) + 1;
        profiles.Add(p);
        profiles = BoxProfileStore.Sort(profiles);
        Save(p);
        Choose(p.Name);
    }

    private void Rename()
    {
        var p = Showing;
        var name = Ui.Prompt(this, T("Rename profile"), T("Name"), p.Name, T("Rename"));
        if (name == null || name == p.Name) return;
        name = BoxProfileStore.FreeName(name, profiles.Where(x => x != p));
        BoxProfileStore.Delete(p.Name);
        string old = p.Name;
        p.Name = name;
        // Switch profile actions follow it
        foreach (var x in profiles)
        {
            bool changed = false;
            foreach (var a in x.Inputs.Values)
                if (a.Kind == ActionKind.Profile && string.Equals(a.Profile, old, StringComparison.OrdinalIgnoreCase)) { a.Profile = name; changed = true; }
            if (changed && x != p) BoxProfileStore.Save(x);
        }
        profiles = BoxProfileStore.Sort(profiles);
        Save(p);
        Choose(name);
    }

    private void Delete()
    {
        if (profiles.Count < 2) return;
        var p = Showing;
        profiles.Remove(p);
        BoxProfileStore.Delete(p.Name);
        engine.SetProfiles(profiles);
        Choose(profiles[0].Name);
    }
}
