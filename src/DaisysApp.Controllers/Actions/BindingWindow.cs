using System.Windows;
using System.Windows.Controls;
using DaisysApp.Theming;
using Microsoft.Win32;

namespace DaisysApp.Controllers;

/// <summary>What one input does: keys (held, tapped, repeated or toggled, and other keys for a long press), mouse
/// movement, a program to run, or a profile to switch to. <see cref="Result"/> is null for "nothing". Button2Key Remote
/// (linked into its project) uses it for its buttons, with <paramref name="switchTexts"/> making the last choice "Show a
/// ButtScreen", and <c>joysticks</c> adding "Press a joystick button" (a button box's own joysticks) second.</summary>
public sealed class BindingWindow : Window
{
    private readonly J2KAction a;
    private readonly ComboBox kind = new() { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly StackPanel keysPanel = new(), macroPanel = new(), mousePanel = new(), runPanel = new(), profilePanel = new(), joyPanel = new(), mediaPanel = new(), pluginPanel = new();
    // the "What it does" list, in its order (the last entry, after these, is "Nothing")
    private readonly List<ActionKind> kinds = new() { ActionKind.Keys, MediaKey, ActionKind.Macro, ActionKind.Mouse, ActionKind.Run, ActionKind.Profile };
    /// <summary>"Press a media key", this window's own choice: saved as Keys with that one key, so whatever reads or
    /// presses an action needs nothing new.</summary>
    private const ActionKind MediaKey = (ActionKind)100;
    private readonly ComboBox media = new() { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly CheckBox mediaRepeat = new() { Content = T("Repeat while it's held") };
    private static readonly List<KeyDef> mediaKeys = KeyCatalog.All.Where(k => k.Group == KeyGroup.Media).ToList();
    private readonly StackPanel stepList = new();
    private readonly ScrollViewer stepScroll = new() { MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private List<MacroStep> steps = new();
    private int macroHold;
    private readonly bool mediaRepeated;
    private KeyPicker? firstPicker;
    private readonly CheckBox sameGap = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox mode = new() { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly FrameworkElement pressRow, repeatRow, repeatDelayRow, longRow;
    private readonly TextBlock modeHint = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 10) };
    private readonly CheckBox longPress = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBox description = new();
    private readonly FrameworkElement descriptionRow;

    /// <summary>(4.33.0b) Shows a Description box at the top (the action's <see cref="J2KAction.Description"/>: words
    /// for what it does, shown on the device's screen while it's pressed; empty: nothing).</summary>
    public bool AskDescription
    {
        get => descriptionRow.Visibility == Visibility.Visible;
        set => descriptionRow.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    public J2KAction? Result { get; private set; }

    /// <param name="switchTexts">The Switch profile choice's own words (its name in the list, its label and its hint), when
    /// it switches something else.</param>
    /// <param name="joysticks">How many joysticks the device has (the button box's): above 0 offers "Press a joystick
    /// button" second.</param>
    /// <param name="commands">The device's own commands, offered beside switching profile under its choice (a "Does"
    /// list: Select profile, then these); one picked is kept as the action's Profile (its Value, which no profile's name
    /// can be).</param>
    /// <param name="commandTargets">Commands that need one of a list picked too (the button box's Show screen: which
    /// screen): by the command's Value, the row's label and the items; one picked is kept as the command's Value + the
    /// item's Value.</param>
    public BindingWindow(string title, J2KAction? action, IEnumerable<string> profileNames, (string Choice, string Label, string Hint)? switchTexts = null, int joysticks = 0,
        IReadOnlyList<(string Value, string Label)>? commands = null,
        IReadOnlyDictionary<string, (string Label, IReadOnlyList<(string Value, string Label)> Items)>? commandTargets = null)
    {
        a = action?.Clone() ?? new J2KAction();
        Title = title;
        Width = 600;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "WindowBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        SourceInitialized += (_, _) => ThemeManager.ApplyTitleBar(this);

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12), TextTrimming = TextTrimming.CharacterEllipsis });

        foreach (var s in new[] { T("Press keys"), T("Press a media key"), T("Play a macro (keys in order)"), T("Move the mouse"), T("Run a program"), switchTexts?.Choice ?? T("Switch profile"), T("Nothing") }) kind.Items.Add(s);
        if (joysticks > 0)
        {
            kinds.Insert(1, ActionKind.Joystick);
            kind.Items.Insert(1, T("Press a joystick button"));
        }
        // (4.35.1h) a control plugin's command (Voicemeeter's, …), when one's on (or this already is one); before Nothing
        var plugins = PluginActions.All.Where(p => p.Enabled || p.Id.Equals(a.Plugin, StringComparison.OrdinalIgnoreCase)).ToList();
        if (plugins.Count > 0)
        {
            kinds.Add(ActionKind.Plugin);
            kind.Items.Insert(kind.Items.Count - 1, T("Plugin command"));
        }
        // one media key, tapped or repeated, is the media choice's own (anything more to it stays under Press keys)
        int mediaKey = a.Keys.Count == 1 ? mediaKeys.FindIndex(k => k.Id.Equals(a.Keys[0], StringComparison.OrdinalIgnoreCase)) : -1;
        bool isMedia = a.Kind == ActionKind.Keys && mediaKey >= 0 && a.LongMs <= 0 && a.Mode is (PressMode.Tap or PressMode.Repeat);
        kind.SelectedIndex = action == null || action.IsEmpty && action.Kind == ActionKind.Keys ? 0 : kinds.IndexOf(isMedia ? MediaKey : a.Kind);
        description.Text = a.Description ?? "";
        description.ToolTip = T("Optional: shown on the box's screen while it's pressed (empty: nothing)");
        System.Windows.Automation.AutomationProperties.SetName(description, T("Description"));
        descriptionRow = Row(T("Description"), description, stretch: true);
        descriptionRow.Visibility = Visibility.Collapsed;
        panel.Children.Add(descriptionRow);
        panel.Children.Add(Row(T("What it does"), kind));

        // keys
        var keys = new KeyPicker(a.Keys);
        keys.Changed += () => a.Keys = keys.Keys;
        keysPanel.Children.Add(Row(T("Keys"), keys, stretch: true));
        // the way into a macro: these keys become its first step, and the next one is ready for a key
        var toMacro = new Button { Padding = new Thickness(10, 3, 12, 3), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(130, -2, 0, 10),
            ToolTip = T("Press several keys one after another, with pauses between them") };
        var toMacroContent = new StackPanel { Orientation = Orientation.Horizontal };
        var toMacroPlus = new TextBlock { Text = "", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        toMacroPlus.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        toMacroContent.Children.Add(toMacroPlus);
        toMacroContent.Children.Add(new TextBlock { Text = T("Add another key after it (makes a macro)") });
        toMacro.Content = toMacroContent;
        System.Windows.Automation.AutomationProperties.SetName(toMacro, T("Add another key after it (makes a macro)"));
        toMacro.Click += (_, _) =>
        {
            steps = new List<MacroStep>();
            if (keys.Keys.Count > 0) steps.Add(new MacroStep { Keys = keys.Keys.ToList() });
            steps.Add(new MacroStep());
            kind.SelectedIndex = kinds.IndexOf(ActionKind.Macro);
            RenderSteps(focusLast: true);
        };
        keysPanel.Children.Add(toMacro);
        foreach (var s in new[] { T("Hold them while it's held"), T("Tap them once"), T("Repeat while it's held"), T("Toggle: press on, press off") }) mode.Items.Add(s);
        mode.SelectedIndex = (int)a.Mode;
        keysPanel.Children.Add(Row(T("How"), mode));
        modeHint.SetResourceReference(StyleProperty, "SecondaryText");
        keysPanel.Children.Add(modeHint);
        pressRow = Row(T("Each press lasts"), Number(a.PressMs, v => a.PressMs = v, T("ms"), 1, 10000));
        repeatRow = Row(T("Press again every"), Number(a.RepeatMs, v => a.RepeatMs = v, T("ms"), 10, 60000));
        repeatDelayRow = Row(T("First repeat after"), Number(a.RepeatDelayMs, v => a.RepeatDelayMs = v, T("ms (0 = the same)"), 0, 60000));
        keysPanel.Children.Add(pressRow);
        keysPanel.Children.Add(repeatRow);
        keysPanel.Children.Add(repeatDelayRow);

        var longHeader = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };
        longPress.IsChecked = a.LongMs > 0;
        longHeader.Children.Add(longPress);
        longHeader.Children.Add(new TextBlock { Text = T("Long press: held for"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        longHeader.Children.Add(Number(a.LongMs > 0 ? a.LongMs : 500, v => { if (longPress.IsChecked == true) a.LongMs = v; }, T("ms, press these instead:"), 50, 60000));
        keysPanel.Children.Add(longHeader);
        var longKeys = new KeyPicker(a.LongKeys);
        longKeys.Changed += () => a.LongKeys = longKeys.Keys;
        longRow = Row("", longKeys, stretch: true);
        keysPanel.Children.Add(longRow);
        var longHint = new TextBlock { Text = T("With a long press, a short press taps the keys above, and a long one holds these until it's let go."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        longHint.SetResourceReference(StyleProperty, "SecondaryText");
        keysPanel.Children.Add(longHint);
        longPress.Checked += (_, _) => { if (a.LongMs <= 0) a.LongMs = 500; Update(); };
        longPress.Unchecked += (_, _) => { a.LongMs = 0; Update(); };
        mode.SelectionChanged += (_, _) => { a.Mode = (PressMode)Math.Max(mode.SelectedIndex, 0); Update(); };
        panel.Children.Add(keysPanel);

        // media key: once a press, the volume over and over while it's held
        foreach (var k in mediaKeys) media.Items.Add(k.Name);
        media.SelectedIndex = Math.Max(mediaKey, 0);
        bool IsVolume() => mediaKeys[Math.Max(media.SelectedIndex, 0)].Id is "VolumeUp" or "VolumeDown";
        mediaRepeat.IsChecked = mediaRepeated = isMedia && a.Mode == PressMode.Repeat;
        if (!isMedia) mediaRepeat.IsChecked = IsVolume();
        media.SelectionChanged += (_, _) => mediaRepeat.IsChecked = IsVolume();
        mediaPanel.Children.Add(Row(T("Key"), media));
        mediaPanel.Children.Add(Row("", mediaRepeat));
        panel.Children.Add(mediaPanel);

        // macro
        BuildMacro();
        panel.Children.Add(macroPanel);

        // mouse
        mousePanel.Children.Add(Row(T("Left / right"), Number(a.MouseX, v => a.MouseX = v, T("pixels a second (minus = left)"), -20000, 20000)));
        mousePanel.Children.Add(Row(T("Up / down"), Number(a.MouseY, v => a.MouseY = v, T("pixels a second (minus = up)"), -20000, 20000)));
        var mouseHint = new TextBlock { Text = T("On an axis, the speed follows how far it's pushed. For clicks and the wheel, choose Press keys and right-click the keys box."), TextWrapping = TextWrapping.Wrap };
        mouseHint.SetResourceReference(StyleProperty, "SecondaryText");
        mousePanel.Children.Add(mouseHint);
        panel.Children.Add(mousePanel);

        // run
        var program = new TextBox { Text = a.Program ?? "", MinWidth = 300 };
        program.TextChanged += (_, _) => a.Program = program.Text;
        var browse = new Button { Content = T("Browse…"), Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        browse.Click += (_, _) =>
        {
            var dlg = new OpenFileDialog { Filter = T("Programs") + "|*.exe;*.bat;*.cmd;*.lnk|" + T("All files") + "|*.*" };
            if (dlg.ShowDialog(this) == true) program.Text = dlg.FileName;
        };
        var programLine = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        programLine.Children.Add(browse);
        programLine.Children.Add(program);
        runPanel.Children.Add(Row(T("Program"), programLine, stretch: true));
        var args = new TextBox { Text = a.Arguments ?? "" };
        args.TextChanged += (_, _) => a.Arguments = args.Text;
        runPanel.Children.Add(Row(T("Arguments"), args, stretch: true));
        panel.Children.Add(runPanel);

        // profile
        var profile = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var n in profileNames) profile.Items.Add(n);
        bool Targeted(string value) => commandTargets?.ContainsKey(value) == true;
        int command = commands?.ToList().FindIndex(c => c.Value == a.Profile
            || Targeted(c.Value) && a.Profile?.StartsWith(c.Value, StringComparison.Ordinal) == true) ?? -1;
        profile.SelectedItem = command >= 0 ? null : a.Profile;
        if (profile.SelectedIndex < 0 && profile.Items.Count > 0) profile.SelectedIndex = 0;
        var profileRow = Row(switchTexts?.Label ?? T("Switch to"), profile);
        var profileHint = new TextBlock { Text = switchTexts?.Hint ?? T("Until another profile is picked or its game starts."), TextWrapping = TextWrapping.Wrap };
        profileHint.SetResourceReference(StyleProperty, "SecondaryText");
        if (commands is { Count: > 0 })
        {
            // the device's commands beside Select profile
            var does = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
            does.Items.Add(T("Select profile"));
            foreach (var c in commands) does.Items.Add(c.Label);
            does.SelectedIndex = command + 1;
            // (a command that needs one of a list: that list, under it)
            var target = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
            var targetLabel = new TextBlock { Width = 130, VerticalAlignment = VerticalAlignment.Center };
            var targetRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            DockPanel.SetDock(targetLabel, Dock.Left);
            targetRow.Children.Add(targetLabel);
            targetRow.Children.Add(target);
            IReadOnlyList<(string Value, string Label)> targets = Array.Empty<(string, string)>();
            string? filledFor = null;
            string? kept = command >= 0 && Targeted(commands[command].Value) ? a.Profile![commands[command].Value.Length..] : null;
            bool filling = false;
            void ShowDoes()
            {
                bool pick = does.SelectedIndex <= 0;
                profileRow.Visibility = profileHint.Visibility = pick ? Visibility.Visible : Visibility.Collapsed;
                string? value = pick ? null : commands[does.SelectedIndex - 1].Value;
                bool targeted = value != null && Targeted(value);
                targetRow.Visibility = targeted ? Visibility.Visible : Visibility.Collapsed;
                if (targeted && filledFor != value)
                {
                    filledFor = value;
                    var (label, items) = commandTargets![value!];
                    targetLabel.Text = label;
                    targets = items;
                    filling = true;
                    target.Items.Clear();
                    foreach (var t in items) target.Items.Add(t.Label);
                    int at = items.ToList().FindIndex(t => t.Value == kept);
                    target.SelectedIndex = at >= 0 ? at : items.Count > 0 ? 0 : -1;
                    filling = false;
                }
                a.Profile = pick ? profile.SelectedItem as string
                    : targeted ? (target.SelectedIndex >= 0 ? value + targets[target.SelectedIndex].Value : null)
                    : value;
            }
            does.SelectionChanged += (_, _) => ShowDoes();
            target.SelectionChanged += (_, _) =>
            {
                if (filling) return;
                if (target.SelectedIndex >= 0) kept = targets[target.SelectedIndex].Value;
                ShowDoes();
            };
            profile.SelectionChanged += (_, _) => { if (does.SelectedIndex <= 0) a.Profile = profile.SelectedItem as string; };
            profilePanel.Children.Add(Row(T("Does"), does));
            profilePanel.Children.Add(targetRow);
            ShowDoes();
        }
        else
        {
            profile.SelectionChanged += (_, _) => a.Profile = profile.SelectedItem as string;
            a.Profile ??= profile.SelectedItem as string;
        }
        profilePanel.Children.Add(profileRow);
        profilePanel.Children.Add(profileHint);
        panel.Children.Add(profilePanel);

        // joystick
        if (joysticks > 0)
        {
            var joy = new ComboBox { MinWidth = 80 };
            for (int i = 1; i <= joysticks; i++) joy.Items.Add(i);
            joy.SelectedIndex = Math.Clamp((a.Joystick ?? 1) - 1, 0, joysticks - 1);
            a.Joystick = joy.SelectedIndex + 1;
            joy.SelectionChanged += (_, _) => a.Joystick = joy.SelectedIndex + 1;
            joyPanel.Children.Add(Row(T("Joystick"), joy));
            a.JoyButton ??= 1;
            joyPanel.Children.Add(Row(T("Button"), Number(a.JoyButton.Value, v => a.JoyButton = v, T("1 to 128"), 1, 128)));
            var joyHint = new TextBlock { Text = T("The box presses it itself, while it's held: games see a joystick button."), TextWrapping = TextWrapping.Wrap };
            joyHint.SetResourceReference(StyleProperty, "SecondaryText");
            joyPanel.Children.Add(joyHint);
        }
        panel.Children.Add(joyPanel);
        if (plugins.Count > 0) BuildPlugin(plugins);
        panel.Children.Add(pluginPanel);

        kind.SelectionChanged += (_, _) =>
        {
            Update();
            // a new macro: its first box is ready for a key
            if (SelectedKind == ActionKind.Macro && steps.All(s => s.Keys.Count == 0) && firstPicker != null)
                Dispatcher.BeginInvoke(() => firstPicker.Focus(), System.Windows.Threading.DispatcherPriority.Input);
        };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var save = new Button { Content = T("Save"), MinWidth = 90, IsDefault = true };
        save.SetResourceReference(StyleProperty, "AccentButton");
        save.Click += (_, _) => Save();
        var cancel = new Button { Content = T("Cancel"), MinWidth = 90, IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        Content = panel;
        Update();
    }

    private ActionKind? SelectedKind => kind.SelectedIndex >= 0 && kind.SelectedIndex < kinds.Count ? kinds[kind.SelectedIndex] : null;

    private void Update()
    {
        var k = SelectedKind;
        keysPanel.Visibility = k == ActionKind.Keys ? Visibility.Visible : Visibility.Collapsed;
        mediaPanel.Visibility = k == MediaKey ? Visibility.Visible : Visibility.Collapsed;
        macroPanel.Visibility = k == ActionKind.Macro ? Visibility.Visible : Visibility.Collapsed;
        mousePanel.Visibility = k == ActionKind.Mouse ? Visibility.Visible : Visibility.Collapsed;
        runPanel.Visibility = k == ActionKind.Run ? Visibility.Visible : Visibility.Collapsed;
        profilePanel.Visibility = k == ActionKind.Profile ? Visibility.Visible : Visibility.Collapsed;
        joyPanel.Visibility = k == ActionKind.Joystick ? Visibility.Visible : Visibility.Collapsed;
        pluginPanel.Visibility = k == ActionKind.Plugin ? Visibility.Visible : Visibility.Collapsed;
        bool isLong = longPress.IsChecked == true;
        mode.IsEnabled = !isLong;
        var m = (PressMode)Math.Max(mode.SelectedIndex, 0);
        pressRow.Visibility = isLong || m is PressMode.Tap or PressMode.Repeat ? Visibility.Visible : Visibility.Collapsed;
        repeatRow.Visibility = repeatDelayRow.Visibility = !isLong && m == PressMode.Repeat ? Visibility.Visible : Visibility.Collapsed;
        longRow.Visibility = isLong ? Visibility.Visible : Visibility.Collapsed;
        modeHint.Text = isLong ? T("A long press is set below, so a short press taps the keys.") : m switch
        {
            PressMode.Tap => T("One press of the length below, however long it's held."),
            PressMode.Repeat => T("Pressed over and over while it's held, like holding a key down in a text box."),
            PressMode.Toggle => T("The first push holds the keys down; the next lets them go."),
            _ => T("The keys go down when it's pressed and up when it's let go, like a key on the keyboard."),
        };
    }

    private void Save()
    {
        if (SelectedKind is not { } k) { Result = null; DialogResult = true; return; }
        if (k == MediaKey)
        {
            k = ActionKind.Keys;
            longPress.IsChecked = false;
            a.Keys = new() { mediaKeys[Math.Max(media.SelectedIndex, 0)].Id };
            a.Mode = mediaRepeat.IsChecked == true ? PressMode.Repeat : PressMode.Tap;
            // a quick press is one step (the times of one that repeated already are kept)
            if (a.Mode == PressMode.Repeat && !mediaRepeated) (a.PressMs, a.RepeatMs, a.RepeatDelayMs) = (50, 100, 400);
        }
        a.Kind = k;
        if (longPress.IsChecked != true) { a.LongMs = 0; a.LongKeys = new(); }
        // keep only what this kind uses, so the saved file stays readable
        if (a.Kind != ActionKind.Keys) { a.Keys = new(); a.LongKeys = new(); a.LongMs = 0; a.Mode = PressMode.Hold; }
        if (a.Kind == ActionKind.Macro)
        {
            a.Steps = steps.Where(s => s.Keys.Count > 0).ToList();
            a.PressMs = macroHold;
        }
        else { a.Steps = null; a.Loop = false; }
        if (a.Kind != ActionKind.Mouse) a.MouseX = a.MouseY = 0;
        if (a.Kind != ActionKind.Run) a.Program = a.Arguments = null;
        if (a.Kind != ActionKind.Profile) a.Profile = null;
        if (a.Kind != ActionKind.Joystick) a.Joystick = a.JoyButton = null;
        if (a.Kind != ActionKind.Plugin) a.Plugin = a.Command = null;
        if (AskDescription) a.Description = description.Text.Trim() is { Length: > 0 } words ? words : null;
        Result = a.IsEmpty ? null : a;
        DialogResult = true;
    }

    /// <summary>(4.35.1h) Plugin command: the plugin, then one of its commands (or, if it takes them, one typed in).</summary>
    private void BuildPlugin(List<IActionPlugin> plugins)
    {
        var plugin = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var p in plugins) plugin.Items.Add(p.Name);
        var command = new ComboBox { MinWidth = 300, HorizontalAlignment = HorizontalAlignment.Left };
        var custom = new TextBox { ToolTip = T("The plugin's own command, as it takes it (Voicemeeter: a script line like Strip[0].Mute = 1)") };
        System.Windows.Automation.AutomationProperties.SetName(custom, T("Custom command"));
        var customRow = Row(T("Command text"), custom, stretch: true);
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        hint.SetResourceReference(StyleProperty, "SecondaryText");
        bool filling = false;
        IActionPlugin Current() => plugins[Math.Max(plugin.SelectedIndex, 0)];
        void FillCommands()
        {
            filling = true;
            var p = Current();
            command.Items.Clear();
            foreach (var c in p.Commands) command.Items.Add(c.Name);
            if (p.AcceptsCustom) command.Items.Add(T("Custom…"));
            int i = p.Commands.ToList().FindIndex(c => c.Id == a.Command);
            command.SelectedIndex = i >= 0 ? i : p.AcceptsCustom && !string.IsNullOrWhiteSpace(a.Command) ? p.Commands.Count : 0;
            if (command.SelectedIndex >= p.Commands.Count) custom.Text = a.Command ?? "";
            filling = false;
            ShowCommand();
        }
        void ShowCommand()
        {
            var p = Current();
            a.Plugin = p.Id;
            bool isCustom = command.SelectedIndex >= p.Commands.Count;
            customRow.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
            a.Command = isCustom ? custom.Text.Trim() : command.SelectedIndex >= 0 ? p.Commands[command.SelectedIndex].Id : null;
            hint.Text = (p.Enabled ? "" : T("This plugin is off (in ButtonBox → Plugins): it won't do anything until it's on. "))
                + (isCustom ? "" : F("Sends: {0}", a.Command ?? ""));
        }
        int at = plugins.FindIndex(p => p.Id.Equals(a.Plugin, StringComparison.OrdinalIgnoreCase));
        plugin.SelectedIndex = Math.Max(at, 0);
        plugin.SelectionChanged += (_, _) => FillCommands();
        command.SelectionChanged += (_, _) => { if (!filling) ShowCommand(); };
        custom.TextChanged += (_, _) => { if (!filling) ShowCommand(); };
        pluginPanel.Children.Add(Row(T("Plugin"), plugin));
        pluginPanel.Children.Add(Row(T("Command"), command));
        pluginPanel.Children.Add(customRow);
        pluginPanel.Children.Add(hint);
        FillCommands();
    }

    private void BuildMacro()
    {
        steps = (a.Steps ?? new()).Select(s => new MacroStep { Keys = s.Keys.ToList(), PauseMs = s.PauseMs }).ToList();
        if (steps.Count == 0) steps.Add(new MacroStep());
        macroHold = a.Kind == ActionKind.Macro ? a.PressMs : 50;

        var hint = new TextBlock { Text = T("The keys are pressed one after another, top to bottom, each with its own keys box (several keys in one box are pressed together, like Ctrl + C)."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
        hint.SetResourceReference(StyleProperty, "SecondaryText");
        macroPanel.Children.Add(hint);

        var gapLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        sameGap.IsChecked = a.SameGap;
        gapLine.Children.Add(sameGap);
        gapLine.Children.Add(new TextBlock { Text = T("Same pause between every key:"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var gap = Seconds(a.GapMs, v => a.GapMs = v);
        gapLine.Children.Add(gap);
        gapLine.Children.Add(new TextBlock { Text = T("seconds"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        macroPanel.Children.Add(gapLine);
        sameGap.Checked += (_, _) => { a.SameGap = true; RenderSteps(); };
        sameGap.Unchecked += (_, _) => { a.SameGap = false; RenderSteps(); };

        macroPanel.Children.Add(Row(T("Each key is held"), Number(macroHold, v => macroHold = v, T("ms"), 1, 10000)));

        var loop = new ComboBox { MinWidth = 220 };
        loop.Items.Add(T("Play it once"));
        loop.Items.Add(T("Play it over and over while it's held"));
        loop.SelectedIndex = a.Loop ? 1 : 0;
        loop.SelectionChanged += (_, _) => a.Loop = loop.SelectedIndex == 1;
        macroPanel.Children.Add(Row(T("Each press"), loop));

        stepScroll.Content = stepList;
        stepScroll.Margin = new Thickness(0, 4, 0, 0);
        macroPanel.Children.Add(stepScroll);

        var add = new Button { Padding = new Thickness(10, 4, 12, 4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0), ToolTip = T("Add a key at the end") };
        var addContent = new StackPanel { Orientation = Orientation.Horizontal };
        var plus = new TextBlock { Text = "", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        plus.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        addContent.Children.Add(plus);
        addContent.Children.Add(new TextBlock { Text = T("Add a key") });
        add.Content = addContent;
        System.Windows.Automation.AutomationProperties.SetName(add, T("Add a key"));
        add.Click += (_, _) =>
        {
            steps.Add(new MacroStep());
            RenderSteps(focusLast: true);
        };
        macroPanel.Children.Add(add);
        RenderSteps();
    }

    private void RenderSteps(bool focusLast = false)
    {
        stepList.Children.Clear();
        KeyPicker? last = null;
        for (int i = 0; i < steps.Count; i++)
        {
            int index = i;
            var step = steps[i];
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var number = new TextBlock { Text = $"{i + 1}.", Width = 26, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(number, Dock.Left);
            line.Children.Add(number);

            var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 0) };
            if (sameGap.IsChecked != true && i < steps.Count - 1)
            {
                tools.Children.Add(new TextBlock { Text = T("then wait"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
                var wait = Seconds(step.PauseMs ?? a.GapMs, v => step.PauseMs = v);
                tools.Children.Add(wait);
                tools.Children.Add(new TextBlock { Text = T("s"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0) });
            }
            tools.Children.Add(IconButton("", T("Move up"), i > 0, () => { (steps[index - 1], steps[index]) = (steps[index], steps[index - 1]); RenderSteps(); }));
            tools.Children.Add(IconButton("", T("Move down"), i < steps.Count - 1, () => { (steps[index + 1], steps[index]) = (steps[index], steps[index + 1]); RenderSteps(); }));
            tools.Children.Add(IconButton("", T("Remove this key"), steps.Count > 1, () => { steps.RemoveAt(index); RenderSteps(); }));
            DockPanel.SetDock(tools, Dock.Right);
            line.Children.Add(tools);

            var picker = new KeyPicker(step.Keys);
            picker.Changed += () => step.Keys = picker.Keys;
            line.Children.Add(picker);
            stepList.Children.Add(line);
            if (i == 0) firstPicker = picker;
            last = picker;
        }
        if (focusLast && last != null)
        {
            // ready for the key straight away
            Dispatcher.BeginInvoke(() => { last.Focus(); stepScroll.ScrollToBottom(); }, System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    private static Button IconButton(string glyph, string tip, bool enabled, Action click)
    {
        var b = new Button { Content = glyph, Padding = new Thickness(7, 3, 7, 3), Margin = new Thickness(2, 0, 0, 0), ToolTip = tip, IsEnabled = enabled };
        b.SetResourceReference(Control.FontFamilyProperty, "IconFont");
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>A pause typed in seconds (0.5), kept in milliseconds.</summary>
    private static TextBox Seconds(int ms, Action<int> set)
    {
        var box = new TextBox { Text = (ms / 1000.0).ToString("0.###"), Width = 56, VerticalContentAlignment = VerticalAlignment.Center };
        box.TextChanged += (_, _) =>
        {
            var text = box.Text.Trim().Replace(',', '.');
            if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double s))
                set((int)Math.Round(Math.Clamp(s, 0, 600) * 1000));
        };
        return box;
    }

    private static FrameworkElement Row(string label, FrameworkElement content, bool stretch = false)
    {
        var line = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var l = new TextBlock { Text = label, Width = 130, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(l, Dock.Left);
        line.Children.Add(l);
        if (!stretch) content.HorizontalAlignment = HorizontalAlignment.Left;
        line.Children.Add(content);
        return line;
    }

    private static FrameworkElement Number(int value, Action<int> set, string unit, int min, int max)
    {
        var box = new TextBox { Text = value.ToString(), Width = 70, VerticalContentAlignment = VerticalAlignment.Center };
        box.TextChanged += (_, _) => { if (int.TryParse(box.Text, out int v)) set(Math.Clamp(v, min, max)); };
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(box);
        line.Children.Add(new TextBlock { Text = unit, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        return line;
    }
}
