using System.Windows;
using System.Windows.Input;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>Music → Tracker (see its README): the splitter, the player, the tab and its shortcuts.</summary>
public sealed class TrackerApplet : IApplet
{
    private readonly TrackerSettings settings = TrackerSettings.Load();
    private readonly Separator separator;
    private readonly StemPlayer player = new();
    private readonly TrackerView view;
    private readonly TrackerSettingsView settingsView;
    private readonly List<Hotkey> hotkeys = new();

    public TrackerApplet()
    {
        separator = new Separator(settings);
        view = new TrackerView(settings, separator, player);
        settingsView = new TrackerSettingsView(settings, separator);
        string module = T("Music");
        Add(new HotkeySpec { Id = "Music.PlayPause", Module = module, Name = T("Play / pause"), Get = () => settings.PlayKey, Set = v => { settings.PlayKey = v; settings.Save(); } },
            () => { view.PlayPause(); StatusOverlay.PlayPause(player.IsPlaying, player.Song?.Title); });
        Add(new HotkeySpec { Id = "Music.Back", Module = module, Name = T("Back 5 s"), Get = () => settings.BackKey, Set = v => { settings.BackKey = v; settings.Save(); } }, () => view.Skip(-5));
        Add(new HotkeySpec { Id = "Music.Forward", Module = module, Name = T("Forward 5 s"), Get = () => settings.ForwardKey, Set = v => { settings.ForwardKey = v; settings.Save(); } }, () => view.Skip(5));
        Add(new HotkeySpec { Id = "Music.Loop", Module = module, Name = T("Loop on / off"), Get = () => settings.LoopKey, Set = v => { settings.LoopKey = v; settings.Save(); } }, view.ToggleLoop);
        Add(new HotkeySpec { Id = "Music.Vocals", Module = module, Name = T("Vocals on / off"), Get = () => settings.VocalsKey, Set = v => { settings.VocalsKey = v; settings.Save(); } }, () => view.ToggleMute("vocals"));
    }

    private void Add(HotkeySpec spec, Action pressed) => hotkeys.Add(Hotkeys.Add(spec, pressed));

    public FrameworkElement View => view;
    public FrameworkElement? SettingsView => settingsView;

    public void Start() => view.OpenLast();

    public void OnPreviewKeyDown(KeyEventArgs e) => view.OnKey(e);

    public void SaveSettings()
    {
        settings.Save();
        player.Song?.Save();
    }

    public void Dispose()
    {
        separator.Cancel();
        foreach (var h in hotkeys) h.Dispose();
        player.Song?.Save();
        player.Dispose();
    }
}
