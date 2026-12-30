using System.Windows;
using DaisysApp.Shell;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// ButtonBox: the ESP32-S3 button box (4 buttons, 8 switches, 8 knobs), each input a joystick button (pressed by the box
/// itself) or a Button2Key action (keys, macros, mouse, Run, Switch profile), with a profile per game (picked on the round knob too). A sub-tab of
/// Gaming, between Button2Key and ForzaWheel. See README.md.
/// </summary>
[Applet("ButtonBox", "ButtonBox", "", Order = 56, Group = "GamingTools", GroupOrder = 17,
    Description = "The button box's buttons, switches and knobs as joystick buttons or keys, a profile per game")]
public sealed class ButtonBoxApplet : IApplet
{
    private readonly ButtonBoxSettings settings = ButtonBoxSettings.Load();
    private readonly BoxEngine engine;
    private readonly KnobSync knob;
    private readonly TouchSync touch;
    private readonly ButtonBoxView view;

    public ButtonBoxApplet()
    {
        var profiles = BoxProfileStore.LoadAll();
        // (4.35.1h) the plugins (the control ones offered as Plugin command in every binding window)
        BoxPlugins.Load(settings);
        if (!profiles.Any(p => p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase))) settings.Active = profiles[0].Name;
        engine = new BoxEngine(settings);
        engine.SetProfiles(profiles);
        knob = new KnobSync(settings);
        touch = new TouchSync(settings, engine.Link);
        engine.Link.Preferred = settings.BoxPort;
        // (4.33.0h) Star Citizen's telemetry for its widgets
        ScFeed.Passphrase = settings.ScPassphrase;
        ScFeed.Port = settings.ScPort;
        engine.Link.Off = knob.Link.Off = !settings.Enabled;
        // (4.34.0p) a page with an inputs widget: the inputs only light it; the widgets read what's lit from the engine
        touch.CheckingChanged += on => engine.Checking = on;
        touch.Live.IsLit = engine.IsLit;
        engine.Commanded += touch.Commanded;
        engine.Commanded += name => { if (name.StartsWith(":knob", StringComparison.Ordinal)) knob.Resend(); };
        // (4.34.0g) what was just pressed, by its name, on the round knob
        engine.Named += knob.ShowName;
        // (4.33.0b) the box's inputs as shortcuts in every module (Core's BoxInputs): an input linked there does only that
        Shared.Hotkeys.BoxInputs.Names = BoxLayout.Describe;
        Shared.Hotkeys.BoxInputs.JoystickName = "ButtonBox";
        Shared.Hotkeys.BoxInputs.Provided = true;
        Shared.Hotkeys.BoxInputs.Profile = settings.Active;
        Shared.Hotkeys.BoxInputs.LinksChanged += engine.Refresh;
        Shared.Hotkeys.Hotkeys.Changed += touch.Refresh;
        view = new ButtonBoxView(settings, engine, knob, touch, profiles);
    }

    public FrameworkElement View => view;
    public FrameworkElement? SettingsView => null;

    public void Start() { }

    public void SaveSettings() => settings.Save();

    public IReadOnlyList<AppletMenuItem>? TrayMenu =>
        view.Profiles.Select(p => new AppletMenuItem(p.Name, () => view.Choose(p.Name))
        {
            Checked = p.Name.Equals(settings.Active, StringComparison.OrdinalIgnoreCase),
        }).ToList();

    public void Dispose()
    {
        Shared.Hotkeys.BoxInputs.Provided = false;
        TitleBadges.Set("ButtonBox", null);
        Shared.Hotkeys.BoxInputs.LinksChanged -= engine.Refresh;
        Shared.Hotkeys.Hotkeys.Changed -= touch.Refresh;
        view.CloseWidgets();
        settings.Save();
        engine.Dispose();
        knob.Dispose();
    }
}
