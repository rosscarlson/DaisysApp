using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using DaisysApp.Shared.Voicemeeter;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>(4.35.1h) What a plugin does: shows figures on the box's screen (its widgets), or does things when an input is
/// used (a "Plugin command" action).</summary>
internal enum PluginType { Display, Control }

/// <summary>(4.35.1h) A ButtonBox plugin: a source of widgets or of commands, with a page of its own settings in the
/// Plugins Manager (ButtonBox → Plugins), and on or off there.</summary>
internal abstract class BoxPlugin
{
    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract PluginType Type { get; }

    /// <summary>A Segoe icon glyph for its row.</summary>
    public virtual string Glyph => Type == PluginType.Control ? "\uE945" : "\uE9D9";

    /// <summary>What it is, a line under its name.</summary>
    public abstract string About { get; }

    /// <summary>The widget group (WidgetCatalog) whose widgets are its own, if it has any.</summary>
    public virtual string? WidgetGroup => null;

    public ButtonBoxSettings Settings { get; set; } = null!;

    public bool Enabled => !Settings.PluginsOff.Contains(Id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Its settings, under its name and the on/off switch.</summary>
    public virtual void BuildPage(StackPanel s) { }

    protected static TextBlock Label(string text, double top = 12) =>
        new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, top, 0, 4) };

    protected static Button Small(string text, Action click, string? tip = null)
    {
        var b = Ui.Button(text, click, tip);
        b.Margin = new Thickness(6, 0, 0, 0);
        b.Padding = new Thickness(10, 3, 10, 3);
        return b;
    }

    /// <summary>A line with a text box and a button at its right.</summary>
    protected static DockPanel BoxLine(TextBox box, Button button)
    {
        var line = new DockPanel();
        DockPanel.SetDock(button, Dock.Right);
        line.Children.Add(button);
        line.Children.Add(box);
        return line;
    }
}

/// <summary>(4.35.1h) Every plugin there is, in the Plugins Manager's order (control plugins first).</summary>
internal static class BoxPlugins
{
    public static IReadOnlyList<BoxPlugin> All { get; private set; } = [];

    public static void Load(ButtonBoxSettings settings)
    {
        All = new BoxPlugin[]
        {
            new VoicemeeterPlugin(),
            new StarCitizenPlugin(),
            new ElitePlugin(),
            new IRacingPlugin(),
            new SimEffectsPlugin(),
            new HardwarePlugin(),
            new ToolsPlugin(),
        };
        foreach (var p in All)
        {
            p.Settings = settings;
            if (p is IActionPlugin a) PluginActions.Register(a);
        }
    }

    /// <summary>A widget group's plugin is on (groups without one always are).</summary>
    public static bool GroupOn(string group) => All.FirstOrDefault(p => p.WidgetGroup == group) is not { } p || p.Enabled;
}

/// <summary>(4.35.1h) Voicemeeter (VB-Audio): its commands and parameters, sent through its Remote API (as the Stream Deck
/// plugin does). Restart audio engine is "Command.Restart = 1".</summary>
internal sealed class VoicemeeterPlugin : BoxPlugin, IActionPlugin
{
    private const string Toggle = "toggle:";

    public override string Id => "voicemeeter";
    public override string Name => "Voicemeeter";
    public override PluginType Type => PluginType.Control;
    public override string Glyph => "\uE767";
    public override string About => T("Controls Voicemeeter: restart its audio engine, mute channels, or send any of its script commands. Set an input to Plugin command → Voicemeeter.");

    public IReadOnlyList<PluginCommand> Commands { get; } = BuildCommands();

    public bool AcceptsCustom => true;

    private static List<PluginCommand> BuildCommands()
    {
        var list = new List<PluginCommand>
        {
            new("Command.Restart = 1", T("Restart audio engine")),
            new("Command.Show = 1", T("Show Voicemeeter")),
            new("Command.Shutdown = 1", T("Shut Voicemeeter down")),
        };
        for (int i = 0; i < 8; i++) list.Add(new(Toggle + $"Strip[{i}].Mute", F("Input {0}: mute on / off", i + 1)));
        for (int i = 0; i < 8; i++) list.Add(new(Toggle + $"Bus[{i}].Mute", F("Bus {0}: mute on / off", i + 1)));
        return list;
    }

    public bool Run(string command, out string? error)
    {
        if (!VoicemeeterRemote.Connect(out error)) return false;
        if (VoicemeeterRemote.Kind == VoicemeeterKind.None) { error = T("Voicemeeter isn't running."); return false; }
        try
        {
            if (command.StartsWith(Toggle, StringComparison.Ordinal))
            {
                string name = command[Toggle.Length..];
                VoicemeeterRemote.Refresh();
                if (VoicemeeterRemote.Get(name) is not { } now) { error = F("This Voicemeeter has no {0}.", name); return false; }
                VoicemeeterRemote.Set([(name, now >= 0.5f ? 0 : 1)]);
            }
            else VoicemeeterRemote.Send(command);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public override void BuildPage(StackPanel s)
    {
        var state = Ui.Secondary(wrap: true);
        state.Margin = new Thickness(0, 8, 0, 0);
        void Show(string? said = null)
        {
            string line;
            if (VoicemeeterRemote.FindDll() == null) line = T("Voicemeeter isn't installed on this PC (its Remote API wasn't found).");
            else if (!VoicemeeterRemote.Connect(out var error)) line = error ?? T("Couldn't connect to Voicemeeter.");
            else line = VoicemeeterRemote.Kind switch
            {
                VoicemeeterKind.Standard => T("Connected: Voicemeeter."),
                VoicemeeterKind.Banana => T("Connected: Voicemeeter Banana."),
                VoicemeeterKind.Potato => T("Connected: Voicemeeter Potato."),
                _ => T("Voicemeeter isn't running."),
            };
            state.Text = said == null ? line : line + "\n" + said;
        }
        void Try(string command)
        {
            Show(T("Sending…"));
            Task.Run(() =>
            {
                bool ok = Run(command, out var error);
                s.Dispatcher.BeginInvoke(() => Show(ok ? F("Sent: {0}", command) : error));
            });
        }
        s.Children.Add(state);
        var check = Small(T("Check"), () => Show(), T("Looks for Voicemeeter again"));
        check.Margin = new Thickness(0, 8, 0, 0);
        check.HorizontalAlignment = HorizontalAlignment.Left;
        s.Children.Add(check);

        s.Children.Add(Label(T("Try a command")));
        var buttons = new WrapPanel();
        foreach (var c in Commands.Take(3))
        {
            var b = Small(c.Name, () => Try(c.Id), F("Sends {0}", c.Id));
            b.Margin = new Thickness(0, 0, 6, 6);
            buttons.Children.Add(b);
        }
        s.Children.Add(buttons);

        s.Children.Add(Label(T("Send a script line")));
        var script = new TextBox { Text = "Command.Restart = 1", ToolTip = T("Any Voicemeeter script: Strip[0].Mute = 1; Bus[0].Gain = -6 (as in Voicemeeter's Macro Buttons)") };
        AutomationProperties.SetName(script, T("Voicemeeter script"));
        s.Children.Add(BoxLine(script, Small(T("Send"), () => { if (script.Text.Trim() is { Length: > 0 } t) Try(t); })));
        s.Children.Add(Ui.Note(T("For an input: its binding → What it does: Plugin command → Voicemeeter, then a command (Custom… takes a script line like the one above)."), 10));
        Show();
    }
}

/// <summary>(4.35.1h) Star Citizen's own telemetry (ScFeed) for its widgets; the passphrase was in the connections' window.</summary>
internal sealed class StarCitizenPlugin : BoxPlugin
{
    public override string Id => "starcitizen";
    public override string Name => "Star Citizen";
    public override PluginType Type => PluginType.Display;
    public override string? WidgetGroup => T("Star Citizen");
    public override string About => T("Widgets from Star Citizen's own Game Telemetry on this PC: flight, shields, quantum, on foot. Display only.");

    public override void BuildPage(StackPanel s)
    {
        var pass = new TextBox { Text = Settings.ScPassphrase,
            ToolTip = T("Star Citizen's Game Telemetry Passphrase (Options → Comms, FOIP, VR & Head Tracking). Empty: read from the game's files") };
        AutomationProperties.SetName(pass, T("Star Citizen passphrase"));
        var state = Ui.Secondary(wrap: true);
        state.Margin = new Thickness(0, 6, 0, 0);
        void Show()
        {
            string found = Settings.ScPassphrase.Length > 0 ? "" : (ScFeed.FindPassphrase() != null ? T("Using the passphrase in the game's files. ") : T("No passphrase found in the game's files: paste it here. "));
            string status = ScFeed.Status.Length > 0 ? ScFeed.Status : T("Read while a Star Citizen widget is showing");
            state.Text = found + status + "\n" + T("In the game: Options → Comms, FOIP, VR & Head Tracking → Game Telemetry: Yes.");
        }
        pass.LostKeyboardFocus += (_, _) =>
        {
            if (pass.Text.Trim() == Settings.ScPassphrase) return;
            Settings.ScPassphrase = pass.Text.Trim();
            Settings.Save();
            ScFeed.Passphrase = Settings.ScPassphrase;
            ScFeed.Restart();
            Show();
        };
        s.Children.Add(Label(T("Telemetry passphrase")));
        s.Children.Add(BoxLine(pass, Small(T("Check"), Show, T("Shows how Star Citizen's telemetry is going"))));
        s.Children.Add(state);
        Show();
    }
}

/// <summary>(4.35.1h) Elite Dangerous: where its journal and Status.json are, for the widgets to come.</summary>
internal sealed class ElitePlugin : BoxPlugin
{
    public override string Id => "elite";
    public override string Name => "Elite Dangerous";
    public override PluginType Type => PluginType.Display;
    public override string? WidgetGroup => T("Elite Dangerous");
    public override string About => T("Elite Dangerous writes what's going on to files on this PC (Status.json and its journal): widgets will read them. Display only.");

    public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "Frontier Developments", "Elite Dangerous");

    public string Folder => Settings.EliteFolder.Length > 0 ? Settings.EliteFolder : DefaultFolder;

    public override void BuildPage(StackPanel s)
    {
        var folder = new TextBox { Text = Settings.EliteFolder, ToolTip = T("Elite Dangerous's journal folder (empty: Saved Games\\Frontier Developments\\Elite Dangerous)") };
        AutomationProperties.SetName(folder, T("Elite Dangerous journal folder"));
        var state = Ui.Secondary(wrap: true);
        state.Margin = new Thickness(0, 6, 0, 0);
        void Show()
        {
            string status = Path.Combine(Folder, "Status.json");
            state.Text = !Directory.Exists(Folder) ? F("No folder {0}: has the game run on this PC?", Folder)
                : File.Exists(status) ? F("Found Status.json (written {0:g}).", File.GetLastWriteTime(status))
                : F("{0} has no Status.json yet: start the game once.", Folder);
        }
        void Set(string text)
        {
            text = text.Trim();
            if (text == Settings.EliteFolder) return;
            Settings.EliteFolder = text;
            Settings.Save();
            Show();
        }
        folder.LostKeyboardFocus += (_, _) => Set(folder.Text);
        var browse = Small(T("Browse…"), () =>
        {
            if (Ui.PickFolder(T("Elite Dangerous's journal folder"), Folder) is { } f) { folder.Text = f; Set(f); }
        });
        s.Children.Add(Label(T("Journal folder")));
        s.Children.Add(BoxLine(folder, browse));
        s.Children.Add(state);
        s.Children.Add(Ui.Note(T("No Elite Dangerous widgets yet: they're next."), 10));
        Show();
    }
}

/// <summary>(4.35.1h) The display plugins whose figures come from elsewhere in DA: a page that says where.</summary>
internal abstract class SourcePlugin : BoxPlugin
{
    public override PluginType Type => PluginType.Display;
    public override string? WidgetGroup => Group;
    protected abstract string Group { get; }
}

internal sealed class IRacingPlugin : SourcePlugin
{
    public override string Id => "iracing";
    public override string Name => "iRacing";
    protected override string Group => T("iRacing");
    public override string About => T("iRacing's dash and black boxes (F1–F8), read by SimEffects while iRacing is the game of the profile in use. Display only.");
}

internal sealed class SimEffectsPlugin : SourcePlugin
{
    public override string Id => "simeffects";
    public override string Name => "SimEffects";
    protected override string Group => T("SimEffects");
    public override string About => T("Racing figures from the SimEffects profile in use's game: dashboard, relative, tyres, fuel, laps.");
}

internal sealed class HardwarePlugin : SourcePlugin
{
    public override string Id => "hardware";
    public override string Name => T("Hardware");
    protected override string Group => T("Hardware");
    public override string About => T("This PC: CPU, GPU, memory, disks, network and temperatures.");
}

internal sealed class ToolsPlugin : SourcePlugin
{
    public override string Id => "tools";
    public override string Name => T("Tools");
    protected override string Group => T("Tools");
    public override string About => T("The box's own: screen and knob brightness, the bindings, its inputs lit as they're used.");
}
