using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// Audio → Noise: the mic, the game's sound to take out of it and where the cleaned mic goes, with the options; under
/// them the three levels live, how much it's taking out and what it costs.
/// </summary>
public sealed class NoiseView : UserControl
{
    private readonly NoiseTool tool;
    private NoiseSettings S => tool.Settings;
    private readonly Button power;
    private readonly TextBlock state = Ui.Secondary("", wrap: true);
    private readonly ToggleButton bypass, listen;
    private readonly (ProgressBar Bar, TextBlock Value) micMeter, refMeter, outMeter;
    private readonly TextBlock removed = new() { FontSize = 22, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock cpu = Ui.Secondary();
    private bool loading;
    private double? removedAverage;

    public NoiseView(NoiseTool tool)
    {
        this.tool = tool;
        loading = true;

        // ---- what goes where
        power = Ui.IconButton("", T("Start"), null, () => tool.SetOn(!S.On), accent: true);
        var head = Ui.HeaderRow(T("Noise"), power);
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 460 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        void Row(string label, FrameworkElement control, string? tip = null)
        {
            int r = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 16, 4), ToolTip = tip };
            control.Margin = new Thickness(0, 4, 0, 4);
            if (tip != null) control.ToolTip = tip;
            Grid.SetRow(l, r);
            Grid.SetRow(control, r);
            Grid.SetColumn(control, 1);
            grid.Children.Add(l);
            grid.Children.Add(control);
        }
        Row(T("Microphone"), Devices(() => S.Mic, v => S.Mic = v, () => Choices(true, T("Windows default"))));
        Row(T("Take out"), Devices(() => S.Reference, v => S.Reference = v, ReferenceChoices),
            T("Where the game plays (its sound is taken out of the mic)"));
        Row(T("Send to"), Devices(() => S.Output, v => S.Output = v, () => Choices(false, null)),
            T("A Voicemeeter virtual input routed only to a B bus, or a virtual cable: its output is Discord's microphone"));
        var keep = Ui.Choice(new[] { (T("Off"), 0), (T("Balanced"), 1), (T("Most"), 2) }, Math.Clamp(S.KeepVoice, 0, 2),
            v => { S.KeepVoice = v; tool.Restart(); }, 160);
        keep.HorizontalAlignment = HorizontalAlignment.Left;
        Row(T("Keep my voice"), keep, T("While you talk over a loud game: more keeps your voice whole and lets more of the game through"));
        var noise = Ui.Choice(new[] { (T("Off"), -1), (T("Low"), 0), (T("Moderate"), 1), (T("High"), 2), (T("Very high"), 3) }, S.Noise,
            v => { S.Noise = v; tool.Restart(); }, 160);
        noise.HorizontalAlignment = HorizontalAlignment.Left;
        Row(T("Noise suppression"), noise, T("Steady noise too: fans, hum, keyboard"));
        var autoGain = Ui.Chip(T("Auto level"), S.AutoGain, T("Evens out the mic's level"));
        autoGain.HorizontalAlignment = HorizontalAlignment.Left;
        Ui.OnToggle(autoGain, on => { if (loading) return; S.AutoGain = on; tool.Restart(); });
        Row(T("Level"), GainRow());
        Row("", autoGain);
        state.Margin = new Thickness(0, 8, 0, 0);
        var setupCard = Ui.Card(new StackPanel { Children = { head, grid, state } }, new Thickness(0, 0, 0, 12));

        // ---- live
        micMeter = Meter();
        refMeter = Meter();
        outMeter = Meter();
        var meters = new Grid();
        meters.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        meters.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 460 });
        meters.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        int row = 0;
        foreach (var (label, m) in new[] { (T("Mic"), micMeter), (T("Game"), refMeter), (T("Cleaned"), outMeter) })
        {
            meters.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var l = new TextBlock { Text = label, Margin = new Thickness(0, 4, 16, 4), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(l, row); Grid.SetRow(m.Bar, row); Grid.SetRow(m.Value, row);
            Grid.SetColumn(m.Bar, 1); Grid.SetColumn(m.Value, 2);
            meters.Children.Add(l); meters.Children.Add(m.Bar); meters.Children.Add(m.Value);
            row++;
        }
        bypass = Ui.Chip(T("Bypass"), false, T("The mic as it is, to compare"));
        Ui.OnToggle(bypass, on => { if (!loading) tool.SetBypass(on); });
        listen = Ui.Chip(T("Listen"), false, T("The cleaned mic on the app's output too (Settings → General → Audio): use headphones"));
        Ui.OnToggle(listen, on => { if (!loading) tool.Engine.Listen(on); });
        var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0), Children = { bypass, listen } };
        var numbers = new StackPanel { Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { removed, cpu } };
        removed.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
        removed.ToolTip = T("Taken out of the mic while the game plays");
        var liveRow = new DockPanel();
        DockPanel.SetDock(numbers, Dock.Right);
        liveRow.Children.Add(numbers);
        liveRow.Children.Add(meters);
        var liveCard = Ui.Card(new StackPanel { Children = { liveRow, chips } }, T("Live"));

        Content = Ui.Page(new StackPanel { Children = { setupCard, liveCard } });
        tool.Changed += ShowState;
        Ui.Every(this, 100, Tick);
        loading = false;
        ShowState();
    }

    private FrameworkElement GainRow()
    {
        var value = new TextBlock { Width = 60, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        var slider = new Slider { Minimum = -12, Maximum = 12, Value = 20 * Math.Log10(Math.Max(S.Gain, 0.01)), Width = 240, VerticalAlignment = VerticalAlignment.Center, TickFrequency = 1, IsSnapToTickEnabled = true };
        void Show() => value.Text = $"{slider.Value:+0;-0;0} dB";
        slider.ValueChanged += (_, _) =>
        {
            Show();
            S.Gain = Math.Pow(10, slider.Value / 20);
            tool.Engine.Gain = (float)S.Gain;
            S.SaveSoon();
        };
        Show();
        return new StackPanel { Orientation = Orientation.Horizontal, Children = { slider, value } };
    }

    private static (ProgressBar, TextBlock) Meter()
    {
        var bar = Ui.Bar(8);
        bar.Maximum = 60;
        bar.VerticalAlignment = VerticalAlignment.Center;
        var text = Ui.Secondary();
        text.HorizontalAlignment = HorizontalAlignment.Right;
        text.VerticalAlignment = VerticalAlignment.Center;
        return (bar, text);
    }

    /// <summary>A device list, filled again each time it's opened (devices come and go); a pick restarts it.</summary>
    private ComboBox Devices(Func<string> get, Action<string> set, Func<List<(string Text, string Id)>> list)
    {
        var box = new ComboBox();
        bool filling = false;
        void Fill()
        {
            filling = true;
            var items = list();
            string current = get();
            if (current != "" && !items.Any(i => i.Id == current)) items.Insert(0, (T("(not connected)"), current));
            if (current == "" && !items.Any(i => i.Id == "")) items.Insert(0, (T("(pick one)"), ""));
            box.Items.Clear();
            foreach (var (text, id) in items) box.Items.Add(new ComboBoxItem { Content = text, Tag = id });
            box.SelectedItem = box.Items.Cast<ComboBoxItem>().First(i => (string)i.Tag == current);
            filling = false;
        }
        Fill();
        box.DropDownOpened += (_, _) => Fill();
        box.SelectionChanged += (_, _) =>
        {
            if (filling || box.SelectedItem is not ComboBoxItem { Tag: string id } || id == get()) return;
            set(id);
            tool.Restart();
        };
        return box;
    }

    private static List<(string, string)> Choices(bool input, string? defaultText)
    {
        var list = new List<(string, string)>();
        if (defaultText != null) list.Add((defaultText, ""));
        foreach (var d in AppAudio.Devices(input)) list.Add((input ? WithBus(d.Name) : d.Name, d.Id));
        return list;
    }

    /// <summary>Voicemeeter's recording devices with the bus they carry, as its buttons call it (newer ones say it already).</summary>
    private static string WithBus(string name)
    {
        foreach (var (start, bus) in new[] { ("VoiceMeeter Output", "B1"), ("VoiceMeeter Aux Output", "B2"), ("VoiceMeeter VAIO3 Output", "B3") })
            if (name.StartsWith(start, StringComparison.OrdinalIgnoreCase)) return $"{bus}: {name}";
        return name;
    }

    /// <summary>Playback devices (heard through their loopback), then recording devices such as Voicemeeter's Out B buses.</summary>
    private static List<(string, string)> ReferenceChoices()
    {
        var list = Choices(false, T("Windows default playback"));
        foreach (var d in AppAudio.Devices(true)) list.Add((WithBus(d.Name) + " " + T("(recording)"), "in:" + d.Id));
        return list;
    }

    private void ShowState()
    {
        loading = true;
        var e = tool.Engine;
        string word = S.On ? T("Stop") : T("Start");
        ((TextBlock)((StackPanel)power.Content).Children[1]).Text = word;
        System.Windows.Automation.AutomationProperties.SetName(power, word);
        bypass.IsChecked = e.Bypass;
        if (!e.Running) listen.IsChecked = false;
        state.Text = e.Error ?? (e.Running ? T("On") : S.On ? T("Starting…") : T("Off"));
        state.SetResourceReference(TextBlock.ForegroundProperty, e.Error != null ? "ErrorTextBrush" : "SecondaryTextBrush");
        loading = false;
    }

    private void Tick()
    {
        var e = tool.Engine;
        if (!e.Running)
        {
            foreach (var m in new[] { micMeter, refMeter, outMeter }) { m.Bar.Value = 0; m.Value.Text = ""; }
            removed.Text = "";
            cpu.Text = "";
            removedAverage = null;
            return;
        }
        var s = e.TakeStats();
        void Set((ProgressBar Bar, TextBlock Value) m, double db)
        {
            m.Bar.Value = Math.Clamp(db + 60, 0, 60);
            m.Value.Text = db <= -99 ? "" : $"{db:0} dB";
        }
        Set(micMeter, s.Mic);
        Set(refMeter, s.Reference);
        Set(outMeter, s.Output);
        if (s.Removed is { } r)
        {
            removedAverage = removedAverage is { } a ? a * 0.85 + r * 0.15 : r;
            removed.Text = F("−{0:0} dB", Math.Max(0, removedAverage.Value));
        }
        cpu.Text = F("CPU {0:0.0}% of a core", s.Cpu);
    }
}
