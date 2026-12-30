using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using DaisysApp.Shared.Widgets;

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
    private readonly TouchSync touch;
    // (since 4.33.0a) the widget page showing, as the box shows it (drawn live)
    private readonly System.Windows.Media.Imaging.WriteableBitmap preview = new(TouchPage.W, TouchPage.H, 96, 96, PixelFormats.Bgra32, null);
    // (4.33.0n) why widgets on the page showing have nothing to show (the box shows only the red error icon)
    private readonly TextBlock problemsText = new()
    {
        TextWrapping = TextWrapping.Wrap, MaxWidth = 376, Margin = new Thickness(0, -8, 0, 12), HorizontalAlignment = HorizontalAlignment.Center,
        TextAlignment = TextAlignment.Center, Foreground = Ui.Brush("#FF5040"), Visibility = Visibility.Collapsed,
    };
    // (4.33.0n) the widget group picked for a cell before its widget is (the cell, the group)
    private (int Cell, string Group)? pickGroup;
    private List<BoxProfile> profiles;

    private readonly ToggleButton onOff = new() { MinWidth = 70, Padding = new Thickness(12, 4, 12, 4) };
    private readonly TextBlock connection = new(), knobConnection = new(), activity = Ui.Secondary(wrap: true);
    // the connection settings' window, while it's open: its port lists, the knob's state there, Update the knob
    private TextBlock knobState = Ui.Secondary(wrap: true);
    private TextBlock boxFirmware = new(), knobFirmware = new();
    // (4.34.0b) the newest firmware per device ("box"/"knob"): GitHub's or the copy that came with DA, whichever is newer
    private static readonly Dictionary<string, (byte[] Image, string Version)> newest = new();
    private static DateTime firmwareChecked;
    private bool checkingFirmware;
    private bool flashing;
    private ComboBox boxPort = new(), knobVia = new();
    private Button deleteButton = new();
    private bool fillingKnob;
    private bool fillingPorts;
    /// <summary>The round knob's id in <see cref="selected"/> (the knob's functions on the right).</summary>
    private const string KnobId = "Knob";
    /// <summary>The touchscreen's id in <see cref="selected"/>; the page and button being changed.</summary>
    private const string TouchId = "Touch";
    private int touchPage, touchCell = -1;
    // (4.33.0k) which of touchPage's button's pages (0: its first)
    private int touchSub;
    private readonly ListBox profileList = new() { MinHeight = 90, MaxHeight = 300, BorderThickness = new Thickness(0) };
    private readonly Border profileCard = Ui.Card(new StackPanel());
    private readonly StackPanel face = new() { Width = Cell * BoxLayout.Columns + 32 };
    private readonly Border details = Ui.Card(new StackPanel());
    private readonly Dictionary<string, (Ellipse Hole, BoxControl Control)> holes = new();
    // live marks: a switch's arrow (▲/▼ while held), a knob's pointer (turned with it, 30° a click), each input's line
    // under its control and its row in the details, lit while it's used
    private readonly Dictionary<string, TextBlock> levers = new();
    private readonly Dictionary<string, RotateTransform> pointers = new();
    private readonly Dictionary<string, TextBlock> partLines = new();
    private readonly Dictionary<string, Border> detailRows = new();
    private string selected = BoxLayout.Controls[0].Id;
    private bool pausedForTab, filling;
    private long seenSince = Environment.TickCount64;

    public ButtonBoxView(ButtonBoxSettings settings, BoxEngine engine, KnobSync knob, TouchSync touch, List<BoxProfile> profiles)
    {
        this.settings = settings;
        this.engine = engine;
        this.knob = knob;
        this.touch = touch;
        this.profiles = profiles;

        // on / off, look again, the connections' settings; the box and the knob, connected or not
        onOff.SetResourceReference(StyleProperty, "ChipToggle");
        onOff.ToolTip = T("Off: lets go of the box and the knob (their USB ports free); the box's joystick buttons are its own and still work");
        AutomationProperties.SetName(onOff, T("ButtonBox on"));
        onOff.Click += (_, _) =>
        {
            settings.Enabled = onOff.IsChecked == true;
            settings.Save();
            // off lets go of the box and the knob (their ports free for anything else)
            engine.Link.Off = knob.Link.Off = !settings.Enabled;
            engine.Refresh();
            SyncMap();
            ShowStatus();
        };
        var look = Ui.IconButton("\uE72C", "", T("Look for the box again"), engine.Link.LookAgain);
        look.Margin = new Thickness(8, 0, 0, 0);
        var gear = Ui.IconButton("\uE713", "", T("Connection settings: the box's and the knob's ports"), OpenConnections);
        gear.Margin = new Thickness(4, 0, 0, 0);
        // (4.34.0t) the binding map widget: the switches and knobs with what they do, live, anywhere on screen
        var mapButton = Ui.IconButton("\uE765", "", T("Binding map widget: the switches and knobs with what they do in the profile in use, lit as they're used"), MakeMap);
        mapButton.Margin = new Thickness(4, 0, 0, 0);
        var head = new DockPanel();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        buttons.Children.Add(onOff);
        buttons.Children.Add(look);
        buttons.Children.Add(gear);
        buttons.Children.Add(mapButton);
        DockPanel.SetDock(buttons, Dock.Right);
        head.Children.Add(buttons);
        head.Children.Add(Ui.Header(T("ButtonBox")));
        var status = new StackPanel();
        status.Children.Add(head);
        status.Children.Add(StatusRow(T("Box"), connection, 6));
        status.Children.Add(StatusRow(T("Knob"), knobConnection, 2));
        activity.Margin = new Thickness(0, 6, 0, 0);
        status.Children.Add(activity);

        // the profiles
        var list = new StackPanel();
        list.Children.Add(Ui.Header(T("Profiles")));
        profileList.SetResourceReference(BackgroundProperty, "CardBrush");
        profileList.ItemContainerStyle = Ui.ListRow;
        profileList.SelectionChanged += (_, _) =>
        {
            if (filling || profileList.SelectedItem is not ListBoxItem { Tag: BoxProfile p }) return;
            Choose(p.Name);
        };
        list.Children.Add(profileList);
        var tools = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        tools.Children.Add(Small(T("New"), () => Add(new BoxProfile { Name = BoxProfileStore.FreeName(T("New profile"), this.profiles) })));
        tools.Children.Add(Small(T("Copy"), () => { var c = Showing.Clone(); c.Name = BoxProfileStore.FreeName(Showing.Name, this.profiles); Add(c); }));
        var delete = deleteButton = Small(T("Delete"), () => { });
        ConfirmButton.Arm(delete, Delete);
        tools.Children.Add(delete);
        // the order: the list's and the knob's
        tools.Children.Add(Small("\uE74A", () => Move(-1), T("Earlier in the list and on the knob"), icon: true));
        tools.Children.Add(Small("\uE74B", () => Move(1), T("Later in the list and on the knob"), icon: true));
        list.Children.Add(tools);
        // every profile and the box's settings in one file, to take to another PC
        var files = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        files.Children.Add(Small(T("Export…"), Export, T("Save every profile and the box's settings to one file, for another PC")));
        files.Children.Add(Small(T("Import…"), Import, T("Load profiles and the box's settings from an exported file (profiles of the same name are replaced)")));
        list.Children.Add(files);

        var left = new StackPanel();
        left.Children.Add(Ui.Card(status));
        left.Children.Add(Ui.Card(list));
        left.Children.Add(profileCard);

        var faceCard = Ui.Card(face);
        // (4.34.0t) right-click: Make Widget (Core's), the binding map
        Widget.Offer(faceCard, MakeMap);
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
        // (4.35.1h) two pages: the profiles (the box, its controls) and the Plugins Manager
        var pages = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        var profilesChip = Ui.Chip(T("Profiles"), true, T("The profiles: what each control does, the screen's pages"));
        var pluginsChip = Ui.Chip(T("Plugins"), false, T("Plugins Manager: where widgets' figures come from, and what else the box can control (Voicemeeter, …), each with its settings"));
        pages.Children.Add(profilesChip);
        pages.Children.Add(pluginsChip);
        var pluginsPage = PluginsPage();
        pluginsPage.Visibility = Visibility.Collapsed;
        void ShowPage(bool plugins)
        {
            profilesChip.IsChecked = !plugins;
            pluginsChip.IsChecked = plugins;
            grid.Visibility = plugins ? Visibility.Collapsed : Visibility.Visible;
            pluginsPage.Visibility = plugins ? Visibility.Visible : Visibility.Collapsed;
            if (plugins) ShowPlugin(); else if (IsVisible) Render();
        }
        profilesChip.Click += (_, _) => ShowPage(false);
        pluginsChip.Click += (_, _) => ShowPage(true);
        var root = new DockPanel();
        DockPanel.SetDock(pages, Dock.Top);
        root.Children.Add(pages);
        root.Children.Add(pluginsPage);
        root.Children.Add(grid);
        Content = root;

        Ui.Every(this, 40, Tick, shown: on => { touch.Live.Previewing = on; if (on) Render(); else SetTabPause(false); });
        engine.ActiveChanged += () => { SyncMap(); knob.Update(this.profiles); touch.Update(this.profiles); touchPage = touch.Shown; touchSub = touch.Sub; if (IsVisible) Render(); };
        engine.Link.Changed += ShowStatus;
        knob.Link.Changed += ShowStatus;
        knob.Picked += Choose;
        knob.ShowingChanged += ShowKnobPage;
        knob.Run += engine.Fire;
        knob.Update(profiles);
        touch.Run += engine.Fire;
        engine.PageStep += touch.Step;
        touch.FlipsChanged += () => { if (IsVisible) DrawFace(); };
        touch.ShownChanged += () => { touchPage = touch.Shown; touchSub = touch.Sub; touchCell = -1; if (IsVisible) Render(); };
        engine.Link.Changed += () => touch.Update(this.profiles);
        touch.Update(profiles);
        // (4.33.0b) another module's shortcut linked to an input, or unlinked: shown on the face
        Shared.Hotkeys.Hotkeys.Changed += () => { if (IsVisible && LinksKey() != linksShown) Render(); };
        ShowStatus();
        if (settings.MapWidget != null) OpenMap();
    }

    // (4.34.0t) the binding map widget, while it's made
    private BindingMapWidget? map;

    /// <summary>Makes the binding map widget (being edited, near this window), or edits the one there is.</summary>
    private void MakeMap()
    {
        // (4.34.0zf) made or edited from here: on for the profile in use (Enable Widget)
        if (!Showing.MapOn) { Showing.MapOn = true; Save(Showing); if (IsVisible) Render(); }
        if (map != null) { map.Showing = true; map.BeginEdit(); return; }
        var place = new BindingMapPlace();
        if (Window.GetWindow(this) is { } near)
        {
            double scale = PresentationSource.FromVisual(near)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
            place.X = (int)((near.Left + 120) * scale);
            place.Y = (int)((near.Top + 120) * scale);
        }
        settings.MapWidget = place;
        settings.Save();
        OpenMap()?.BeginEdit();
    }

    private BindingMapWidget? OpenMap()
    {
        if (settings.MapWidget is not { } place) return null;
        map = new BindingMapWidget(place, engine, () => Showing, settings.Save, DeleteMap);
        map.Show();
        map.Showing = MapShown;
        return map;
    }

    private void DeleteMap()
    {
        map?.Close();
        map = null;
        settings.MapWidget = null;
        settings.Save();
    }

    /// <summary>(4.34.0zb) The binding map shows: the box on, and the profile in use wants it.</summary>
    private bool MapShown => settings.Enabled && Showing.MapOn;

    /// <summary>(4.34.0zf) The binding map shown or hidden as the profile in use wants: after any change of profile (a
    /// game, the knob, the list here, a rename, an import), its switch, or the box on / off.</summary>
    private void SyncMap()
    {
        if (map != null && map.Showing != MapShown) map.Showing = MapShown;
    }

    /// <summary>Closes the binding map (the app closing; it opens again next time).</summary>
    public void CloseWidgets() { map?.Close(); map = null; }

    // the links shown (to redraw only when they change)
    private string linksShown = "";

    private static string LinksKey() => string.Join("\n", Shared.Hotkeys.Hotkeys.All.Where(h => Shared.Hotkeys.BoxInputs.Is(h.Value)).Select(h => h.Id + "=" + h.Value));

    /// <summary>Another module's shortcut linked to an input ("SimEffects · Volume up"), or null.</summary>

    public IReadOnlyList<BoxProfile> Profiles => profiles;

    private BoxProfile Showing => profiles.FirstOrDefault(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase)) ?? profiles[0];

    /// <summary>Makes a profile the one in use (and showing).</summary>
    public void Choose(string name)
    {
        settings.Active = name;
        settings.Save();
        SyncMap();
        engine.Refresh();
        knob.Update(profiles);
        touch.Update(profiles);
        touchPage = touch.Shown; touchSub = touch.Sub;
        touchCell = -1;
        if (IsVisible) Render();
    }

    /// <summary>Button2Key's Switch profile choice, as the box's: ButtonBox (Select profile, the screen's commands).</summary>
    private static (string, string, string) Choice => (T("ButtonBox"), T("Profile"), T("Until another profile is picked or its game starts."));

    /// <summary>"Box" or "Knob" on the left, connected or not on the right.</summary>
    private static DockPanel StatusRow(string label, TextBlock value, double top)
    {
        var row = new DockPanel { Margin = new Thickness(0, top, 0, 0) };
        var name = new TextBlock { Text = label };
        DockPanel.SetDock(name, Dock.Left);
        row.Children.Add(name);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.TextAlignment = TextAlignment.Right;
        row.Children.Add(value);
        return row;
    }

    // ---- firmware (4.33.0g) ----

    /// <summary>"Firmware 2.6 · 2.7 available" and its buttons: Check again, Download (the newest of GitHub's and the copy
    /// that came with DA) and From a file.</summary>
    private DockPanel FirmwareRow(bool box)
    {
        var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        string what = box ? T("the box") : T("the knob");
        var check = Ui.IconButton("\uE72C", "", T("Check for new firmware"), () => _ = CheckFirmware(force: true));
        AutomationProperties.SetName(check, box ? T("Check for new box firmware") : T("Check for new knob firmware"));
        check.Margin = new Thickness(0, 0, 6, 0);
        var download = Ui.IconButton("\uE896", "", F("Flash {0} with its newest firmware (GitHub's, or the copy that came with this version if that's newer)", what),
            () => _ = Flash(box, fromFile: false));
        var file = Ui.IconButton("\uE8E5", "", F("Flash {0} with a firmware file (.bin) from this PC", what), () => _ = Flash(box, fromFile: true));
        AutomationProperties.SetName(download, box ? T("Download box firmware") : T("Download knob firmware"));
        AutomationProperties.SetName(file, box ? T("Box firmware from a file") : T("Knob firmware from a file"));
        file.Margin = new Thickness(6, 0, 0, 0);
        DockPanel.SetDock(file, Dock.Right);
        DockPanel.SetDock(download, Dock.Right);
        row.Children.Add(file);
        row.Children.Add(download);
        DockPanel.SetDock(check, Dock.Right);
        row.Children.Add(check);
        // a new line each time the window opens (the last window's still holds the old one: WPF refuses to move it)
        var text = new TextBlock { Text = (box ? boxFirmware : knobFirmware).Text };
        if (box) boxFirmware = text; else knobFirmware = text;
        text.VerticalAlignment = VerticalAlignment.Center;
        ShowFirmware(text, box ? engine.Link.Firmware : knob.Link.Firmware, box ? "box" : "knob");
        row.Children.Add(text);
        return row;
    }

    /// <summary>Looks for new firmware for both (on opening the gear's window at most every 30 minutes; Check again: now).</summary>
    private async Task CheckFirmware(bool force)
    {
        if (checkingFirmware || (!force && newest.Count > 0 && DateTime.UtcNow - firmwareChecked < TimeSpan.FromMinutes(30))) return;
        checkingFirmware = true;
        ShowStatus();
        try
        {
            foreach (var device in new[] { "box", "knob" })
                if (await Newest(device) is { } found) newest[device] = found;
            firmwareChecked = DateTime.UtcNow;
        }
        finally { checkingFirmware = false; ShowStatus(); }
    }

    /// <summary>The newer of GitHub's firmware for the device and the copy that came with DA (null: neither there).</summary>
    private async Task<(byte[] Image, string Version)?> Newest(string device)
    {
        (byte[] Image, string Version)? best = null;
        string url = $"{settings.FirmwareSource.TrimEnd('/')}/{device}.bin";
        try
        {
            using var http = Shared.Network.Http.Client(60);
            var image = await http.GetByteArrayAsync(url);
            if (EspFlasher.Identify(image) is { } id && id.Device == device) best = (image, id.Version);
            else Logging.Log.For("ButtonBox").Warn($"Firmware download {url}: not this device's firmware");
        }
        catch (Exception ex) { Logging.Log.For("ButtonBox").Warn($"Firmware download {url}: {ex.Message}"); }
        try
        {
            string bundled = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(EspFlasher).Assembly.Location)!, "Firmware", device + ".bin");
            if (System.IO.File.Exists(bundled))
            {
                var copy = await System.IO.File.ReadAllBytesAsync(bundled);
                if (EspFlasher.Identify(copy) is { } id && id.Device == device && (best == null || Newer(id.Version, best.Value.Version))) best = (copy, id.Version);
            }
        }
        catch (Exception ex) { Logging.Log.For("ButtonBox").Warn($"Bundled {device} firmware: {ex.Message}"); }
        return best;
    }

    private static bool Newer(string a, string b) =>
        Version.TryParse(a, out var x) && Version.TryParse(b, out var y) ? x > y : string.CompareOrdinal(a, b) > 0;

    /// <summary>"Firmware 2.6", then " · 2.7 available" / " · up to date" / " · checking…" (bold when there's new firmware).</summary>
    private void ShowFirmware(TextBlock text, string? now, string device)
    {
        string line = now is { } n ? F("Firmware {0}", n) : T("Firmware: not connected");
        bool available = false;
        if (checkingFirmware) line += " · " + T("checking…");
        else if (newest.TryGetValue(device, out var latest))
        {
            available = now != null && Newer(latest.Version, now);
            line += " · " + (available ? F("{0} available", latest.Version) : now != null ? T("up to date") : F("newest {0}", latest.Version));
        }
        text.Text = line;
        text.FontWeight = available ? FontWeights.SemiBold : FontWeights.Normal;
        text.SetResourceReference(TextBlock.ForegroundProperty, available ? "AccentBrush" : "TextSecondaryBrush");
    }

    /// <summary>Gets the firmware (downloaded, or a file picked), checks it's for this device, asks, and flashes it: over
    /// USB (<see cref="EspFlasher"/>, the links let go meanwhile), or the knob on WiFi through its /update.</summary>
    private async Task Flash(bool box, bool fromFile)
    {
        if (flashing) return;
        var owner = Window.GetWindow(boxPort) ?? Window.GetWindow(this);
        string device = box ? "box" : "knob", name = box ? T("ButtonBox") : T("Knob");
        byte[]? image;
        if (fromFile)
        {
            var pick = new Microsoft.Win32.OpenFileDialog { Title = F("{0} firmware", name), Filter = T("Firmware") + " (*.bin)|*.bin|" + T("All files") + "|*.*" };
            if (pick.ShowDialog(owner) != true) return;
            try { image = await System.IO.File.ReadAllBytesAsync(pick.FileName); }
            catch (Exception ex) { Message(owner, ex.Message); return; }
        }
        else
        {
            var found = await Newest(device);
            if (found == null) { Message(owner, T("Couldn't download it, and no copy came with this version of Daisy's App")); return; }
            newest[device] = found.Value;
            ShowStatus();
            image = found.Value.Image;
        }
        if (EspFlasher.Identify(image) is not { } id) { Message(owner, T("That isn't firmware for the ButtonBox or its knob (an ESP32-S3 app)")); return; }
        if (id.Device != device) { Message(owner, F("That's the {0}'s firmware, not the {1}'s", id.Device == "box" ? T("box") : T("knob"), box ? T("box") : T("knob"))); return; }
        string now = (box ? engine.Link.Firmware : knob.Link.Firmware) ?? T("not connected");
        bool wifi = !box && settings.KnobOnNetwork;
        if (!Ask(owner, F("Flash the {0} with firmware {1}? Now: {2}.\n\n{3}", name, id.Version, now,
            wifi ? T("It's sent over WiFi; the knob restarts with it.") : T("Keep it plugged in until it's done (about a minute); it restarts with it.")))) return;

        flashing = true;
        try
        {
            if (wifi)
            {
                knobState.Text = T("Updating the knob…");
                knobState.Text = await knob.UpdateFirmware(image, id.Version);
                return;
            }
            // its port: the connected one, else the one set, else the only one there
            string? port = box
                ? engine.Link.Port ?? (settings.BoxPort is { Length: > 0 } b ? b : Shared.SerialPorts.OfVendor(EspFlasher.Espressif)
                    .Where(p => !p.HardwareId.Contains("PID_1001", StringComparison.OrdinalIgnoreCase)).Select(p => p.Port).SingleOrDefault())
                : (knob.Link.Where is { } w && w.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ? w
                    : settings.KnobPort is { Length: > 0 } k ? k : EspFlasher.JtagPorts() is { Count: 1 } one ? one[0] : null);
            if (port == null) { Message(owner, F("The {0} isn't connected: plug it in (or set its port above) and try again", box ? T("box") : T("knob"))); return; }
            await FlashOverUsb(owner, name, port, box, image, id.Version);
        }
        finally { flashing = false; }
    }

    /// <summary>A small window with what's happening and a bar, while <see cref="EspFlasher.Flash"/> runs.</summary>
    private async Task FlashOverUsb(Window? owner, string name, string port, bool box, byte[] image, string version)
    {
        var log = Logging.Log.For("ButtonBox");
        var text = new TextBlock { Text = T("Starting…"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
        var bar = new ProgressBar { Height = 8, Maximum = 1 };
        var done = new Button { Content = T("Close"), MinWidth = 80, Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0), IsEnabled = false, IsCancel = true };
        var w = new Window
        {
            Title = F("Flashing the {0} ({1})", name, version), Width = 400, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Owner = owner,
            Content = new StackPanel { Margin = new Thickness(20), Children = { text, bar, done } },
        };
        w.SetResourceReference(BackgroundProperty, "WindowBrush");
        w.SetResourceReference(ForegroundProperty, "TextBrush");
        w.SourceInitialized += (_, _) => Theming.ThemeManager.ApplyTitleBar(w);
        bool running = true;
        w.Closing += (_, e) => e.Cancel = running;
        done.Click += (_, _) => w.Close();
        w.Show();

        // the links let go of the ports meanwhile
        engine.Link.Off = knob.Link.Off = true;
        log.Info($"Flashing the {(box ? "box" : "knob")} on {port} with {version} ({image.Length} bytes)");
        try
        {
            await Task.Run(() => EspFlasher.Flash(port, box, image, (what, f) => Dispatcher.BeginInvoke(() => { text.Text = what; bar.Value = f; })));
            log.Info($"Flashed the {(box ? "box" : "knob")} with {version}");
            text.Text = F("Done: the {0} restarts with firmware {1}", name, version);
            bar.Value = 1;
        }
        catch (Exception ex)
        {
            log.Warn($"Flashing the {(box ? "box" : "knob")} on {port}: {ex.Message}");
            text.Text = F("It didn't flash: {0}", ex.Message);
            text.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
        }
        finally
        {
            running = false;
            done.IsEnabled = true;
            engine.Link.Off = knob.Link.Off = !settings.Enabled;
            ShowStatus();
        }
    }

    private static void Message(Window? owner, string text) =>
        MessageBox.Show(owner!, text, T("ButtonBox firmware"), MessageBoxButton.OK, MessageBoxImage.Warning);

    private static bool Ask(Window? owner, string text) =>
        MessageBox.Show(owner!, text, T("ButtonBox firmware"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>The games list's Add a running program… as Select App (returned; null: not found).</summary>
    private static Button? RenamePick(DependencyObject list)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(list).OfType<DependencyObject>())
        {
            if (child is Button { Content: string text } b && text == T("Add a running program…")) { b.Content = T("Select App"); return b; }
            if (RenamePick(child) is { } found) return found;
        }
        return null;
    }

    /// <summary>The connections' settings: the box's port, the knob's (USB or the network, with its address and Search),
    /// and Update the knob over the network.</summary>
    private void OpenConnections()
    {
        var w = new Window
        {
            Title = T("ButtonBox connections"), Width = 420, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Owner = Window.GetWindow(this),
        };
        w.SetResourceReference(BackgroundProperty, "WindowBrush");
        w.SetResourceReference(ForegroundProperty, "TextBrush");
        w.SourceInitialized += (_, _) => Theming.ThemeManager.ApplyTitleBar(w);
        var s = new StackPanel { Margin = new Thickness(20) };

        boxPort = new ComboBox { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = T("The box's USB port (Automatic: every Espressif one is asked)") };
        AutomationProperties.SetName(boxPort, T("Box port"));
        FillPorts();
        boxPort.DropDownOpened += (_, _) => FillPorts();
        boxPort.SelectionChanged += (_, _) =>
        {
            if (fillingPorts || boxPort.SelectedItem is not ComboBoxItem { Tag: string port }) return;
            settings.BoxPort = port;
            settings.Save();
            engine.Link.Preferred = port;
        };
        s.Children.Add(new TextBlock { Text = T("Box"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        s.Children.Add(boxPort);
        s.Children.Add(FirmwareRow(box: true));

        knobVia = new ComboBox { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = T("How the knob is connected: its USB cable (Automatic: every Espressif one is asked), or the network") };
        AutomationProperties.SetName(knobVia, T("Knob connection"));
        s.Children.Add(new TextBlock { Text = T("Knob"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 4) });
        s.Children.Add(knobVia);
        var netLine = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var host = new TextBox { Text = settings.KnobHost, ToolTip = T("The knob's name or address on the network") };
        AutomationProperties.SetName(host, T("Knob address"));
        host.LostKeyboardFocus += (_, _) =>
        {
            if (host.Text.Trim() == settings.KnobHost) return;
            settings.KnobHost = host.Text.Trim();
            settings.Save();
            if (settings.KnobOnNetwork) knob.Link.Host = settings.KnobHost;
            ShowStatus();
        };
        var search = Small(T("Search"), () => { }, T("Looks for the knob on this PC's networks"));
        search.Margin = new Thickness(6, 0, 0, 0);
        search.Click += async (_, _) =>
        {
            search.IsEnabled = false;
            knobState.Text = T("Looking for the knob…");
            var found = await KnobLink.Search();
            search.IsEnabled = true;
            if (found.Count == 0) { knobState.Text = T("No knob found: is it on the same WiFi as this PC?"); return; }
            if (found.Count == 1) { UseKnob(found[0]); host.Text = found[0]; return; }
            var menu = new ContextMenu { PlacementTarget = search };
            foreach (var ip in found)
            {
                var item = new MenuItem { Header = ip };
                item.Click += (_, _) => { UseKnob(ip); host.Text = ip; };
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
            knobState.Text = F("{0} knobs found: pick one", found.Count);
        };
        DockPanel.SetDock(search, Dock.Right);
        netLine.Children.Add(search);
        netLine.Children.Add(host);
        s.Children.Add(netLine);
        knobState = Ui.Secondary(wrap: true);
        knobState.Margin = new Thickness(0, 6, 0, 0);
        s.Children.Add(knobState);
        s.Children.Add(FirmwareRow(box: false));
        _ = CheckFirmware(force: false);
        // which way turning the round knob goes through its pages (firmware 1.3)
        var reverse = new CheckBox { Content = T("Invert Knob"), IsChecked = settings.KnobReverse, Margin = new Thickness(0, 10, 0, 0),
            ToolTip = T("Which way turning the round knob goes through its pages") };
        reverse.Click += (_, _) => { settings.KnobReverse = reverse.IsChecked == true; settings.Save(); knob.Resend(); };
        s.Children.Add(reverse);
        void ShowVia() => netLine.Visibility = settings.KnobOnNetwork ? Visibility.Visible : Visibility.Collapsed;
        FillKnob();
        ShowVia();
        knobVia.DropDownOpened += (_, _) => FillKnob();
        knobVia.SelectionChanged += (_, _) =>
        {
            if (fillingKnob || knobVia.SelectedItem is not ComboBoxItem { Tag: string via }) return;
            settings.KnobOnNetwork = via == "net";
            if (via != "net") settings.KnobPort = via;
            settings.Save();
            knob.Link.Usb = settings.KnobPort;
            knob.Link.Host = settings.KnobOnNetwork ? settings.KnobHost : "";
            ShowVia();
            ShowStatus();
        };
        var close = new Button { Content = T("Close"), IsCancel = true, IsDefault = true, MinWidth = 80, Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        s.Children.Add(close);
        w.Content = s;
        ShowStatus();
        w.ShowDialog();
    }

    // (4.35.1h) the Plugins Manager: the list, and the picked plugin's page
    private readonly ListBox pluginList = new() { BorderThickness = new Thickness(0) };
    private readonly Border pluginCard = Ui.Card(new StackPanel());
    private string pluginShown = "voicemeeter";

    private FrameworkElement PluginsPage()
    {
        var list = new StackPanel();
        list.Children.Add(Ui.Header(T("Plugins")));
        list.Children.Add(Ui.Note(T("Display plugins give widgets for the box's screen; control plugins give commands for its buttons and knobs (Plugin command)."), new Thickness(0, 0, 0, 8)));
        pluginList.SetResourceReference(BackgroundProperty, "CardBrush");
        pluginList.ItemContainerStyle = Ui.ListRow;
        foreach (var type in new[] { PluginType.Control, PluginType.Display })
        {
            pluginList.Items.Add(new ListBoxItem { Content = Ui.Secondary(type == PluginType.Control ? T("Control") : T("Display")), IsEnabled = false, Focusable = false });
            foreach (var p in BoxPlugins.All.Where(x => x.Type == type))
                pluginList.Items.Add(new ListBoxItem { Content = PluginRow(p), Tag = p });
        }
        pluginList.SelectionChanged += (_, _) =>
        {
            if (pluginList.SelectedItem is not ListBoxItem { Tag: BoxPlugin p }) return;
            pluginShown = p.Id;
            ShowPlugin();
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LeftWidth) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(new ScrollViewer { Content = Ui.Card(list), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        pluginCard.MaxWidth = 620;
        pluginCard.HorizontalAlignment = HorizontalAlignment.Left;
        pluginCard.VerticalAlignment = VerticalAlignment.Top;
        var right = new ScrollViewer { Content = pluginCard, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        return grid;
    }

    private static FrameworkElement PluginRow(BoxPlugin p)
    {
        var row = new DockPanel { Margin = new Thickness(2, 3, 2, 3) };
        var icon = Ui.Icon(p.Glyph, 16);
        icon.Margin = new Thickness(0, 0, 10, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(icon);
        var state = Ui.Secondary(p.Enabled ? T("On") : T("Off"));
        state.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(state, Dock.Right);
        row.Children.Add(state);
        row.Children.Add(new TextBlock { Text = p.Name, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    /// <summary>The picked plugin's page: its name, on / off, what it is, its widgets, its own settings.</summary>
    private void ShowPlugin()
    {
        var p = BoxPlugins.All.FirstOrDefault(x => x.Id == pluginShown) ?? BoxPlugins.All[0];
        foreach (ListBoxItem item in pluginList.Items)
            if (item.Tag == p && pluginList.SelectedItem != item) { pluginList.SelectedItem = item; return; }
        var s = new StackPanel();
        var onChip = Ui.Chip(p.Enabled ? T("On") : T("Off"), p.Enabled, p.Type == PluginType.Control
            ? T("Off: its commands aren't offered, and inputs set to them do nothing") : T("Off: its widgets aren't offered for the screen (ones already placed stay)"));
        onChip.Margin = new Thickness(0);
        onChip.MinWidth = 60;
        AutomationProperties.SetName(onChip, F("{0} on", p.Name));
        Ui.OnToggle(onChip, on =>
        {
            settings.PluginsOff.RemoveAll(x => x.Equals(p.Id, StringComparison.OrdinalIgnoreCase));
            if (!on) settings.PluginsOff.Add(p.Id);
            settings.Save();
            onChip.Content = on ? T("On") : T("Off");
            foreach (ListBoxItem item in pluginList.Items) if (item.Tag == p) item.Content = PluginRow(p);
        });
        s.Children.Add(Ui.HeaderRow(p.Name, onChip));
        s.Children.Add(Ui.Secondary(p.Type == PluginType.Control ? T("Control plugin") : T("Display plugin")));
        s.Children.Add(Ui.Note(p.About, 8));
        if (p.WidgetGroup is { } g)
        {
            var widgets = WidgetCatalog.All.Where(k => k.Group == g).Select(k => k.Name).ToList();
            if (widgets.Count > 0) s.Children.Add(Ui.Note(F("Widgets ({0}): {1}", widgets.Count, string.Join(", ", widgets)), 8));
        }
        p.BuildPage(s);
        pluginCard.Child = s;
    }

    private void UseKnob(string address)
    {
        settings.KnobHost = address;
        settings.Save();
        if (settings.KnobOnNetwork) knob.Link.Host = address;
        knobState.Text = F("Knob found at {0}", address);
    }

    /// <summary>The knob's ways: USB (Automatic, or a COM port), or the network.</summary>
    private void FillKnob()
    {
        fillingKnob = true;
        knobVia.Items.Clear();
        knobVia.Items.Add(new ComboBoxItem { Content = T("USB: Automatic"), Tag = "" });
        var ports = SerialPorts.List();
        if (settings.KnobPort.Length > 0 && !ports.Any(p => p.Port == settings.KnobPort)) ports.Add(new SerialPorts.Info(settings.KnobPort, ""));
        foreach (var p in ports) knobVia.Items.Add(new ComboBoxItem { Content = "USB: " + p.Display, Tag = p.Port });
        knobVia.Items.Add(new ComboBoxItem { Content = T("Network (WiFi)"), Tag = "net" });
        string now = settings.KnobOnNetwork ? "net" : settings.KnobPort;
        knobVia.SelectedItem = knobVia.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == now) ?? knobVia.Items[0];
        fillingKnob = false;
    }

    /// <summary>The box's port list: Automatic, then every COM port there is.</summary>
    private void FillPorts()
    {
        fillingPorts = true;
        boxPort.Items.Clear();
        boxPort.Items.Add(new ComboBoxItem { Content = T("Automatic"), Tag = "" });
        var ports = SerialPorts.List();
        if (settings.BoxPort.Length > 0 && !ports.Any(p => p.Port == settings.BoxPort)) ports.Add(new SerialPorts.Info(settings.BoxPort, ""));
        foreach (var p in ports) boxPort.Items.Add(new ComboBoxItem { Content = p.Display, Tag = p.Port });
        boxPort.SelectedItem = boxPort.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == settings.BoxPort) ?? boxPort.Items[0];
        fillingPorts = false;
    }

    private void ShowStatus()
    {
        onOff.IsChecked = settings.Enabled;
        onOff.Content = settings.Enabled ? T("On") : T("Off");
        // (4.35.1) the green ButtonBox bubble in the title bar while it's on
        DaisysApp.Shell.TitleBadges.Set("ButtonBox", settings.Enabled ? "ButtonBox" : null, T("ButtonBox is on"));
        string none = settings.Enabled ? T("Disconnected") : T("Off");
        connection.Text = engine.Link.Port is { } port ? F("Connected: {0} ({1})", port, engine.Link.Firmware ?? "?") : none;
        connection.ToolTip = engine.Link.Port != null ? null : engine.Link.Problem ?? T("Plug its USB-C into this PC");
        knobConnection.Text = knob.Link.Firmware is { } fw ? F("Connected: {0} ({1})", knob.Link.Where ?? "?", fw) : none;
        knobConnection.ToolTip = knob.Link.Firmware != null ? null
            : settings.KnobOnNetwork ? F("Not at {0}: Search finds it (the gear)", settings.KnobHost)
            : knob.Link.Problem ?? T("Plug its USB-C into this PC");
        foreach (var t in new[] { connection, knobConnection })
            t.SetResourceReference(TextBlock.ForegroundProperty, t.Text == none ? "TextSecondaryBrush" : "TextBrush");
        ShowFirmware(boxFirmware, engine.Link.Firmware, "box");
        ShowFirmware(knobFirmware, knob.Link.Firmware, "knob");
        if (knobState.Text.Length == 0 && settings.KnobOnNetwork && knob.Link.Firmware == null) knobState.Text = F("Not at {0}: Search finds it", settings.KnobHost);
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
            // a knob's hole fills for its press (a turn moves its pointer); a button's or switch's while held
            bool on = control.Kind == ControlKind.Knob ? engine.IsLit(control.Id + "Press") : control.Inputs.Any(i => engine.IsLit(i.Id));
            hole.SetResourceReference(Shape.FillProperty, on ? "AccentBrush" : "WindowBrush");
            if (levers.TryGetValue(control.Id, out var lever))
                lever.Text = engine.IsLit(control.Id + "Up") ? "\u25B2" : engine.IsLit(control.Id + "Down") ? "\u25BC" : "";
            if (pointers.TryGetValue(control.Id, out var pointer)) pointer.Angle = engine.Detents(control.Id) * 30;
        }
        foreach (var (input, line) in partLines) Light(line, engine.IsLit(input));
        foreach (var (input, row) in detailRows)
        {
            if (engine.IsLit(input)) row.SetResourceReference(Border.BackgroundProperty, "RowSelectedBrush");
            else row.Background = Brushes.Transparent;
        }
        activity.Text = engine.LastSent is { } sent ? F("Last sent: {0} at {1:T}", sent, engine.LastSentAt) : "";
        touch.Live.UpdatePreview(preview);
        string problems = string.Join("\n", touch.Live.Problems.Select(x => "\u26A0 " + x));
        if (problemsText.Text != problems)
        {
            problemsText.Text = problems;
            problemsText.Visibility = problems.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    /// <summary>An input's line under its control: bold in the accent colour while it's used.</summary>
    private static void Light(TextBlock t, bool on)
    {
        if (t.Tag is not string rest) return;
        t.FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
        t.SetResourceReference(TextBlock.ForegroundProperty, on ? "AccentBrush" : rest);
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
        linksShown = LinksKey();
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
            var item = new ListBoxItem { Content = ProfileRow(p), Tag = p, Padding = new Thickness(6, 3, 6, 3) };
            AutomationProperties.SetName(item, p.Name);
            profileList.Items.Add(item);
            if (p == Showing) profileList.SelectedItem = item;
        }
        filling = false;
    }

    /// <summary>(4.34.0zh) A profile in the list: its knob icon (click it to choose one; dashed when it has none) and its name.</summary>
    private FrameworkElement ProfileRow(BoxProfile p)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var face = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(5), Background = Brushes.Black };
        if (IconLibrary.GeometryOf(p.KnobIcon) is { } g && !g.IsEmpty())
            face.Child = new Viewbox { Width = 18, Height = 18, Child = new System.Windows.Shapes.Path { Data = g, Fill = Ui.Brush("#1EB2E6"), Width = 24, Height = 24 } };
        else
        {
            face.Background = Brushes.Transparent;
            var dashes = new System.Windows.Shapes.Rectangle { StrokeDashArray = new DoubleCollection { 2, 2 }, StrokeThickness = 1, RadiusX = 5, RadiusY = 5 };
            dashes.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "TextSecondaryBrush");
            face.Child = dashes;
        }
        var tile = new Button { Content = face, Padding = new Thickness(0), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Focusable = true,
            Template = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) },
            ToolTip = T("Its icon on the knob: click to choose one") };
        AutomationProperties.SetName(tile, F("Icon for {0}", p.Name));
        tile.Click += (_, _) =>
        {
            var w = new IconPickerWindow(p.KnobIcon, Ui.Brush("#1EB2E6"), Brushes.Black) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() != true) return;
            p.KnobIcon = w.Result;
            Save(p);
            Render();
        };
        row.Children.Add(tile);
        row.Children.Add(new TextBlock { Text = p.Name, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    /// <summary>(4.34.0zb) Whether the binding map widget shows while this profile is in use.</summary>
    private FrameworkElement MapToggle(BoxProfile p)
    {
        // (the app's on/off chip, as the tab's On / Off; 4.34.0zc: a 4 × 4 grid drawn in it, its colour the chip's text)
        var grid = new UniformGrid { Rows = 4, Columns = 4, Width = 17, Height = 17 };
        for (int k = 0; k < 16; k++)
        {
            var dot = new Rectangle { Margin = new Thickness(1.1) };
            dot.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Control.Foreground))
                { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(System.Windows.Controls.Primitives.ToggleButton), 1) });
            grid.Children.Add(dot);
        }
        var t = Ui.Chip("", p.MapOn, T("Enable Widget"));
        t.Content = grid;
        t.Padding = new Thickness(10, 4, 10, 4);
        t.Margin = new Thickness(8, 0, 0, 0);
        t.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(t, "Map widget");
        Ui.OnToggle(t, on =>
        {
            if (p.MapOn == on) return;
            p.MapOn = on;
            Save(p);
            SyncMap();
        });
        return t;
    }

    /// <summary>(4.35.1a) System is the default: a game's profile goes back to it once the game stops.</summary>
    private FrameworkElement DefaultToggle()
    {
        // (the chip as Enable Widget's; a home drawn in it, its colour the chip's text)
        var home = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"),
            Stretch = Stretch.Uniform, Width = 17, Height = 17,
        };
        home.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Control.Foreground))
            { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(System.Windows.Controls.Primitives.ToggleButton), 1) });
        var t = Ui.Chip("", settings.SystemWhenGameStops, T("Default profile: back to System when the game that picked a profile stops (not if you picked one yourself since)"));
        t.Content = home;
        t.Padding = new Thickness(10, 4, 10, 4);
        t.Margin = new Thickness(8, 0, 0, 0);
        t.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(t, "System default");
        Ui.OnToggle(t, on =>
        {
            if (settings.SystemWhenGameStops == on) return;
            settings.SystemWhenGameStops = on;
            settings.Save();
        });
        return t;
    }

    private void ShowProfile()
    {
        var p = Showing;
        var s = new StackPanel();
        deleteButton.IsEnabled = !p.IsSystem && profiles.Count > 1;
        if (p.IsSystem)
        {
            s.Children.Add(Ui.Header(p.Name));
            var mapChip = MapToggle(p);
            mapChip.Margin = new Thickness(0);
            // (4.35.1a) beside it: back to System once the game that picked a profile stops
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            row.Children.Add(mapChip);
            row.Children.Add(DefaultToggle());
            s.Children.Add(row);
        }
        else
        {
        // its name, which is also its name on the knob (renamed as the box is left)
        s.Children.Add(Field(T("Profile"), p.Name, T("Its name, here and on the knob"), v => { if (v.Length > 0) Rename(p, v); }, p, top: 0));
        s.Children.Add(new TextBlock { Text = T("Games"), Margin = new Thickness(0, 12, 0, 4) });
        var games = Ui.ProgramList(p.Programs, () => Save(p), T("Take {0} off this profile"));
        // (4.33.0e) All2Joy right of Select App: every switch and knob a joystick button, in order
        if (RenamePick(games) is { Parent: Panel parent } pick)
        {
            int at = parent.Children.IndexOf(pick);
            parent.Children.Remove(pick);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = pick.Margin };
            pick.Margin = new Thickness(0);
            var all = new Button { Content = "All2Joy", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(8, 0, 0, 0),
                ToolTip = T("Every switch and knob a button of the box's joystick, in the face's order (1–40), in place of what they do now; the Page buttons stay the screen's") };
            AutomationProperties.SetName(all, "All2Joy");
            ConfirmButton.Arm(all, () => { p.AllJoystick(); Save(p); Render(); });
            row.Children.Add(pick);
            row.Children.Add(all);
            row.Children.Add(MapToggle(p));
            parent.Children.Insert(at, row);
        }
        s.Children.Add(games);
        }

        // its page on the round knob (every profile has one): click it for its icon
        if (knob.Picture(p) is { } picture)
        {
            var page = Round(picture, 200, new Thickness(0, 16, 0, 0));
            page.Cursor = Cursors.Hand;
            page.ToolTip = T("Its page on the knob: click to choose its icon");
            AutomationProperties.SetName(page, T("Knob page icon"));
            page.MouseLeftButtonUp += (_, _) =>
            {
                var w = new IconPickerWindow(p.KnobIcon, Ui.Brush("#1EB2E6"), Brushes.Black) { Owner = Window.GetWindow(this) };
                if (w.ShowDialog() != true) return;
                p.KnobIcon = w.Result;
                Save(p);
                Render();
            };
            s.Children.Add(page);
        }
        profileCard.Child = s;
    }

    private void DrawFace()
    {
        face.Children.Clear();
        holes.Clear();
        levers.Clear();
        pointers.Clear();
        partLines.Clear();
        var p = Showing;

        face.Children.Add(TouchFace());
        face.Children.Add(problemsText);

        foreach (var row in BoxLayout.Controls.Chunk(BoxLayout.Columns))
        {
            var line = new UniformGrid { Columns = BoxLayout.Columns, Margin = new Thickness(0, 0, 0, 12) };
            foreach (var c in row) line.Children.Add(ControlCell(p, c));
            face.Children.Add(line);
        }

        // the round knob: the page of the profile showing (the one in use)
        var round = new Grid { Width = 170, Height = 170, Margin = new Thickness(0, 6, 0, 8), HorizontalAlignment = HorizontalAlignment.Center,
            ToolTip = T("The round knob: click for what it does in this profile"), Cursor = Cursors.Hand, Background = Brushes.Transparent };
        var disc = new Ellipse { StrokeThickness = selected == KnobId ? 4 : 6 };
        disc.SetResourceReference(Shape.FillProperty, "WindowBrush");
        disc.SetResourceReference(Shape.StrokeProperty, selected == KnobId ? "AccentBrush" : "CardBorderBrush");
        round.MouseLeftButtonDown += (_, _) => { selected = KnobId; DrawFace(); ShowDetails(); };
        round.Children.Add(disc);
        // (4.34.0zf) the page the real knob is turned to (firmware 2.0), as it is on the knob; else the profile's
        if ((knob.ShowingPicture() ?? knob.Picture(p)) is { } picture) round.Children.Add(Round(picture, 158, new Thickness(0)));
        roundFace = round;
        face.Children.Add(round);
    }

    // (4.34.0zf) the face's round knob, to show the page the real one is turned to
    private Grid? roundFace;

    private void ShowKnobPage()
    {
        if (roundFace == null) return;
        while (roundFace.Children.Count > 1) roundFace.Children.RemoveAt(1);
        if ((knob.ShowingPicture() ?? knob.Picture(Showing)) is { } picture) roundFace.Children.Add(Round(picture, 158, new Thickness(0)));
    }

    /// <summary>The screen as it is on the box: the page being changed (the one showing there), live; click a cell for
    /// its widget (or to place one).</summary>
    private FrameworkElement TouchFace()
    {
        const double w = 368, h = w * TouchPage.H / TouchPage.W;
        var p = Showing;
        if (touchPage >= BoxProfile.PageCount) touchPage = 0;
        var box = new Grid { Width = w + 8, Height = h + 8, Margin = new Thickness(0, 4, 0, 14), HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = Cursors.Hand, ToolTip = T("The screen: click a widget to change it, or an empty cell to add one") };
        var frame = new Border { CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(selected == TouchId ? 3 : 1), Background = Brushes.Black };
        frame.SetResourceReference(Border.BorderBrushProperty, selected == TouchId ? "AccentBrush" : "CardBorderBrush");
        box.Children.Add(frame);
        var canvas = new Canvas { Width = w, Height = h, ClipToBounds = true, Background = Brushes.Transparent };
        double k = w / TouchPage.W;
        {
            var screen = p.Page(touchPage, touchSub);
            canvas.Children.Add(new Image { Source = preview, Width = w, Height = h });
            // the grid's empty cells, outlined (only here, not on the box)
            for (int row = 0; row < screen.Rows; row++)
                for (int col = 0; col < screen.Columns; col++)
                {
                    if (screen.At(col, row) != null) continue;
                    var r = WidgetCatalog.Cell(screen, col, row);
                    var cell = new Rectangle { Width = r.Width * k, Height = r.Height * k, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 }, RadiusX = 4, RadiusY = 4 };
                    cell.SetResourceReference(Shape.StrokeProperty, "CardBorderBrush");
                    Canvas.SetLeft(cell, r.X * k);
                    Canvas.SetTop(cell, r.Y * k);
                    canvas.Children.Add(cell);
                }
            if (selected == TouchId && touchCell >= 0)
            {
                int col = touchCell % screen.Columns, row = touchCell / screen.Columns;
                var r = screen.At(col, row) is { } wd ? WidgetCatalog.Area(screen, wd) : WidgetCatalog.Cell(screen, col, row);
                var mark = new Rectangle { Width = r.Width * k + 4, Height = r.Height * k + 4, StrokeThickness = 2, RadiusX = 6, RadiusY = 6 };
                mark.SetResourceReference(Shape.StrokeProperty, "AccentBrush");
                Canvas.SetLeft(mark, r.X * k - 2);
                Canvas.SetTop(mark, r.Y * k - 2);
                canvas.Children.Add(mark);
            }
        }
        canvas.HorizontalAlignment = HorizontalAlignment.Center;
        canvas.VerticalAlignment = VerticalAlignment.Center;
        box.Children.Add(canvas);
        AutomationProperties.SetName(box, T("Touchscreen"));
        canvas.MouseLeftButtonDown += (_, e) =>
        {
            var at = e.GetPosition(canvas);
            double x = at.X / k, y = at.Y / k;
            selected = TouchId;
            {
                var s = p.Page(touchPage, touchSub);
                int top = WidgetCatalog.Top(s);
                if (y < top) return;
                int col = Math.Clamp((int)(x / (TouchPage.W / (double)s.Columns)), 0, s.Columns - 1);
                int row = Math.Clamp((int)((y - top) / ((TouchPage.H - top) / (double)s.Rows)), 0, s.Rows - 1);
                // a widget: its top left cell
                if (s.At(col, row) is { } wd) { col = wd.Col; row = wd.Row; }
                touchCell = row * s.Columns + col;
                touch.Show(touchPage, touchSub);
            }
            DrawFace();
            ShowDetails();
        };
        return box;
    }

    /// <summary>The screen's pages in this profile: each a grid, and the widgets on it (since 4.33.0a).</summary>
    private void ShowTouch(BoxProfile p)
    {
        var s = new StackPanel();
        s.Children.Add(Ui.Header(T("Screen")));
        // every button's pages, in order (4.33.0k: a button can have more than one)
        var choices = Enumerable.Range(0, BoxProfile.PageCount)
            .SelectMany(b => Enumerable.Range(0, p.PagesOf(b).Count).Select(n => (PageLabel(b, n, TouchPage.PageName(p, b, n)), b * 1000 + n))).ToList();
        touchSub = Math.Clamp(touchSub, 0, p.PagesOf(touchPage).Count - 1);
        var page = Ui.Choice(choices, touchPage * 1000 + touchSub, v => { touchPage = v / 1000; touchSub = v % 1000; touchCell = -1; touch.Show(touchPage, touchSub); Render(); }, 240);
        page.ToolTip = T("The page to change (shown on the box too). On the box, a push button under the screen shows its first page; pressed again, its next.");
        AutomationProperties.SetName(page, T("Page"));
        s.Children.Add(page);
        var screen = p.Page(touchPage, touchSub);
        s.Children.Add(Field(T("Name"), screen.Name, F("Optional: its name here (empty: \"{0}\")", TouchPage.DefaultName(touchPage, touchSub)), v => screen.Name = v.Trim(), p));
        s.Children.Add(ShowNameBox(p, screen));
        var size = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        size.Children.Add(new TextBlock { Text = T("Grid"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var cols = Ui.Choice(Enumerable.Range(1, TouchScreen.MaxColumns).Select(n => (n.ToString(), n)), screen.Columns, v => { screen.Columns = v; touchCell = -1; p.Normalize(); Save(p); Render(); }, 56);
        cols.ToolTip = T("Columns");
        AutomationProperties.SetName(cols, T("Columns"));
        size.Children.Add(cols);
        size.Children.Add(new TextBlock { Text = "×", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var rows = Ui.Choice(Enumerable.Range(1, TouchScreen.MaxRows).Select(n => (n.ToString(), n)), screen.Rows, v => { screen.Rows = v; touchCell = -1; p.Normalize(); Save(p); Render(); }, 56);
        rows.ToolTip = T("Rows");
        AutomationProperties.SetName(rows, T("Rows"));
        size.Children.Add(rows);
        s.Children.Add(size);

        if (touchCell < 0 || touchCell >= screen.Columns * screen.Rows)
        {
            s.Children.Add(Ui.Note(T("Click a cell on the screen to add a widget there, or a widget to change it."), 14));
            details.Child = s;
            return;
        }
        int col = touchCell % screen.Columns, row = touchCell / screen.Columns;
        var box = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        var placed = screen.At(col, row);
        var info = placed == null ? null : WidgetCatalog.Find(placed.Kind);
        box.Children.Add(Ui.Header(placed == null ? T("Add a widget") : info?.Name ?? placed.Kind));
        // (4.33.0n) the widget: its group, then the widget in it (drop-downs; they were a button for every widget)
        // (4.35.1h) a group whose plugin is off isn't offered (unless this cell's widget is from it)
        var groups = WidgetCatalog.All.Select(k => k.Group).Distinct().Where(g => BoxPlugins.GroupOn(g) || g == info?.Group).ToList();
        string group = pickGroup is { } pg && pg.Cell == touchCell && groups.Contains(pg.Group) ? pg.Group : info?.Group ?? groups[0];
        var pickRow = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        var groupBox = Ui.Choice(groups.Select(g => (g, g)), group, v => { pickGroup = (touchCell, v); ShowDetails(); }, 130);
        groupBox.Width = double.NaN;
        groupBox.ToolTip = T("Where its figures come from");
        AutomationProperties.SetName(groupBox, T("Widget group"));
        pickRow.Children.Add(groupBox);
        var kinds = new List<(string, string)>();
        if (info?.Group != group) kinds.Add((T("Choose a widget…"), ""));
        kinds.AddRange(WidgetCatalog.All.Where(k => k.Group == group).Select(k => (F("{0} ({1} × {2})", k.Name, k.W, k.H), k.Id)));
        var kindBox = Ui.Choice(kinds, info?.Group == group ? placed!.Kind : "", v =>
        {
            if (WidgetCatalog.Find(v) is not { } kind || v == placed?.Kind) return;
            // in this cell, its size (as much of it as fits from here), in place of what was here
            if (placed != null) screen.Widgets.Remove(placed);
            var wd = new PlacedWidget { Kind = kind.Id, Col = col, Row = row, W = Math.Min(kind.W, screen.Columns - col), H = Math.Min(kind.H, screen.Rows - row) };
            screen.Widgets.RemoveAll(o => Overlap(o, wd));
            screen.Widgets.Add(wd);
            pickGroup = null;
            Save(p);
            Render();
        }, 230);
        kindBox.Width = double.NaN;
        kindBox.Margin = new Thickness(0, 6, 0, 0);
        kindBox.ToolTip = T("The widget (its size when it's placed: across × down)");
        AutomationProperties.SetName(kindBox, T("Widget"));
        pickRow.Children.Add(kindBox);
        box.Children.Add(pickRow);
        box.Children.Add(Ui.Note(SourceNote(group), 8));
        if (placed == null)
        {
            s.Children.Add(box);
            details.Child = s;
            return;
        }
        var sizeRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        sizeRow.Children.Add(new TextBlock { Text = T("Size"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var sizes = new List<(string, (int, int))>();
        for (int hh = 1; hh <= screen.Rows - placed.Row; hh++)
            for (int ww = 1; ww <= screen.Columns - placed.Col; ww++)
                sizes.Add((F("{0} × {1}", ww, hh), (ww, hh)));
        var pick = Ui.Choice(sizes, (placed.W, placed.H), v =>
        {
            placed.W = v.Item1;
            placed.H = v.Item2;
            screen.Widgets.RemoveAll(o => o != placed && Overlap(o, placed));
            Save(p);
            Render();
        }, 90);
        pick.ToolTip = T("The cells it covers, across × down, from its top left");
        AutomationProperties.SetName(pick, T("Size"));
        sizeRow.Children.Add(pick);
        box.Children.Add(sizeRow);
        var tools = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        void Move(int dc, int dr)
        {
            placed.Col = Math.Clamp(placed.Col + dc, 0, screen.Columns - placed.W);
            placed.Row = Math.Clamp(placed.Row + dr, 0, screen.Rows - placed.H);
            screen.Widgets.RemoveAll(o => o != placed && Overlap(o, placed));
            touchCell = placed.Row * screen.Columns + placed.Col;
            Save(p);
            Render();
        }
        tools.Children.Add(Small("\uE76B", () => Move(-1, 0), T("Left"), icon: true, enabled: placed.Col > 0));
        tools.Children.Add(Small("\uE70E", () => Move(0, -1), T("Up"), icon: true, enabled: placed.Row > 0));
        tools.Children.Add(Small("\uE70D", () => Move(0, 1), T("Down"), icon: true, enabled: placed.Row + placed.H < screen.Rows));
        tools.Children.Add(Small("\uE76C", () => Move(1, 0), T("Right"), icon: true, enabled: placed.Col + placed.W < screen.Columns));
        var remove = Small(T("Remove"), () => { });
        ConfirmButton.Arm(remove, () => { screen.Widgets.Remove(placed); Save(p); Render(); });
        remove.Margin = new Thickness(12, 0, 0, 0);
        tools.Children.Add(remove);
        box.Children.Add(tools);
        s.Children.Add(box);
        details.Child = s;
    }

    /// <summary>Where a group's widgets get their figures.</summary>
    private static string SourceNote(string group) =>
        group == T("SimEffects") ? T("From the SimEffects profile in use's game.")
        : group == T("iRacing") ? T("From iRacing, read by SimEffects (the profile in use's game must be iRacing). Display only.")
        : group == T("Star Citizen") ? T("From Star Citizen's own telemetry on this PC. Display only.")
        : group == T("Tools") ? T("The screen's brightness, as DA last set it (Screen brighter / dimmer / off and on: the ButtonBox choice when you set what an input does).")
        : T("From Hardware → Performance.");

    /// <summary>"Page 2", or "Page 2: Race" when it has a name of its own ("Page 2.3: Race": button 2's third page).</summary>
    private static string PageLabel(int i, string name) => PageLabel(i, 0, name);
    private static string PageLabel(int b, int n, string name) => name == TouchPage.DefaultName(b, n) ? name : F("{0}: {1}", TouchPage.DefaultName(b, n), name);

    private static bool Overlap(PlacedWidget a, PlacedWidget b) =>
        a.Col < b.Col + b.W && b.Col < a.Col + a.W && a.Row < b.Row + b.H && b.Row < a.Row + a.H;

    /// <summary>A knob page, round as on the knob.</summary>
    private static FrameworkElement Round(System.Windows.Media.Imaging.BitmapSource picture, double size, Thickness margin) =>
        new Image
        {
            Source = picture, Width = size, Height = size, Margin = margin, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Clip = new EllipseGeometry(new Point(size / 2, size / 2), size / 2, size / 2),
        };

    /// <summary>A labelled text box, saved as it's left (or on Enter).</summary>
    private FrameworkElement Field(string label, string value, string hint, Action<string> set, BoxProfile p, double top = 8)
    {
        var s = new StackPanel { Margin = new Thickness(0, top, 0, 0) };
        s.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 2) });
        var box = new TextBox { Text = value, ToolTip = hint };
        AutomationProperties.SetName(box, label);
        // sent to the box and the knob as it's typed (a moment after the last key), the tab redrawn once it's left
        var typing = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        string saved = value;
        typing.Tick += (_, _) =>
        {
            typing.Stop();
            if (box.Text.Trim() == saved || !profiles.Contains(p)) return;
            saved = box.Text.Trim();
            set(saved);
            Save(p);
        };
        box.TextChanged += (_, _) => { typing.Stop(); typing.Start(); };
        box.LostKeyboardFocus += (_, _) =>
        {
            typing.Stop();
            if (box.Text.Trim() == value) return;
            if (box.Text.Trim() != saved) { saved = box.Text.Trim(); set(saved); if (profiles.Contains(p)) Save(p); }
            Dispatcher.BeginInvoke(Render);
        };
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Keyboard.ClearFocus(); };
        s.Children.Add(box);
        return s;
    }

    /// <summary>(4.33.0g) A page's Show Name: off, no header (name, line, what's pressed) and the widgets get the whole screen.</summary>
    private CheckBox ShowNameBox(BoxProfile p, TouchScreen screen)
    {
        var box = new CheckBox { Content = T("Show Name"), IsChecked = screen.ShowName, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = T("Its name and what's pressed across the top of the screen; off: the widgets use the whole screen") };
        box.Click += (_, _) => { screen.ShowName = box.IsChecked == true; Save(p); Render(); };
        return box;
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
        double size = c.Kind switch { ControlKind.Button => 46, ControlKind.Toggle => 30, _ => 38 };
        var hole = new Ellipse { StrokeThickness = c.Id == selected ? 3 : 1 };
        hole.SetResourceReference(Shape.FillProperty, "WindowBrush");
        hole.SetResourceReference(Shape.StrokeProperty, c.Id == selected ? "AccentBrush" : "CardBorderBrush");
        holes[c.Id] = (hole, c);

        string shown = p.NameOf(c);
        var cell = new StackPanel { Width = Cell - 4, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = shown == c.Name ? c.Name : $"{shown} ({c.Name})" };
        var holeBox = new Grid { Height = 48 };
        // the hole, with what's drawn on it
        var disc = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, 0, 4), VerticalAlignment = VerticalAlignment.Center };
        disc.Children.Add(hole);
        holeBox.Children.Add(disc);
        if (c.Kind == ControlKind.Toggle)
        {
            // which way it's held: ▲ or ▼ in the hole, nothing in the middle
            var lever = new TextBlock { FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            lever.SetResourceReference(TextBlock.ForegroundProperty, "AccentForegroundBrush");
            levers[c.Id] = lever;
            disc.Children.Add(lever);
        }
        else if (c.Kind == ControlKind.Knob)
        {
            // a pointer from the middle to the rim, turned 30° a click (the EC11's 12 a turn)
            var turn = new RotateTransform(0, size / 2, size / 2);
            var pointer = new Line { X1 = size / 2, Y1 = size / 2, X2 = size / 2, Y2 = 5, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round, RenderTransform = turn, IsHitTestVisible = false };
            pointer.SetResourceReference(Shape.StrokeProperty, "TextBrush");
            pointers[c.Id] = turn;
            disc.Children.Add(pointer);
        }
        cell.Children.Add(holeBox);
        // (4.33.0g) its name in this profile, when it has one
        if (shown != c.Name)
        {
            var label = new TextBlock { Text = shown, FontSize = 12, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            label.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            cell.Children.Add(label);
        }
        foreach (var i in c.Inputs)
        {
            // (4.34.0t) its Description when it has one (a keymap to read), else what it does; a size larger
            string prefix = Binding.Prefix(c, i);
            var what = BoxEngine.IsPageButton(i.Id) ? PageCaption(p, c.Number - 1) : Binding.Text(p, i);
            var t = new TextBlock { Text = prefix + what, FontSize = 12, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
                Tag = what == "—" ? "TextSecondaryBrush" : "TextBrush" };
            Light(t, false);
            partLines[i.Id] = t;
            cell.Children.Add(t);
        }
        AutomationProperties.SetName(cell, c.Name);
        // (4.34.0z) right-click a switch or knob: Copy, Paste (onto one of the same kind), Clear, Make Joystick Buttons
        if (c.Kind != ControlKind.Button)
        {
            cell.ContextMenu = new ContextMenu();
            cell.ContextMenuOpening += (_, _) => FillMenu(cell.ContextMenu, p, c);
        }
        cell.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) Edit(p, c.Inputs[0]);
            else if (c.Kind == ControlKind.Button)
            {
                // a page's push button: the screen shows that page (to edit it), as the button does on the box
                selected = c.Id;
                if (touchPage != c.Number - 1) touchSub = 0;
                touchPage = c.Number - 1;
                touchCell = -1;
                touch.Show(touchPage, touchSub);
                Render();
            }
            else if (selected != c.Id) { selected = c.Id; DrawFace(); ShowDetails(); }
        };
        return cell;
    }

    /// <summary>(4.33.0k) Under a push button on the face: the name of its page showing (or its first), and how many it has.</summary>
    private string PageCaption(BoxProfile p, int b)
    {
        int count = p.PagesOf(b).Count;
        int n = b == touchPage ? Math.Clamp(touchSub, 0, count - 1) : 0;
        string name = TouchPage.PageName(p, b, n);
        return count > 1 ? F("{0} ({1}/{2})", name, n + 1, count) : name;
    }

    private const string PageDrag = "DaisysApp.ButtonBox.Page";

    /// <summary>(4.33.0k) Push button b's pages, one a line: click one to change it (the screen shows it), drag one by its
    /// grip to move it (before a page in its top half, after it in its bottom half), the bin to remove it (when there's
    /// more than one).</summary>
    private FrameworkElement PageList(BoxProfile p, int b, int sub)
    {
        var list = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        var pages = p.PagesOf(b);
        Point dragStart = default;
        int dragging = -1;
        for (int n = 0; n < pages.Count; n++)
        {
            int at = n;
            var row = new Border { CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(at == sub ? 2 : 1), Padding = new Thickness(4, 2, 4, 2),
                Margin = new Thickness(0, 0, 0, 4), Background = Brushes.Transparent, Cursor = Cursors.Hand, AllowDrop = true };
            row.SetResourceReference(Border.BorderBrushProperty, at == sub ? "AccentBrush" : "CardBorderBrush");
            var line = new DockPanel();
            var grip = new TextBlock { Text = "", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.SizeNS,
                ToolTip = T("Drag to move it") };
            grip.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
            grip.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            DockPanel.SetDock(grip, Dock.Left);
            line.Children.Add(grip);
            if (pages.Count > 1)
            {
                var remove = Ui.IconButton("", "", T("Remove this page"));
                ConfirmButton.Arm(remove, () =>
                {
                    var now = p.PagesOf(b);
                    now.RemoveAt(at);
                    p.SetPages(b, now);
                    touchPage = b;
                    touchSub = Math.Clamp(sub > at ? sub - 1 : sub, 0, now.Count - 1);
                    touchCell = -1;
                    Save(p);
                    touch.Show(b, touchSub);
                    Render();
                });
                DockPanel.SetDock(remove, Dock.Right);
                line.Children.Add(remove);
            }
            line.Children.Add(new TextBlock { Text = F("{0}. {1}", at + 1, TouchPage.PageName(p, b, at)), VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = at == sub ? FontWeights.SemiBold : FontWeights.Normal });
            row.Child = line;
            AutomationProperties.SetName(row, TouchPage.PageName(p, b, at));
            row.MouseLeftButtonUp += (_, e) =>
            {
                if (e.Handled || at == sub && touchPage == b) return;
                touchPage = b;
                touchSub = at;
                touchCell = -1;
                touch.Show(b, at);
                Render();
            };
            grip.PreviewMouseLeftButtonDown += (_, e) => { dragStart = e.GetPosition(list); dragging = at; };
            grip.PreviewMouseMove += (_, e) =>
            {
                if (e.LeftButton != MouseButtonState.Pressed || dragging != at) return;
                var pos = e.GetPosition(list);
                if (Math.Abs(pos.Y - dragStart.Y) < 4 && Math.Abs(pos.X - dragStart.X) < 4) return;
                dragging = -1;
                row.Opacity = 0.5;
                try { DragDrop.DoDragDrop(row, new DataObject(PageDrag, at), DragDropEffects.Move); }
                finally { row.Opacity = 1; }
            };
            bool Before(DragEventArgs e) => e.GetPosition(row).Y < row.ActualHeight / 2;
            row.DragOver += (_, e) =>
            {
                bool ok = e.Data.GetData(PageDrag) is int from && from != at;
                e.Effects = ok ? DragDropEffects.Move : DragDropEffects.None;
                if (ok)
                {
                    row.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                    row.BorderThickness = Before(e) ? new Thickness(1, 3, 1, 1) : new Thickness(1, 1, 1, 3);
                }
                e.Handled = true;
            };
            row.DragLeave += (_, _) =>
            {
                row.SetResourceReference(Border.BorderBrushProperty, at == sub ? "AccentBrush" : "CardBorderBrush");
                row.BorderThickness = new Thickness(at == sub ? 2 : 1);
            };
            row.Drop += (_, e) =>
            {
                e.Handled = true;
                if (e.Data.GetData(PageDrag) is not int from || from == at) return;
                var now = p.PagesOf(b);
                var moved = now[from];
                var showing = now[Math.Clamp(sub, 0, now.Count - 1)];
                now.RemoveAt(from);
                int to = now.IndexOf(pages[at]) + (Before(e) ? 0 : 1);
                now.Insert(Math.Clamp(to, 0, now.Count), moved);
                p.SetPages(b, now);
                touchPage = b;
                touchSub = now.IndexOf(showing);
                touchCell = -1;
                Save(p);
                touch.Show(b, touchSub);
                Render();
            };
            list.Children.Add(row);
        }
        return list;
    }

    /// <summary>What an input does, short enough for under a control: "J1 B5", or the action's summary.</summary>
    private static string Short(J2KAction a) => Binding.Short(a);

    private void ShowDetails()
    {
        var p = Showing;
        detailRows.Clear();
        if (selected == KnobId) { ShowKnob(p); return; }
        if (selected == TouchId) { ShowTouch(p); return; }
        var c = BoxLayout.Controls.First(x => x.Id == selected);
        var s = new StackPanel();
        // (4.33.0k) a push button's: the name of its page being changed
        bool ownPages = c.Kind == ControlKind.Button;
        int sub = ownPages && touchPage == c.Number - 1 ? Math.Clamp(touchSub, 0, p.PagesOf(c.Number - 1).Count - 1) : 0;
        var header = Ui.Header(ownPages ? TouchPage.PageName(p, c.Number - 1, sub) : c.Name);
        if (c.Kind == ControlKind.Knob)
        {
            // (4.34.0i) Reset Position: the pointer here back to the top, once the real knob is turned to its 0
            var headerRow = new DockPanel();
            var reset = Ui.IconButton("\uE777", "", T("Reset Position"), () => engine.ResetDetents(c.Id));
            reset.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(reset, Dock.Right);
            headerRow.Children.Add(reset);
            headerRow.Children.Add(header);
            s.Children.Add(headerRow);
        }
        else s.Children.Add(header);
        if (c.Kind != ControlKind.Button)
            s.Children.Add(Field(T("Name"), p.Names.TryGetValue(c.Id, out var named) ? named : "",
                F("What it's for in this profile (empty: \"{0}\"): on the face here and on the Bindings widget", c.Name), v =>
                {
                    if (v.Length > 0) p.Names[c.Id] = v; else p.Names.Remove(c.Id);
                    touch.Update(profiles);
                }, p, top: 0));
        bool pageButton = c.Kind == ControlKind.Button;
        foreach (var i in pageButton ? Array.Empty<BoxInput>() : c.Inputs)
        {
            var row = new DockPanel();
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
            text.Children.Add(new TextBlock { Text = set ? BoxEngine.Describe(a!) : T("Nothing"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0) });
            if (set && !string.IsNullOrWhiteSpace(a!.Description)) text.Children.Add(Ui.Secondary(F("On the screen: {0}", a.Description)));
            // linked straight to another module's shortcut (Core's BoxInputs): that's what it does, this left alone
            // (4.34.0y) this profile's only (Core 0.79): each profile has its own links
            foreach (var h in Shared.Hotkeys.BoxInputs.LinksOf(i.Id, p.Name))
            {
                var link = new DockPanel { Margin = new Thickness(0, 3, 8, 0) };
                var linkedId = i.Id;
                var unlink = Ui.IconButton("\uE711", "", T("Unlink it from this profile (its links in other profiles stay)"), () => Shared.Hotkeys.BoxInputs.Unlink(h, linkedId, p.Name));
                unlink.Margin = new Thickness(6, 0, 0, 0);
                DockPanel.SetDock(unlink, Dock.Right);
                link.Children.Add(unlink);
                // (4.34.0w) its words on the knob, the binding map and the screen (the shortcut's own name until set)
                var input = i;
                var rename = Ui.IconButton("\uE70F", "", T("Description: what it shows on the knob, the binding map and the screen (empty: the shortcut's name)"), () =>
                {
                    string now = p.LinkNames.TryGetValue(input.Id, out var n) ? n : "";
                    if (Ui.Prompt(this, T("Description"), F("What {0} shows on the knob, the binding map and the screen (empty: \"{1}\")", BoxLayout.Describe(input.Id), h.Spec.Name), now, T("OK")) is not { } v) return;
                    if (string.IsNullOrWhiteSpace(v)) p.LinkNames.Remove(input.Id); else p.LinkNames[input.Id] = v.Trim();
                    Save(p);
                    Render();
                });
                rename.Margin = new Thickness(6, 0, 0, 0);
                DockPanel.SetDock(rename, Dock.Right);
                link.Children.Add(rename);
                var name = new TextBlock { Text = F("Linked: {0}", h.Label), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                name.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
                name.ToolTip = T("Set in that module's shortcut window (ButtonBox only): it does that instead of what's set here");
                link.Children.Add(name);
                text.Children.Add(link);
                if (p.LinkNames.TryGetValue(i.Id, out var shownAs) && !string.IsNullOrWhiteSpace(shownAs)) text.Children.Add(Ui.Secondary(F("Shown as: {0}", shownAs)));
            }
            row.Children.Add(text);
            // lit while it's used on the box
            var lit = new Border { Child = row, Padding = new Thickness(4), Margin = new Thickness(-4, 2, -4, 0), CornerRadius = new CornerRadius(4), Background = Brushes.Transparent };
            detailRows[i.Id] = lit;
            s.Children.Add(lit);
        }
        if (pageButton)
        {
            int b = c.Number - 1;
            var screen = p.Page(b, sub);
            s.Children.Add(Ui.Note(T("Its push button under the screen shows its first page; pressed again, the next one (after the last, the first again); twice quickly, the first again. The screen above shows the one picked here: click a cell to add a widget."), 4));
            s.Children.Add(PageList(p, b, sub));
            var labelRow = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var label = new TextBlock { Text = T("Page name:"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(label, Dock.Left);
            labelRow.Children.Add(label);
            var name = new TextBox { Text = screen.Name, ToolTip = F("Optional: its name here (empty: \"{0}\")", TouchPage.DefaultName(b, sub)) };
            AutomationProperties.SetName(name, T("Page name"));
            var typing = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            typing.Tick += (_, _) =>
            {
                typing.Stop();
                screen.Name = name.Text.Trim();
                Save(p);
                header.Text = TouchPage.PageName(p, b, sub);
                DrawFace();
            };
            name.TextChanged += (_, _) => { typing.Stop(); typing.Start(); };
            labelRow.Children.Add(name);
            s.Children.Add(labelRow);
            s.Children.Add(ShowNameBox(p, screen));
            var tools = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            var edit = Ui.IconButton("\uE70F", "", T("Edit this page"), () => { selected = TouchId; touchPage = b; touchSub = sub; touchCell = -1; touch.Show(b, sub); Render(); });
            edit.Margin = new Thickness(0, 0, 6, 0);
            tools.Children.Add(edit);
            tools.Children.Add(Ui.IconButton("\uE710", "", T("Add a page (after the last): pressed again, the button goes to it"), () =>
            {
                var pages = p.PagesOf(b);
                pages.Add(new TouchScreen());
                p.SetPages(b, pages);
                touchPage = b;
                touchSub = pages.Count - 1;
                touchCell = -1;
                Save(p);
                touch.Show(b, touchSub);
                Render();
            }));
            s.Children.Add(tools);
        }
        if (c.Kind == ControlKind.Knob) s.Children.Add(Ui.Note(T("Each click of a turn is a short press."), 12));
        if (!pageButton) s.Children.Add(Ui.Note(T("To use an input for another module's shortcut (a SimEffects volume, say), tick ButtonBox only in its shortcut window and press it: it's linked straight to it."), 8));
        details.Child = s;
    }

    /// <summary>The round knob's functions in this profile: a page each on the knob once it's in use.</summary>
    private void ShowKnob(BoxProfile p)
    {
        var s = new StackPanel();
        s.Children.Add(Ui.Header(T("Round knob")));
        if (p.IsSystem)
        {
            s.Children.Add(Ui.Note(T("The System profile has no knob functions: turning the knob goes through the profiles."), 4));
            details.Child = s;
            return;
        }
        var fns = p.KnobFunctions;
        for (int n = 0; n < fns.Count; n++)
        {
            int i = n;
            var f = fns[i];
            var box = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            var head = new DockPanel();
            var tools = new StackPanel { Orientation = Orientation.Horizontal };
            tools.Children.Add(Small("\uE74A", () => { (fns[i - 1], fns[i]) = (fns[i], fns[i - 1]); Save(p); Render(); }, T("Earlier on the knob"), icon: true, enabled: i > 0));
            tools.Children.Add(Small("\uE74B", () => { (fns[i + 1], fns[i]) = (fns[i], fns[i + 1]); Save(p); Render(); }, T("Later on the knob"), icon: true, enabled: i < fns.Count - 1));
            var remove = Small("\uE74D", () => { }, T("Remove this function"), icon: true);
            ConfirmButton.ArmIcon(remove, () => { fns.Remove(f); Save(p); Render(); });
            tools.Children.Add(remove);
            DockPanel.SetDock(tools, Dock.Right);
            head.Children.Add(tools);
            head.Children.Add(new TextBlock { Text = F("{0}.", i + 1), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            box.Children.Add(head);
            box.Children.Add(Field(T("Name"), f.Name, T("Its name on the knob"), v => f.Name = v, p, top: 4));
            var line = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            var kind = Ui.Choice(new[] { (T("Press"), false), (T("Dial"), true) }, f.Dial, v => { f.Dial = v; Save(p); Render(); }, 90);
            kind.ToolTip = T("Press: does its action. Dial: a press starts adjusting, each click of a turn does Left or Right, a press ends it.");
            kind.Margin = new Thickness(0, 0, 5, 5);
            line.Children.Add(kind);
            line.Children.Add(Small(f.Icon is { } ic ? F("Icon: {0}", ic) : T("Icon…"), () =>
            {
                var w = new IconPickerWindow(f.Icon, Ui.Brush("#1EB2E6"), Brushes.Black) { Owner = Window.GetWindow(this) };
                if (w.ShowDialog() != true) return;
                f.Icon = w.Result;
                Save(p);
                Render();
            }));
            box.Children.Add(line);
            if (f.Dial)
            {
                box.Children.Add(ActionRow(T("Turn left"), f.Left, a => f.Left = a, p, f));
                box.Children.Add(ActionRow(T("Turn right"), f.Right, a => f.Right = a, p, f));
            }
            else box.Children.Add(ActionRow(T("Press"), f.Press, a => f.Press = a, p, f));
            if (p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase) && knob.FunctionPicture(i) is { } picture)
                box.Children.Add(Round(picture, 140, new Thickness(0, 8, 0, 0)));
            s.Children.Add(box);
        }
        var add = Ui.IconButton("\uE710", T("Add a function"), null, () =>
        {
            fns.Add(new KnobFunction { Name = F("Function {0}", fns.Count + 1) });
            Save(p);
            Render();
        });
        add.HorizontalAlignment = HorizontalAlignment.Left;
        add.Margin = new Thickness(0, 16, 0, 0);
        s.Children.Add(add);
        details.Child = s;
    }

    /// <summary>A function's action: what it does, Change… (Button2Key's window), ×.</summary>
    private FrameworkElement ActionRow(string label, J2KAction? action, Action<J2KAction?> set, BoxProfile p, KnobFunction f)
    {
        var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var change = Small(T("Change…"), () =>
        {
            var w = new BindingWindow(F("{0} — {1}", f.Name, label), action, profiles.Select(x => x.Name), Choice, commands: BoxEngine.Commands) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() != true) return;
            set(w.Result);
            Save(p);
            Render();
        });
        DockPanel.SetDock(change, Dock.Right);
        row.Children.Add(change);
        if (action is { IsEmpty: false })
        {
            var clear = Small("\uE711", () => { set(null); Save(p); Render(); }, T("Clear"), icon: true);
            DockPanel.SetDock(clear, Dock.Right);
            row.Children.Add(clear);
        }
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.SemiBold });
        text.Children.Add(new TextBlock { Text = action is { IsEmpty: false } ? BoxEngine.Describe(action) : T("Nothing"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0) });
        row.Children.Add(text);
        return row;
    }

    /// <summary>A small button (Button2Key's size), or an icon one.</summary>
    private static Button Small(string text, Action click, string? tip = null, bool icon = false, bool enabled = true)
    {
        var b = new Button { Content = text, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 5, 5), ToolTip = tip, IsEnabled = enabled };
        if (icon) b.SetResourceReference(FontFamilyProperty, "IconFont");
        AutomationProperties.SetName(b, tip ?? text);
        b.Click += (_, _) => click();
        return b;
    }

    // ---- editing ----

    /// <summary>(4.34.0z) A switch or knob copied (right-click → Copy): what each of its parts does, its name, each
    /// part's Description for a link and the other modules' shortcuts linked to it, in the profile it's from.</summary>
    private sealed record CopiedControl(ControlKind Kind, string Label, string? Name, List<(J2KAction? Action, string? LinkName, List<Shared.Hotkeys.Hotkey> Links)> Parts);
    private static CopiedControl? copied;

    private void FillMenu(ContextMenu menu, BoxProfile p, BoxControl c)
    {
        menu.Items.Clear();
        MenuItem Item(string text, bool on, Action act)
        {
            var m = new MenuItem { Header = text, IsEnabled = on };
            m.Click += (_, _) => act();
            return m;
        }
        menu.Items.Add(Item(F("Copy {0}", p.NameOf(c)), true, () => copied = CopyOf(p, c)));
        bool can = copied is { } x && x.Kind == c.Kind;
        menu.Items.Add(Item(can ? F("Paste {0}", copied!.Label) : T("Paste"), can, () => Paste(p, c, copied!)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(T("Clear…"), true, () =>
        {
            if (!Ui.Ask(this, F("Clear everything set for {0} in {1}: what each part does, its name, its Descriptions and its links to other modules' shortcuts?", p.NameOf(c), p.Name), T("Clear"), T("Cancel"), danger: true)) return;
            ClearControl(p, c);
            Done(p, c);
        }));
        if (!p.IsSystem)
        {
            bool all = c.Inputs.All(i => p.Inputs.TryGetValue(i.Id, out var a) && a.Kind == ActionKind.Joystick && !a.IsEmpty);
            menu.Items.Add(Item(T("Make Joystick Buttons"), !all, () => { MakeJoystick(p, c); Done(p, c); }));
        }
    }

    private static CopiedControl CopyOf(BoxProfile p, BoxControl c) => new(c.Kind, p.NameOf(c),
        p.Names.TryGetValue(c.Id, out var n) ? n : null,
        c.Inputs.Select(i => (p.Inputs.TryGetValue(i.Id, out var a) ? a.Clone() : null, p.LinkNames.TryGetValue(i.Id, out var ln) ? ln : null,
            Shared.Hotkeys.BoxInputs.LinksOf(i.Id, p.Name).ToList())).ToList());

    /// <summary>Everything set for a control in a profile gone: its parts' actions, its name, Descriptions and links.</summary>
    private static void ClearControl(BoxProfile p, BoxControl c)
    {
        p.Names.Remove(c.Id);
        foreach (var i in c.Inputs)
        {
            p.Inputs.Remove(i.Id);
            p.LinkNames.Remove(i.Id);
            foreach (var h in Shared.Hotkeys.BoxInputs.LinksOf(i.Id, p.Name)) Shared.Hotkeys.BoxInputs.Unlink(h, i.Id, p.Name);
        }
    }

    /// <summary>The copied control's everything onto this one (of the same kind), in place of what it had.</summary>
    private void Paste(BoxProfile p, BoxControl c, CopiedControl from)
    {
        if (from.Kind != c.Kind) return;
        // (copied from itself: its links are taken off by ClearControl, and put back below)
        ClearControl(p, c);
        if (from.Name is { Length: > 0 } n) p.Names[c.Id] = n;
        for (int k = 0; k < c.Inputs.Length && k < from.Parts.Count; k++)
        {
            var (action, linkName, links) = from.Parts[k];
            string id = c.Inputs[k].Id;
            if (action != null) p.Inputs[id] = action.Clone();
            if (linkName != null) p.LinkNames[id] = linkName;
            foreach (var h in links) Shared.Hotkeys.BoxInputs.Link(h, id, p.Name);
        }
        Done(p, c);
    }

    /// <summary>Each part its own button of the box's joystick, numbered as All2Joy does (Descriptions kept).</summary>
    private static void MakeJoystick(BoxProfile p, BoxControl c)
    {
        int n = 0;
        foreach (var i in BoxLayout.Inputs)
        {
            if (BoxEngine.IsPageButton(i.Id)) continue;
            n++;
            if (!c.Inputs.Contains(i)) continue;
            string? description = p.Inputs.TryGetValue(i.Id, out var was) ? was.Description : null;
            p.Inputs[i.Id] = new J2KAction { Kind = ActionKind.Joystick, Joystick = 1, JoyButton = n, Description = description };
        }
    }

    private void Done(BoxProfile p, BoxControl c)
    {
        selected = c.Id;
        Save(p);
        Render();
    }

    private void Edit(BoxProfile p, BoxInput i)
    {
        if (BoxEngine.IsPageButton(i.Id)) return;
        selected = BoxLayout.ControlOf(i.Id)!.Id;
        p.Inputs.TryGetValue(i.Id, out var action);
        // the System profile: no joystick buttons (its Tools page's inputs only)
        if (p.IsSystem && action == null) action = new J2KAction { Kind = ActionKind.Profile, Profile = ":brighter" };
        // a new one: keys (since 4.35.1d; the input's own joystick button before, still the number offered there); and for
        // keys (from nothing or a joystick button) the press that suits it: a button repeats while held, a knob's click taps
        bool isNew = action == null;
        action = action?.Clone() ?? new J2KAction { Joystick = 1, JoyButton = BoxLayout.Inputs.ToList().FindIndex(x => x.Id == i.Id) + 1 };
        if (isNew || action.Kind == ActionKind.Joystick)
            action.Mode = BoxLayout.IsTurn(i.Id) ? PressMode.Tap : i.Id.StartsWith("Button") ? PressMode.Repeat : PressMode.Hold;
        int joysticks = p.IsSystem ? 0 : engine.Link.Port != null ? engine.Link.Joysticks : 4;
        var w = new BindingWindow(BoxLayout.Describe(i.Id), action, profiles.Select(x => x.Name), Choice, joysticks: joysticks, commands: BoxEngine.Commands)
            { Owner = Window.GetWindow(this), AskDescription = true };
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
        touch.Update(profiles);
    }

    /// <summary>The profile showing, earlier (-1) or later (1) in the list and on the knob.</summary>
    private void Move(int by)
    {
        var p = Showing;
        int i = profiles.IndexOf(p), j = i + by;
        // (the System profile too since 4.34.0p: it was kept last)
        if (j < 0 || j >= profiles.Count) return;
        (profiles[i], profiles[j]) = (profiles[j], profiles[i]);
        // the order is each profile's place (saved where it changed)
        for (int k = 0; k < profiles.Count; k++)
            if (profiles[k].Order != k) { profiles[k].Order = k; BoxProfileStore.Save(profiles[k]); }
        engine.SetProfiles(profiles);
        knob.Update(profiles);
        touch.Update(profiles);
        Render();
    }

    private void Add(BoxProfile p)
    {
        p.Normalize();
        p.Order = profiles.Count == 0 ? 0 : profiles.Max(x => x.Order) + 1;
        // (4.34.0p) before the System profile when that's last
        if (profiles.Count > 0 && profiles[^1] is { IsSystem: true } sys)
        {
            p.Order = sys.Order;
            sys.Order++;
            BoxProfileStore.Save(sys);
        }
        profiles.Add(p);
        profiles = BoxProfileStore.Sort(profiles);
        Save(p);
        Choose(p.Name);
    }

    /// <summary>A profile's new name (from its Profile box): a free one, its file renamed, Switch profile actions following it.</summary>
    private void Rename(BoxProfile p, string name)
    {
        name = name.TrimStart(':').Trim();
        if (name.Length == 0 || name == p.Name) return;
        name = BoxProfileStore.FreeName(name, profiles.Where(x => x != p));
        BoxProfileStore.Delete(p.Name);
        string old = p.Name;
        p.Name = name;
        // (4.34.0y) its links to other modules' shortcuts follow it
        Shared.Hotkeys.BoxInputs.RenameProfile(old, name);
        // Switch profile actions follow it
        foreach (var x in profiles)
            foreach (var a in x.Inputs.Values.Concat(x.KnobFunctions.SelectMany(fn => new[] { fn.Press, fn.Left, fn.Right })))
                if (a is { Kind: ActionKind.Profile } && string.Equals(a.Profile, old, StringComparison.OrdinalIgnoreCase)) a.Profile = name;
        foreach (var x in profiles) if (x != p) BoxProfileStore.Save(x);
        profiles = BoxProfileStore.Sort(profiles);
        Save(p);
        settings.Active = name;
        settings.Save();
        SyncMap();
        engine.Refresh();
        knob.Update(profiles);
    }

    /// <summary>Every profile and the box's settings in one .zip (Profiles\*.json and ButtonBox.json, as they're kept).</summary>
    private void Export()
    {
        foreach (var x in profiles) BoxProfileStore.Save(x);
        settings.Save();
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = T("Zip file") + " (*.zip)|*.zip",
            FileName = $"ButtonBox {DateTime.Now:yyyy-MM-dd}.zip",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            if (System.IO.File.Exists(dlg.FileName)) System.IO.File.Delete(dlg.FileName);
            using var zip = System.IO.Compression.ZipFile.Open(dlg.FileName, System.IO.Compression.ZipArchiveMode.Create);
            foreach (var x in profiles)
            {
                var e = zip.CreateEntry("Profiles/" + ProfileStore.SafeFileName(x.Name) + ".json");
                using var w = new System.IO.StreamWriter(e.Open());
                w.Write(System.Text.Json.JsonSerializer.Serialize(x, ProfileStore.Options));
            }
            var se = zip.CreateEntry("ButtonBox.json");
            using (var w = new System.IO.StreamWriter(se.Open())) w.Write(System.Text.Json.JsonSerializer.Serialize(settings, ProfileStore.Options));
            MessageBox.Show(Window.GetWindow(this), F("Saved {0} and the box's settings to {1}.", P(profiles.Count, "{0} profile", "{0} profiles"), dlg.FileName), T("ButtonBox"));
        }
        catch (Exception ex)
        {
            Logging.ErrorLog.Write("ButtonBox export", ex);
            MessageBox.Show(Window.GetWindow(this), T("Couldn't export the profiles: ") + ex.Message, T("ButtonBox"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>An exported .zip back: its profiles added (one of the same name replaced), and the box's own settings
    /// (switches and knobs inverted, the knob's direction, brightness) taken; this PC's ports are kept.</summary>
    private void Import()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = T("Zip file") + " (*.zip)|*.zip" };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        int count = 0;
        try
        {
            using var zip = System.IO.Compression.ZipFile.OpenRead(dlg.FileName);
            foreach (var e in zip.Entries)
            {
                using var r = new System.IO.StreamReader(e.Open());
                string json = r.ReadToEnd();
                if (e.FullName.StartsWith("Profiles/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    var p = System.Text.Json.JsonSerializer.Deserialize<BoxProfile>(json, ProfileStore.Options);
                    if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;
                    p.Normalize();
                    BoxProfileStore.Upgrade(p);
                    int at = profiles.FindIndex(x => x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase));
                    if (at >= 0) profiles[at] = p; else profiles.Add(p);
                    BoxProfileStore.Save(p);
                    count++;
                }
                else if (e.FullName.Equals("ButtonBox.json", StringComparison.OrdinalIgnoreCase)
                    && System.Text.Json.JsonSerializer.Deserialize<ButtonBoxSettings>(json, ProfileStore.Options) is { } s)
                {
                    settings.Enabled = s.Enabled;
                    settings.AutoSwitch = s.AutoSwitch;
                    settings.SystemWhenGameStops = s.SystemWhenGameStops;
                    settings.KnobReverse = s.KnobReverse;
                    settings.Brightness = s.Brightness;
                    settings.ScreenOff = s.ScreenOff;
                    settings.KnobBrightness = s.KnobBrightness;
                    settings.KnobScreenOff = s.KnobScreenOff;
                    settings.Active = s.Active;
                }
            }
        }
        catch (Exception ex)
        {
            Logging.ErrorLog.Write("ButtonBox import", ex);
            MessageBox.Show(Window.GetWindow(this), T("Couldn't import the profiles: ") + ex.Message, T("ButtonBox"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        profiles = BoxProfileStore.Sort(profiles);
        if (!profiles.Any(x => x.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase))) settings.Active = profiles[0].Name;
        SyncMap();
        settings.Save();
        engine.Link.Off = knob.Link.Off = !settings.Enabled;
        engine.SetProfiles(profiles);
        Choose(settings.Active);
        ShowStatus();
        knob.Resend();
        MessageBox.Show(Window.GetWindow(this), F("Loaded {0} and the box's settings.", P(count, "{0} profile", "{0} profiles")), T("ButtonBox"));
    }

    private void Delete()
    {
        var p = Showing;
        if (profiles.Count < 2 || p.IsSystem) return;
        profiles.Remove(p);
        BoxProfileStore.Delete(p.Name);
        // (4.34.0y) its links to other modules' shortcuts go with it
        Shared.Hotkeys.BoxInputs.DropProfile(p.Name);
        engine.SetProfiles(profiles);
        Choose(profiles[0].Name);
    }
}
