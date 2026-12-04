using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DaisysApp.Shared.Audio;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shell;
using DaisysApp.Shared.Widgets;
using DaisysApp.Applets.SimEffects.Profiles;

namespace DaisysApp.Applets.SimEffects.BassShaker;

/// <summary>
/// The Shaker tab. Top: on / off and what it's doing, the profile in use (and New), and the master volume (top
/// right). Left: the devices (each with its volume, meter and settings) and the profile's game, port and programs.
/// Right: the meters, a column per effect in their order, then the effects: each with its volume and mute even
/// folded, its settings when opened, dragged by its grip to change the order.
/// </summary>
internal sealed class BassShakerView : UserControl
{
    private const int LeftWidth = 360;
    private const string DragFormat = "DaisysApp.ShakerEffect";

    private readonly ShakerSettings settings;
    private readonly ShakerEngine engine;
    private readonly VolumeHotkeys hotkeys;
    private readonly ToggleButton onOff = new() { Padding = new Thickness(12, 4, 12, 4), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock status = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Button onOffKey;
    private readonly StackPanel leftStack = new();
    /// <summary>The Shaker's widgets, at the bottom left (shown while there's one).</summary>
    private readonly FrameworkElement widgetsCard = Widget.ListCard();
    private readonly StackPanel effectsStack = new();
    private readonly SpectrumMeter spectrum = new();
    private readonly SpectrumMeter widgetMeter = new() { Height = double.NaN };
    private Widget? metersWidget;
    private readonly Dictionary<string, MiniMeter> effectMeters = new(), deviceMeters = new();
    private readonly Dictionary<string, float> deviceLevels = new();
    private readonly Dictionary<string, TextBlock> deviceProblems = new();
    private readonly DispatcherTimer meterTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Debounce saveTimer;
    private readonly EffectPicker picker;
    private int ticks;
    private Point dragStart;
    private string? dragKey;

    public BassShakerView(ShakerSettings settings, ShakerEngine engine, VolumeHotkeys hotkeys)
    {
        this.settings = settings;
        this.engine = engine;
        this.hotkeys = hotkeys;

        picker = new EffectPicker(settings, () => Active, () => wizard != null);
        picker.AddKeys();

        // ---- the top line ----
        onOff.SetResourceReference(StyleProperty, "ChipToggle");
        AutomationProperties.SetName(onOff, T("Shaker on"));
        onOff.Click += (_, _) => SetEnabled(onOff.IsChecked == true);
        onOffKey = HotkeyWindow.Button(T("On / off shortcut"), () => hotkeys.OnOff, Render);
        onOffKey.Margin = new Thickness(6, 0, 0, 0);
        var master = new VolumeControl(T("Master"), settings.Master, hotkeys, Save) { Width = 300, VerticalAlignment = VerticalAlignment.Center };
        var masterLabel = new TextBlock { Text = T("Master"), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 4, 0) };

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var right = new StackPanel { Orientation = Orientation.Horizontal };
        right.Children.Add(masterLabel);
        right.Children.Add(master);
        DockPanel.SetDock(onOff, Dock.Left);
        top.Children.Add(onOff);
        DockPanel.SetDock(onOffKey, Dock.Left);
        top.Children.Add(onOffKey);
        DockPanel.SetDock(right, Dock.Right);
        top.Children.Add(right);
        top.Children.Add(status);

        // ---- the columns ----
        var leftScroll = new ScrollViewer { Content = leftStack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var rightStack = new StackPanel();
        // the meters, and a button that pops them out as a widget
        var popOut = VolumeControl.IconButton("");
        popOut.HorizontalAlignment = HorizontalAlignment.Right;
        popOut.VerticalAlignment = VerticalAlignment.Top;
        popOut.Margin = new Thickness(0, -6, -6, 0);
        popOut.ToolTip = T("Pop out");
        AutomationProperties.SetName(popOut, T("Pop out"));
        popOut.Click += (_, _) => MakeWidget();
        var meters = new Grid();
        meters.Children.Add(spectrum);
        meters.Children.Add(popOut);
        var metersCard = Ui.Card(meters);
        Widget.Offer(metersCard, MakeWidget);
        rightStack.Children.Add(metersCard);
        rightStack.Children.Add(EffectsCard());
        var rightScroll = new ScrollViewer { Content = rightStack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LeftWidth) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.Children.Add(leftScroll);
        Grid.SetColumn(rightScroll, 2);
        columns.Children.Add(rightScroll);

        var page = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        page.Children.Add(top);
        page.Children.Add(columns);
        Content = page;

        saveTimer = new Debounce(TimeSpan.FromMilliseconds(600), () => { settings.Save(); });
        picker.Changed += () => { VolumeControl.Refresh(); RenderEffects(); Save(); };
        meterTimer.Tick += (_, _) => Tick();
        IsVisibleChanged += (_, _) => Meters();
        hotkeys.Changed += () => { VolumeControl.Refresh(); Save(); };
    }

    /// <summary>The effects of the SimEffects profile in use.</summary>
    public ShakerProfile? Active => settings.ForProfile();

    /// <summary>Another SimEffects profile is in use: its effects, and on or off as it has them.</summary>
    public void ProfileLoaded()
    {
        picker.Reset();
        engine.Apply(Active);
        hotkeys.Register();
        Render();
        // (the widget shows while the Shaker is on and the profile plays)
        if (metersWidget != null) metersWidget.Showing = settings.On;
    }

    public void SetEnabled(bool on)
    {
        settings.Enabled = on;
        Logging.Log.Here.Info($"Shaker: switched {(on ? "on" : "off")}");
        settings.Save();
        engine.Apply(Active);
        if (metersWidget != null) metersWidget.Showing = settings.On;
        Render();
    }

    /// <summary>Profiles, effects or devices changed: the engine and the shortcuts take them in, saved, drawn again.</summary>
    private void Structure()
    {
        engine.Apply(Active);
        hotkeys.Register();
        settings.Save();
        Render();
    }

    private LevelWizard? wizard;
    private DispatcherTimer? refreshTimer;
    private DispatcherTimer wizardRefresh => refreshTimer ??= MakeRefresh();

    private DispatcherTimer MakeRefresh()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            VolumeControl.Refresh();
            RenderEffects();
        };
        return t;
    }

    /// <summary>The Level Wizard for the profile in use (brought to the front if it's open already).</summary>
    private void OpenWizard()
    {
        if (wizard != null) { wizard.Activate(); return; }
        if (Active is not { } p || p.Effects.Count == 0) return;
        // (it saves and puts back the mutes itself)
        picker.Restore();
        wizard = new LevelWizard(settings, p, engine, Save);
        // what it changes shows here as it happens (another screen, while driving), a tenth of a second at most behind
        wizard.Changed += () => { wizardRefresh.Stop(); wizardRefresh.Start(); };
        wizard.Closed += (_, _) =>
        {
            wizardRefresh.Stop();
            wizard = null;
            VolumeControl.Refresh();
            Render();
        };
        wizard.Show();
    }

    /// <summary>The meters' timer runs while the tab or the widget shows.</summary>
    private void Meters()
    {
        if (IsVisible || metersWidget != null) meterTimer.Start(); else meterTimer.Stop();
    }

    /// <summary>The pop-out button and the meters' right-click Make Widget: the widget, being edited (placed, sized).</summary>
    private void MakeWidget()
    {
        if (metersWidget != null) metersWidget.BeginEdit(); else ShowWidget(edit: true);
    }

    /// <summary>The meters as a widget (Core's, as Performance's): shown at the start if it was open.</summary>
    public void ShowWidget(bool edit = false)
    {
        if (metersWidget != null) return;
        settings.MetersWidget.Show = true;
        (metersWidget, _) = OverlayFrame.Make(settings.MetersWidget, Save, RemoveWidget, new Size(420, 170), widgetMeter);
        metersWidget.Title = T("Shaker meters");
        metersWidget.MinHeight = 90;
        // (shown while the Shaker is on and the profile plays: off or stopped, every SimEffects widget hides)
        metersWidget.Showing = settings.On;
        if (edit) metersWidget.BeginEdit();
        Save();
        Meters();
    }

    /// <summary>Its Delete: closed, and not shown at the next start.</summary>
    private void RemoveWidget()
    {
        settings.MetersWidget.Show = false;
        Save();
        HideWidget();
    }

    /// <summary>The app closing: every effect's mute as it was before Highlight, its shortcuts gone.</summary>
    public void Closing()
    {
        picker.Restore();
        picker.RemoveKeys();
    }

    /// <summary>Closed (the app closing: shown again at the next start).</summary>
    public void HideWidget()
    {
        metersWidget?.Close();
        metersWidget = null;
        Meters();
    }

    private void Save()
    {
        saveTimer.Poke();
    }

    public void Render()
    {
        SimUi.ShowOnOff(onOff, settings.Enabled);
        ShowStatus();
        ShowBadge();
        RenderLeft();
        RenderEffects();
    }

    /// <summary>The Shaker's part of the title bar's SimEffects bubble (since 4.17.18; its own bubble, with the profile's
    /// name, before): while it's on.</summary>
    public void ShowBadge() =>
        SimBadges.Set("BassShaker", settings.On && Active != null ? T("Shaker") : null, T("The Shaker is on"));

    private void ShowStatus()
    {
        status.Text = settings.On ? engine.Status : "";
        status.SetResourceReference(TextBlock.ForegroundProperty, engine.Receiving ? "SuccessBrush" : "TextSecondaryBrush");
    }

    // ---- meters ----

    private void Tick()
    {
        var signals = engine.Signals;
        var showing = Picked;
        var levels = signals.Select(s => (s.Info.Title, s.Level, s.Effect.Muted, s.Effect == showing, picker.IsHighlighted(s.Effect), s.Effect.Volume)).ToArray();
        // each device's output (its peak, falling back), its volume and mute (the master's too): the meters' columns on the left
        var devices = settings.Devices.Select(d =>
        {
            float shown = Math.Max(engine.TakePeak(d.Key), deviceLevels.GetValueOrDefault(d.Key) * 0.85f);
            deviceLevels[d.Key] = shown;
            return (MeterName(d), shown, d.Volume, d.Muted || settings.Master.Muted);
        }).ToArray();
        var master = (settings.Master.Volume, settings.Master.Muted);
        if (metersWidget != null) widgetMeter.Update(master, devices, levels, meterTimer.Interval.TotalSeconds);
        if (!IsVisible) return;
        spectrum.Update(master, devices, levels, meterTimer.Interval.TotalSeconds);
        foreach (var s in signals)
            if (effectMeters.TryGetValue(s.Effect.Key, out var m)) m.Level = s.Level;
        foreach (var (key, m) in deviceMeters) m.Level = deviceLevels.GetValueOrDefault(key);
        if (++ticks % 15 == 0)
        {
            ShowStatus();
            foreach (var (key, t) in deviceProblems)
            {
                string? p = engine.Problem(key);
                t.Text = p ?? "";
                t.Visibility = p != null ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    /// <summary>The effect outlined and bright: the Level Wizard's step while it's open, else the one picked by shortcuts.</summary>
    private ShakerEffect? Picked => wizard != null ? wizard.Showing : picker.Current;

    /// <summary>A device's column in the meters: its short name, and its channel when it's one of two on a device.</summary>
    private static string MeterName(ShakerDevice d) => ShortName(d.Name) + d.Channels switch
    {
        Channels.Left => " L", Channels.Right => " R", Channels.Lfe => " LFE", _ => "",
    };

    // ---- left: devices and the profile ----

    private void RenderLeft()
    {
        leftStack.Children.Clear();
        deviceMeters.Clear();
        deviceProblems.Clear();
        leftStack.Children.Add(DevicesCard());
        leftStack.Children.Add(widgetsCard);
    }

    private Border DevicesCard()
    {
        var panel = new StackPanel();
        var add = new Button { Content = T("Add Device"), Padding = new Thickness(10, 3, 10, 3) };
        add.SetResourceReference(StyleProperty, "AccentButton");
        add.Click += (_, _) =>
        {
            var w = new AddDeviceWindow { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() != true || w.Added is not { } d) return;
            settings.Devices.Add(d);
            Logging.Log.Here.Info($"Shaker: device {d.Name} added ({d.Type}, {d.Channels})");
            Structure();
        };
        panel.Children.Add(HeaderLine(T("Devices"), add));
        if (settings.Devices.Count == 0) panel.Children.Add(Secondary(T("No devices yet")));
        foreach (var d in settings.Devices) panel.Children.Add(DeviceRow(d));
        return Ui.Card(panel);
    }

    private Border DeviceRow(ShakerDevice d)
    {
        var body = new StackPanel();
        var chevron = Chevron(d.Expanded, () => { d.Expanded = !d.Expanded; Save(); RenderLeft(); });
        var meter = new MiniMeter { Margin = new Thickness(8, 0, 0, 0) };
        deviceMeters[d.Key] = meter;
        var name = new TextBlock { Text = d.Name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = $"{TransducerType.Of(d.Type).Name} · {AddDeviceWindow.ChannelNames.First(c => c.Key == d.Channels).Value}" };
        var where = new TextBlock { Text = AddDeviceWindow.PositionNames.First(p => p.Key == d.Position).Value + (d.Channels == Channels.Split ? " · " + T("Split") : ""),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        where.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        var head = new DockPanel();
        DockPanel.SetDock(chevron, Dock.Left);
        head.Children.Add(chevron);
        DockPanel.SetDock(meter, Dock.Right);
        head.Children.Add(meter);
        DockPanel.SetDock(where, Dock.Right);
        head.Children.Add(where);
        head.Children.Add(name);
        body.Children.Add(head);
        // Test, then the volume on the same line
        var test = new Button { Content = T("Test"), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = F("{0} Hz for a second", d.Big > 0 ? d.Big : TransducerType.Of(d.Type).PeakHz) };
        AutomationProperties.SetName(test, F("Test {0}", d.Name));
        test.Click += (_, _) => engine.TestDevice(d);
        var volumeRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(test, Dock.Left);
        volumeRow.Children.Add(test);
        volumeRow.Children.Add(new VolumeControl(d.Name, d, hotkeys, Save));
        body.Children.Add(volumeRow);
        var problem = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        problem.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
        deviceProblems[d.Key] = problem;
        body.Children.Add(problem);

        if (d.Expanded)
        {
            var label = new TextBox { Text = d.Name, VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(label, T("Name"));
            label.LostFocus += (_, _) =>
            {
                string n = label.Text.Trim();
                if (n.Length == 0 || n == d.Name) { label.Text = d.Name; return; }
                d.Name = n;
                Structure();
            };
            label.KeyDown += (_, e) => { if (e.Key == Key.Enter) Keyboard.ClearFocus(); };
            body.Children.Add(Field(T("Name"), label));
            body.Children.Add(Field(T("Hardware"), HardwareBox(d)));
            var type = new ComboBox { ItemsSource = TransducerType.All, DisplayMemberPath = nameof(TransducerType.Name), SelectedItem = TransducerType.Of(d.Type) };
            type.SelectionChanged += (_, _) =>
            {
                if (type.SelectedItem is not TransducerType t || t.Id == d.Type) return;
                d.Type = t.Id;
                d.MinHz = t.MinHz;
                d.MaxHz = t.MaxHz;
                d.BigHz = null;
                Structure();
            };
            body.Children.Add(Field(T("Transducer"), type));
            var channels = new ComboBox { ItemsSource = AddDeviceWindow.ChannelNames, DisplayMemberPath = "Value", SelectedValuePath = "Key", SelectedValue = d.Channels };
            channels.SelectionChanged += (_, _) =>
            {
                if (channels.SelectedValue is Channels c && c != d.Channels) { d.Channels = c; Structure(); }
            };
            var position = new ComboBox { ItemsSource = AddDeviceWindow.PositionNames, DisplayMemberPath = "Value", SelectedValuePath = "Key", SelectedValue = d.Position,
                ToolTip = T("The wheels it stands for") };
            position.SelectionChanged += (_, _) =>
            {
                if (position.SelectedValue is Position at && at != d.Position) { d.Position = at; Structure(); }
            };
            body.Children.Add(Field(T("Position"), position));
            body.Children.Add(Field(T("Channels"), channels));
            body.Children.Add(SliderRow(T("Low"), 5, 200, 1, d.MinHz, v => $"{v:0} Hz", v => { d.MinHz = (int)v; if (d.MaxHz <= d.MinHz) d.MaxHz = d.MinHz + 1; Save(); }, T("Nothing lower is sent to it")));
            body.Children.Add(SliderRow(T("High"), 10, 250, 1, d.MaxHz, v => $"{v:0} Hz", v => { d.MaxHz = (int)v; Save(); }, T("Nothing higher is sent to it")));
            body.Children.Add(SliderRow(T("Big Effects"), 0, 120, 1, d.Big, v => v < 1 ? T("Off") : $"{v:0} Hz", v => { d.BigHz = (int)v; Save(); },
                T("Curbs, Impacts and Crashes play at it (Off: their own Hz)")));
            var buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(ConfirmButton(T("Remove"), () =>
            {
                settings.Devices.Remove(d);
                foreach (var p in settings.Profiles) foreach (var e in p.Effects) { e.Off.Remove(d.Key); e.Levels.Remove(d.Key); }
                Logging.Log.Here.Info($"Shaker: device {d.Name} removed");
                Structure();
            }));
            body.Children.Add(buttons);
        }
        return Row(body);
    }

    /// <summary>The playback device a device plays on: Windows' devices listed as it opens (with Voicemeeter's
    /// that can take a second); one that isn't plugged in shows as it.</summary>
    private ComboBox HardwareBox(ShakerDevice d)
    {
        var current = new DeviceChoice(d.DeviceId, d.Hardware, F("{0} (not connected)", d.Hardware));
        var box = new ComboBox { ItemsSource = new[] { current }, DisplayMemberPath = nameof(DeviceChoice.Display), SelectedIndex = 0,
            ToolTip = T("The playback device it plays on") };
        AutomationProperties.SetName(box, T("Hardware"));
        bool listed = false;
        void List()
        {
            if (listed) return;
            listed = true;
            List<DeviceInfo> list;
            try { using var service = new DeviceService(); list = service.GetDevices(); }
            catch (Exception ex) { Logging.Log.Here.Warn("Shaker: devices not listed: " + ex.Message); return; }
            var items = list.Select(i => new DeviceChoice(i.Id, i.Name, i.Name)).ToList();
            if (items.All(i => i.Id != d.DeviceId)) items.Insert(0, current);
            box.ItemsSource = items;
            box.SelectedItem = items.First(i => i.Id == d.DeviceId);
        }
        box.DropDownOpened += (_, _) => List();
        box.GotKeyboardFocus += (_, _) => List();
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is not DeviceChoice c || c.Id == d.DeviceId) return;
            var was = d.Name;
            HardwareMatch.Move(d, c.Id, c.Name);
            Logging.Log.Here.Info($"Shaker: device {was} now plays on {c.Name}");
            ShakerDevice.Relinked();
            // (after the drop-down has closed)
            Dispatcher.BeginInvoke(Structure);
        };
        return box;
    }

    private sealed record DeviceChoice(string Id, string Name, string Display)
    {
        public override string ToString() => Display;
    }

    // ---- right: the effects ----

    private Border EffectsCard()
    {
        var panel = new StackPanel();
        var add = Icon("", T("Add Effect"));
        ((TextBlock)add.Content).SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        add.Click += (_, _) =>
        {
            if (Active is not { } p) return;
            var menu = new ContextMenu { PlacementTarget = add, Placement = PlacementMode.Bottom };
            foreach (var info in EffectKinds.All.Where(i => !i.NotIn.Contains(p.Game)))
            {
                var item = new MenuItem { Header = info.Title, ToolTip = info.Tip };
                item.Click += (_, _) =>
                {
                    var e = EffectKinds.Create(info.Kind, p.Game);
                    e.Expanded = true;
                    p.Effects.Add(e);
                    Structure();
                };
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        };
        var wizard = Icon("", T("Level Wizard"), T("Level Wizard: each effect in turn, set by shortcuts while you drive"));
        wizard.Click += (_, _) => OpenWizard();
        // (the profile is the module's, on the Profiles tab: its effects go back to its game's own here)
        var reset = Icon("", T("Reset Effects"), T("Reset Effects: back to the game's own effects and settings"));
        DaisysApp.Shared.ConfirmButton.ArmIcon(reset, () =>
        {
            if (Active is not { } p) return;
            p.Effects = DefaultProfiles.For(p.Game).Effects;
            Structure();
        });
        // next / previous effect, highlight it, mute it, its volume, from the wheel
        var keys = HotkeyWindow.Button(T("Effect Shortcuts"), () => picker.Keys, picker.Shown);
        keys.Margin = new Thickness(0, 0, 4, 0);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(reset);
        buttons.Children.Add(wizard);
        buttons.Children.Add(keys);
        buttons.Children.Add(add);
        panel.Children.Add(HeaderLine(T("Effects"), buttons));
        panel.Children.Add(effectsStack);
        return Ui.Card(panel);
    }

    private void RenderEffects()
    {
        effectsStack.Children.Clear();
        effectMeters.Clear();
        if (Active is not { } p) return;
        if (p.Effects.Count == 0) effectsStack.Children.Add(Secondary(T("No effects")));
        foreach (var e in p.Effects) effectsStack.Children.Add(EffectRow(p, e));
    }

    private Border EffectRow(ShakerProfile p, ShakerEffect e)
    {
        var info = EffectKinds.Of(e.Kind);
        var body = new StackPanel();
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        // (the slider no longer than this on wide screens)
        head.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 560 });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) });

        var grip = new TextBlock { Text = "", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.SizeAll, Padding = new Thickness(2, 4, 6, 4),
            Background = Brushes.Transparent, ToolTip = T("Drag to move") };
        grip.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        grip.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        head.Children.Add(grip);
        var chevron = Chevron(e.Expanded, () => { e.Expanded = !e.Expanded; Save(); RenderEffects(); });
        Grid.SetColumn(chevron, 1);
        head.Children.Add(chevron);
        bool showing = Picked == e;
        var name = new TextBlock { Text = info.Title, FontWeight = showing ? FontWeights.Bold : FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, ToolTip = info.Tip, TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(name, 2);
        head.Children.Add(name);
        var meter = new MiniMeter { Margin = new Thickness(0, 0, 8, 0) };
        meter.Bright = showing;
        effectMeters[e.Key] = meter;
        Grid.SetColumn(meter, 3);
        head.Children.Add(meter);
        var volume = new VolumeControl(info.Title, e, hotkeys, Save);
        Grid.SetColumn(volume, 4);
        head.Children.Add(volume);
        body.Children.Add(head);

        if (e.Expanded)
        {
            var settingsPanel = new StackPanel { Margin = new Thickness(30, 6, 0, 0) };
            Grid.SetIsSharedSizeScope(settingsPanel, true);
            foreach (var param in info.Params)
                settingsPanel.Children.Add(SliderRow(param.Label, param.Min, param.Max, param.Step, param.Get(e), param.Show, v => { param.Set(e, v); Save(); }, param.Tip));
            // each device: on or off for this effect, and how much of it goes there
            if (settings.Devices.Count > 0)
                settingsPanel.Children.Add(new TextBlock { Text = T("Plays On"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 2) });
            foreach (var d in settings.Devices) settingsPanel.Children.Add(DeviceLevel(e, d));
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
            var test = new Button { Content = T("Test"), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 5, 5) };
            test.Click += (_, _) =>
            {
                engine.Test(e);
                // (since 3.28.0) off on every device in Plays On: nothing to feel
                if (engine.Signals.FirstOrDefault(x => x.Effect == e) is { } sig && sig.Nowhere(settings.Devices))
                    DaisysApp.Shell.Notifications.Show(T("Shaker"), F("{0} plays on no device (Plays On)", info.Title));
            };
            buttons.Children.Add(test);
            buttons.Children.Add(ConfirmButton(T("Remove"), () => { p.Effects.Remove(e); Structure(); }));
            settingsPanel.Children.Add(buttons);
            // (kept as wide as the slider above, on wide screens)
            var holder = new Grid();
            holder.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 840 });
            holder.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) });
            holder.Children.Add(settingsPanel);
            body.Children.Add(holder);
        }

        var row = Row(body);
        if (showing)
        {
            // the Level Wizard's step: outlined in the accent colour
            row.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            row.BorderThickness = new Thickness(2);
        }
        // dragged by the grip, dropped on another effect: before it in its top half, after it in its bottom half
        grip.PreviewMouseLeftButtonDown += (_, a) => { dragStart = a.GetPosition(this); dragKey = e.Key; };
        grip.PreviewMouseMove += (_, a) =>
        {
            if (a.LeftButton != MouseButtonState.Pressed || dragKey != e.Key) return;
            var at = a.GetPosition(this);
            if (Math.Abs(at.X - dragStart.X) < 4 && Math.Abs(at.Y - dragStart.Y) < 4) return;
            dragKey = null;
            row.Opacity = 0.5;
            try { DragDrop.DoDragDrop(row, new DataObject(DragFormat, e.Key), DragDropEffects.Move); }
            finally { row.Opacity = 1; }
        };
        row.AllowDrop = true;
        bool Before(DragEventArgs a) => a.GetPosition(row).Y < row.ActualHeight / 2;
        row.DragOver += (_, a) =>
        {
            bool ok = a.Data.GetData(DragFormat) is string k && k != e.Key;
            a.Effects = ok ? DragDropEffects.Move : DragDropEffects.None;
            if (ok)
            {
                row.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                row.BorderThickness = Before(a) ? new Thickness(1, 3, 1, 1) : new Thickness(1, 1, 1, 3);
            }
            a.Handled = true;
        };
        row.DragLeave += (_, _) => Unmark(row);
        row.Drop += (_, a) =>
        {
            Unmark(row);
            if (a.Data.GetData(DragFormat) is not string k || k == e.Key || p.Effects.FirstOrDefault(x => x.Key == k) is not { } moved) return;
            bool before = Before(a);
            p.Effects.Remove(moved);
            int to = p.Effects.IndexOf(e) + (before ? 0 : 1);
            p.Effects.Insert(Math.Clamp(to, 0, p.Effects.Count), moved);
            a.Handled = true;
            Structure();
        };
        return row;
    }

    /// <summary>One device under an effect's Plays On: its name (on / off for this effect) and its level.</summary>
    private Grid DeviceLevel(ShakerEffect e, ShakerDevice d)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 0) };
        // (the chips as wide as the longest name, so the sliders line up)
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Device" });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        var chip = new ToggleButton { Content = ShortName(d.Name), ToolTip = d.Name, IsChecked = !e.Off.Contains(d.Key), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 8, 0) };
        chip.SetResourceReference(StyleProperty, "ChipToggle");
        double level = e.Levels.TryGetValue(d.Key, out double l) ? l : 1;
        var slider = new Slider { Minimum = 0, Maximum = 100, Value = level * 100, SmallChange = 1, LargeChange = 5, VerticalAlignment = VerticalAlignment.Center, IsEnabled = chip.IsChecked == true };
        AutomationProperties.SetName(slider, F("{0} level on {1}", EffectKinds.Of(e.Kind).Title, ShortName(d.Name)));
        var value = new TextBlock { Text = $"{level * 100:0}%", TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        chip.Click += (_, _) =>
        {
            if (chip.IsChecked == true) e.Off.Remove(d.Key); else if (!e.Off.Contains(d.Key)) e.Off.Add(d.Key);
            slider.IsEnabled = chip.IsChecked == true;
            engine.RoutingChanged();
            Save();
        };
        slider.ValueChanged += (_, _) =>
        {
            e.Levels[d.Key] = Math.Round(slider.Value / 100, 2);
            value.Text = $"{slider.Value:0}%";
            engine.RoutingChanged();
            Save();
        };
        g.Children.Add(chip);
        Grid.SetColumn(slider, 1);
        g.Children.Add(slider);
        Grid.SetColumn(value, 2);
        g.Children.Add(value);
        return g;
    }

    /// <summary>A device's name without Windows' description in brackets: "ButtKicker (USB Audio)" becomes "ButtKicker".</summary>
    private static string ShortName(string name)
    {
        int at = name.IndexOf(" (", StringComparison.Ordinal);
        return at > 0 ? name[..at] : name;
    }

    private static void Unmark(Border row)
    {
        row.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
        row.BorderThickness = new Thickness(1);
    }

    // ---- pieces ----

    private static Border Row(UIElement child)
    {
        var b = new Border { Child = child, CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 6), BorderThickness = new Thickness(1) };
        b.SetResourceReference(Border.BackgroundProperty, "RoomBrush");
        b.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
        return b;
    }

    /// <summary>An icon button, named for screen readers, its tooltip the name unless it has one of its own.</summary>
    private static Button Icon(string glyph, string name, string? tip = null)
    {
        var b = VolumeControl.IconButton(glyph);
        b.Margin = new Thickness(0, 0, 4, 0);
        b.ToolTip = tip ?? name;
        AutomationProperties.SetName(b, name);
        return b;
    }

    private static Button Chevron(bool open, Action toggle)
    {
        var b = VolumeControl.IconButton(open ? "" : "");
        ((TextBlock)b.Content).FontSize = 11;
        b.ToolTip = open ? T("Fold") : T("Open");
        AutomationProperties.SetName(b, open ? T("Fold") : T("Open"));
        b.Click += (_, _) => toggle();
        return b;
    }

    private static Grid SliderRow(string label, double min, double max, double step, double value, Func<double, string> show, Action<double> set, string? tip = null)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 0), ToolTip = tip };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(l);
        var s = new Slider { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), TickFrequency = step, IsSnapToTickEnabled = true, SmallChange = step, LargeChange = step * 5, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(s, label);
        var v = new TextBlock { Text = show(value), TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        s.ValueChanged += (_, _) => { v.Text = show(s.Value); set(s.Value); };
        Grid.SetColumn(s, 1);
        g.Children.Add(s);
        Grid.SetColumn(v, 2);
        g.Children.Add(v);
        return g;
    }

    private static Grid Field(string label, FrameworkElement control)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(control, 1);
        g.Children.Add(control);
        return g;
    }

    private static DockPanel HeaderLine(string text, UIElement right)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(right, Dock.Right);
        d.Children.Add(right);
        var h = Ui.Header(text);
        h.Margin = new Thickness(0);
        h.VerticalAlignment = VerticalAlignment.Center;
        d.Children.Add(h);
        return d;
    }

    private static TextBlock Secondary(string text) => Ui.Secondary(text);

    /// <summary>Core's Confirm? button, spaced as this tab's buttons.</summary>
    private static Button ConfirmButton(string text, Action confirmed, string? tip = null)
    {
        var b = DaisysApp.Shared.ConfirmButton.Make(text, confirmed, tip);
        b.Padding = new Thickness(8, 3, 8, 3);
        b.Margin = new Thickness(0, 0, 5, 5);
        return b;
    }
}
