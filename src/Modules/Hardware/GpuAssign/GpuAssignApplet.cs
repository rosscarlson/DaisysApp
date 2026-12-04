using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DaisysApp.Applets.Hardware.Performance;
using DaisysApp.Logging;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Hardware.GpuAssign;

/// <summary>
/// GPU Assign, a sub-tab of the Hardware tab (since 4.28.0): programs kept on a graphics card, each with its card, what
/// it's on now, and Restart when that's another (the title bar's bubble says so too); Add… picks a running program,
/// then a card. The work is <see cref="GpuPrefs"/>', shared with Performance's Restart on….
/// </summary>
public sealed class GpuAssignApplet : IApplet
{
    private readonly GpuPrefs prefs = GpuPrefs.Shared;
    private readonly StackPanel list = new();
    private readonly TextBlock problem = Ui.Note("", 8);
    private readonly FrameworkElement view;

    public GpuAssignApplet()
    {
        Button add = null!;
        add = Ui.IconButton("", T("Add…"), T("Pick a program, then its GPU"), () => Add(add), accent: true);
        var bubble = new CheckBox { Content = T("Title bar bubble"), IsChecked = prefs.Settings.Bubble, Margin = new Thickness(0, 14, 0, 0),
            ToolTip = T("While a program is on the wrong GPU") };
        Ui.OnToggle(bubble, prefs.SetBubble);
        problem.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
        problem.Visibility = Visibility.Collapsed;
        var panel = new StackPanel();
        panel.Children.Add(Ui.HeaderRow(T("Programs kept on a GPU"), Ui.Spaced(add)));
        if (prefs.Gpus.Count < 2) panel.Children.Add(Ui.Note(T("Only one GPU found"), 6));
        panel.Children.Add(list);
        panel.Children.Add(problem);
        panel.Children.Add(bubble);
        view = Ui.Page(Ui.Card(panel));
        prefs.Changed += Changed;
        Show();
    }

    public FrameworkElement View => view;
    public FrameworkElement? SettingsView => null;

    public void Start() => prefs.Start();

    private void Changed() => view.Dispatcher.BeginInvoke(Show);

    /// <summary>
    /// A program: typed (Type a name…), one with a window, or any other running (since 4.28.1: helpers such as
    /// discord_clips.exe have none); then the GPU to keep it on.
    /// </summary>
    private void Add(FrameworkElement anchor)
    {
        var kept = prefs.Settings.Rules.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        MenuItem Item(string text, Action click, bool on = true)
        {
            var item = new MenuItem { Header = text, IsEnabled = on };
            item.Click += (_, _) => click();
            return item;
        }
        menu.Items.Add(Item(T("Type a name…"), () =>
        {
            var typed = Ui.Prompt(view, T("Add a program"), T("Its file's name, e.g. discord_clips.exe"), "", T("Next"));
            var list = new List<string>();
            if (typed != null && Ui.AddPrograms(list, [typed])) PickGpu(anchor, list[0]);
        }));
        menu.Items.Add(new Separator());
        var windowed = RunningPrograms.Windowed();
        foreach (var n in windowed) menu.Items.Add(Item(n, () => PickGpu(anchor, n), !kept.Contains(n)));
        var others = new MenuItem { Header = T("Other running programs") };
        foreach (var n in RunningPrograms.Get().Processes.Where(p => p.Pid > 4 && !NotPrograms.Contains(p.Name)).Select(p => p.Name + ".exe")
                     .Distinct(StringComparer.OrdinalIgnoreCase).Where(n => !windowed.Contains(n, StringComparer.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase))
            others.Items.Add(Item(n, () => PickGpu(anchor, n), !kept.Contains(n)));
        menu.Items.Add(others);
        menu.IsOpen = true;
    }

    /// <summary>Windows' own processes that have no program file.</summary>
    private static readonly HashSet<string> NotPrograms = new(StringComparer.OrdinalIgnoreCase) { "Idle", "System", "Registry", "Secure System", "Memory Compression" };

    private void PickGpu(FrameworkElement anchor, string name)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        foreach (var g in prefs.Gpus)
        {
            var item = new MenuItem { Header = Label(g) };
            item.Click += (_, _) => prefs.ChooseByName(name, g);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private static string Label(Gpu g) => F("GPU {0}: {1}", g.Index, g.Name);

    private void Problem(string? text)
    {
        problem.Text = text ?? "";
        problem.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Show()
    {
        list.Children.Clear();
        if (prefs.Settings.Rules.Count == 0)
        {
            list.Children.Add(Ui.Note(T("No programs kept on a GPU"), 10));
            return;
        }
        var statuses = prefs.Statuses;
        foreach (var (name, rule) in prefs.Settings.Rules.OrderBy(r => r.Key, StringComparer.OrdinalIgnoreCase))
            list.Children.Add(Row(name, rule, statuses.GetValueOrDefault(name)));
    }

    /// <summary>A program: its name, its GPU, what it's on now, Restart (when that's another GPU) and Remove.</summary>
    private FrameworkElement Row(string name, GpuRule rule, GpuStatus? status)
    {
        var title = new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Width = 180,
            TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = rule.Path };
        var own = prefs.GpuOf(rule);
        var choices = prefs.Gpus.Select(g => (Label(g), g.Adapter)).ToList();
        if (own == null) choices.Insert(0, (F("{0} (not found)", rule.Gpu), rule.Adapter));
        var gpu = Ui.Choice(choices, rule.Adapter, adapter =>
        {
            if (prefs.Gpus.FirstOrDefault(g => g.Adapter == adapter) is { } g && adapter != rule.Adapter) prefs.Choose(rule.Path, g);
        }, 260);
        AutomationProperties.SetName(gpu, F("{0}'s GPU", name));
        gpu.Margin = new Thickness(8, 0, 0, 0);

        var now = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        now.Text = status switch
        {
            null or { Running: false } => T("Not running"),
            { On: null } => T("Running"),
            { Wrong: true } => F("On GPU {0}: restart it", status.On.Index),
            _ => F("On GPU {0}", status.On.Index),
        };
        now.ToolTip = status?.Who is { } who ? $"{who}: {status.On?.Name}" : status?.On?.Name;
        if (status?.Wrong == true) now.Foreground = Ui.Brush(TitleBadges.Amber);
        else now.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        if (status?.Wrong == true)
            buttons.Children.Add(Ui.Spaced(Ui.Button(T("Restart"), () => Restart(name), F("Close {0} and start it again", name), accent: true)));
        buttons.Children.Add(Ui.Spaced(ConfirmButton.Make(T("Remove"), () => prefs.Forget(rule.Path))));
        var row = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Right);
        row.Children.Add(buttons);
        row.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { title, gpu, now } });
        return row;
    }

    private void Restart(string name)
    {
        Problem(null);
        prefs.Restart(name).ContinueWith(t =>
        {
            if (t.Exception?.InnerException is { } ex)
            {
                Log.Here.Warn($"GPU Assign: restarting {name}", ex);
                view.Dispatcher.BeginInvoke(() => Problem(F("{0} couldn't be restarted: {1}", name, ex.Message)));
            }
        });
    }

    public void SaveSettings() => prefs.Settings.Save();

    public void Dispose()
    {
        prefs.Changed -= Changed;
        prefs.Stop();
    }
}
