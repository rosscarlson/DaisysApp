using System.Runtime.InteropServices;
using DaisysApp.Settings;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.AI;

/// <summary>
/// The speakers muted while the app listens to you, so the microphone hears only you: Windows' default playback device,
/// that one mute and nothing else (since 4.35.1j; 4.35.1f–i muted every program on every device, a microphone on its way
/// to Discord among them). Left alone if it's muted already, or if it's where Audio → Noise sends the microphone.
/// Your microphone is kept from everyone else meanwhile (since 4.35.1l: friends in Discord needn't hear it): Audio → Noise
/// sends silence, and every recording device another program uses is muted (since 4.35.1n). Whole devices: Windows can't mute one
/// program's recording, it mutes the device for all of them (4.35.1l tried, and had to undo it: friends still heard). So not one the app
/// hears you by: what Audio → Noise or a mixer records, nor the app's input unless your voice comes straight from Noise. A program that
/// records one of those still hears you: <see cref="StillHear"/>.
/// Windows remembers the mutes, so they're written down until they're back: if the app ends in the middle they're
/// undone the next time (<see cref="Recover"/>). Safe from any thread; it works in the background.
/// </summary>
internal static class Quiet
{
    /// <summary>What's muted by this and not back yet.</summary>
    public sealed class Muted
    {
        /// <summary>The playback device's endpoint id; "" = none.</summary>
        public string Device { get; set; } = "";

        /// <summary>The recording devices (since 4.35.1n).</summary>
        public List<string> Microphones { get; set; } = new();

        /// <summary>Programs' sounds 4.35.1f–m muted: Windows keeps them muted, so one whose program has
        /// closed is given back when it's there again.</summary>
        public List<string> Sounds { get; set; } = new();
    }

    private const string FileName = "AiMuted";
    private static readonly object sync = new();
    private static Muted? muted;
    private static Task last = Task.CompletedTask;
    private static int listening;
    private static bool direct;

    /// <summary>Who still hears you while the app listens (a program, its device), as of the last time; empty: nobody.</summary>
    public static IReadOnlyList<(string Program, string Device)> StillHear { get; private set; } = [];

    /// <summary>Mutes the speakers, and the microphone for everyone else (each call has its own <see cref="End"/>).</summary>
    /// <param name="throughNoise">Your voice comes straight from Audio → Noise: the app's input can be muted too.</param>
    public static void Begin(bool throughNoise = false)
    {
        lock (sync)
        {
            if (++listening > 1) return;
            AppAudio.MicrophonePrivate = true;
            direct = throughNoise;
            Next(MuteOthers);
            Next(Mute);
        }
    }

    /// <summary>Your voice turned out to come straight from Audio → Noise: the app's input is muted as well.</summary>
    public static void InputToo()
    {
        lock (sync)
        {
            if (listening == 0 || direct) return;
            direct = true;
            Next(MuteOthers);
        }
    }

    /// <summary>The sound back as it was; done when it is.</summary>
    public static Task End()
    {
        lock (sync)
        {
            if (listening == 0 || --listening > 0) return Task.CompletedTask;
            AppAudio.MicrophonePrivate = false;
            return Next(Unmute);
        }
    }

    /// <summary>At the app's start: what was left muted when it last ended.</summary>
    public static void Recover()
    {
        lock (sync) Next(Unmute);
    }

    private static Task Next(Action job) => last = last.ContinueWith(_ =>
    {
        try { job(); }
        catch (Exception ex) { Logging.Log.Here.Warn($"Muting while listening: {ex.Message}"); }
    }, TaskScheduler.Default);

    // (one at a time, in order: Next)
    private static Muted State => muted ??= JsonStore.Exists(FileName) ? JsonStore.Load<Muted>(FileName) : new();

    private static void Mute()
    {
        if (State.Device.Length > 0) Unmute(); // (one that was unplugged when it should have come back)
        if (State.Device.Length > 0 || AppAudio.Default(input: false, communications: false) is not { } id) return;
        if (id.Equals(AppAudio.MicrophoneOutput, StringComparison.OrdinalIgnoreCase)) return;
        With(id, volume =>
        {
            if (volume.GetMute(out bool on) != 0 || on) return;
            // (written down before it's muted)
            State.Device = id;
            JsonStore.Save(FileName, State);
            var none = Guid.Empty;
            int r = volume.SetMute(true, ref none);
            Logging.Log.Here.Info($"Listening: {AppAudio.Devices(false).FirstOrDefault(d => d.Id == id)?.Name} {(r >= 0 ? "muted" : $"couldn't be muted (0x{r:X8})")}");
        });
    }

    private static void Unmute()
    {
        if (State.Device.Length > 0)
        {
            bool back = false;
            var none = Guid.Empty;
            With(State.Device, volume => back = volume.SetMute(false, ref none) >= 0);
            Logging.Log.Here.Info(back ? "Speakers back" : "The speakers aren't there to unmute: next time");
            if (back)
            {
                State.Device = "";
                JsonStore.Save(FileName, State);
            }
        }
        if (State.Sounds.Count > 0) GiveBack();
        if (State.Microphones.Count > 0)
        {
            var context = Guid.Empty;
            foreach (string id in State.Microphones.ToList())
                With(id, volume => { if (volume.SetMute(false, ref context) >= 0) State.Microphones.Remove(id); });
            JsonStore.Save(FileName, State);
        }
    }

    private static void With(string device, Action<IAudioEndpointVolume> use)
    {
        if (CoreAudio.Activate(device, typeof(IAudioEndpointVolume).GUID) is not IAudioEndpointVolume volume) return;
        try { use(volume); }
        finally { Marshal.ReleaseComObject(volume); }
    }

    /// <summary>Every recording device another program uses, muted, but those the app hears you by.</summary>
    private static void MuteOthers()
    {
        string? input = AppAudio.Input ?? AppAudio.Default(input: true, communications: false);
        bool mixing = System.Diagnostics.Process.GetProcesses().Any(p => { using (p) return p.ProcessName.StartsWith("voicemeeter", StringComparison.OrdinalIgnoreCase); });
        var hear = new List<(string, string)>();
        var muted = new List<string>();
        foreach (var d in AppAudio.Devices(true))
        {
            // (a real microphone while Voicemeeter runs is its: it may have it in a way that doesn't show here)
            bool needed = d.Id == AppAudio.MicrophoneFrom || d.Id == input && !direct
                || mixing && !d.Name.Contains("Voicemeeter", StringComparison.OrdinalIgnoreCase) && !d.Name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase);
            var others = new HashSet<string>();
            bool now = false;
            Each(d.Id, (_, process, volume) =>
            {
                if (process == 0 || process == Environment.ProcessId || volume is not IAudioSessionControl2 session || session.GetState(out int state) != 0 || state == 2 /* expired */) return;
                string name = ProgramOf(process);
                if (Mixer(name)) needed |= state == 1 /* active */;
                else { others.Add(name); now |= state == 1; }
            });
            if (others.Count == 0 || DeviceMuted(d.Id) != false) continue;
            if (needed) { if (now) hear.AddRange(others.Select(o => (o, d.Name))); continue; }
            // (written down before it's muted)
            State.Microphones.Add(d.Id);
            JsonStore.Save(FileName, State);
            var none = Guid.Empty;
            int r = -1;
            With(d.Id, volume => r = volume.SetMute(true, ref none));
            muted.Add($"{d.Name}{(r >= 0 ? "" : $" (failed: 0x{r:X8})")} for {string.Join(", ", others)}");
        }
        StillHear = hear;
        Logging.Log.Here.Info($"Listening{(direct ? " through Audio → Noise" : "")}: {(AppAudio.MicrophoneOutput != null ? "Noise sends silence" : "Noise isn't on")}; muted {(muted.Count > 0 ? string.Join("; ", muted) : "no recording device")}{(hear.Count > 0 ? "; still heard by " + string.Join(", ", hear.Select(h => $"{h.Item1} on {h.Item2}")) : "")}");
    }

    private static bool? DeviceMuted(string id)
    {
        bool? muted = null;
        With(id, volume => { if (volume.GetMute(out bool on) == 0) muted = on; });
        return muted;
    }

    private static string ProgramOf(int process)
    {
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById(process);
            return p.ProcessName;
        }
        catch (Exception) { return $"process {process}"; } // (gone, or not to be looked at)
    }

    /// <summary>What brings the microphone on to other programs, Audio → Noise and the app among them.</summary>
    private static bool Mixer(string program) =>
        new[] { "voicemeeter", "NVIDIA Broadcast", "WaveLink", "Elgato.WaveLink", "SteelSeriesSonar", "krisp", "GoXLR" }.Any(m => program.StartsWith(m, StringComparison.OrdinalIgnoreCase));

    /// <summary>Unmutes what's written down and there now.</summary>
    private static void GiveBack()
    {
        var none = Guid.Empty;
        var back = new HashSet<string>();
        foreach (var device in AppAudio.Devices(true).Concat(AppAudio.Devices(false)))
        {
            if (State.Sounds.All(back.Contains)) break;
            Each(device.Id, (id, _, volume) => { if (State.Sounds.Contains(id) && volume.SetMute(false, ref none) == 0) back.Add(id); });
        }
        if (back.Count == 0) return;
        State.Sounds.RemoveAll(back.Contains);
        JsonStore.Save(FileName, State);
        Logging.Log.Here.Info($"{back.Count} program(s) unmuted{(State.Sounds.Count > 0 ? $", {State.Sounds.Count} not there now" : "")}");
    }

    /// <summary>Every program's sound on a device: its identifier, its process and its mute.</summary>
    private static void Each(string device, Action<string, int, ISimpleAudioVolume> use)
    {
        if (CoreAudio.Activate(device, typeof(IAudioSessionManager2).GUID) is not IAudioSessionManager2 manager) return;
        IAudioSessionEnumerator? all = null;
        try
        {
            if (manager.GetSessionEnumerator(out all) != 0 || all.GetCount(out int n) != 0) return;
            for (int i = 0; i < n; i++)
            {
                if (all.GetSession(i, out var session) != 0) continue;
                try
                {
                    if (session.GetSessionIdentifier(out string id) == 0 && session.GetProcessId(out int process) >= 0 && session is ISimpleAudioVolume volume)
                        use(id, process, volume);
                }
                finally { Marshal.ReleaseComObject(session); }
            }
        }
        finally
        {
            if (all != null) Marshal.ReleaseComObject(all);
            Marshal.ReleaseComObject(manager);
        }
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid context);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
        [PreserveSig] int GetMasterVolumeLevel(out float db);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float db, ref Guid context);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float db);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr id, int flags, out IntPtr session);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
        [PreserveSig] int GetGroupingParam(out Guid group);
        [PreserveSig] int SetGroupingParam(ref Guid group, IntPtr context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr events);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr events);
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out int id);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid context);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }
}
