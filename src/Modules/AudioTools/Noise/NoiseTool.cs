using System.Windows.Threading;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shell;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// Audio → Noise while the app runs: the engine on or off as its settings say (tried again every 5 s while a device
/// is missing, e.g. Voicemeeter not started yet), its title bar bubble and its shortcuts.
/// </summary>
public sealed class NoiseTool : IDisposable
{
    public NoiseSettings Settings { get; }
    public NoiseEngine Engine { get; } = new();
    private readonly DispatcherTimer retry;
    private readonly List<Hotkey> hotkeys = new();
    private readonly Action open;

    /// <summary>Raised on the UI thread when it starts, stops or fails.</summary>
    public event Action? Changed;

    public NoiseTool(NoiseSettings settings, Action open)
    {
        Settings = settings;
        this.open = open;
        retry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        retry.Tick += (_, _) => { if (Settings.On && !Engine.Running) Engine.Start(Settings); };
        Engine.Changed += () => System.Windows.Application.Current?.Dispatcher.BeginInvoke(Show);
        string module = T("Audio");
        hotkeys.Add(Hotkeys.Add(new HotkeySpec { Id = "Audio.Noise", Module = module, Name = T("Noise on / off"), Get = () => Settings.ToggleKey, Set = v => { Settings.ToggleKey = v; Settings.Save(); } }, () =>
        {
            SetOn(!Settings.On);
            StatusOverlay.Show(Settings.On ? StatusOverlay.Glyphs.Microphone : StatusOverlay.Glyphs.MicOff, Settings.On ? T("Noise on") : T("Noise off"));
        }));
        hotkeys.Add(Hotkeys.Add(new HotkeySpec { Id = "Audio.NoiseBypass", Module = module, Name = T("Noise bypass on / off"), Get = () => Settings.BypassKey, Set = v => { Settings.BypassKey = v; Settings.Save(); } }, () =>
        {
            SetBypass(!Engine.Bypass);
            StatusOverlay.Show(StatusOverlay.Glyphs.Microphone, Engine.Bypass ? T("Noise bypassed") : T("Noise cleaning"));
        }));
    }

    public void Start()
    {
        if (Settings.On) Engine.Start(Settings);
        retry.Start();
        Show();
    }

    public void SetOn(bool on)
    {
        Settings.On = on;
        Settings.Save();
        if (on) Engine.Start(Settings);
        else Engine.Stop();
        Show();
    }

    public void SetBypass(bool on)
    {
        Engine.Bypass = on;
        Show();
    }

    /// <summary>Starts it again with the settings as they are now (a device or option changed), if it's on.</summary>
    public void Restart()
    {
        Settings.Save();
        if (Settings.On) Engine.Start(Settings);
        Show();
    }

    private void Show()
    {
        string? text = null, color = null;
        if (Settings.On && Settings.Badge)
        {
            if (!Engine.Running) (text, color) = (T("Noise: off"), TitleBadges.Red);
            else if (Engine.Bypass) (text, color) = (T("Noise: bypass"), TitleBadges.Amber);
            else text = T("Noise");
        }
        TitleBadges.Set("AudioNoise", text, Engine.Error, color, "AudioLevel", open);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        retry.Stop();
        foreach (var h in hotkeys) h.Dispose();
        Engine.Dispose();
        TitleBadges.Set("AudioNoise", null);
    }
}
