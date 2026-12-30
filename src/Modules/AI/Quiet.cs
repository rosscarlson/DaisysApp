using System.Runtime.InteropServices;
using DaisysApp.Settings;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.AI;

/// <summary>
/// The speakers muted while the app listens to you, so the microphone hears only you: Windows' default playback device,
/// that one mute and nothing else (since 4.35.1j; 4.35.1f–i muted every program on every device, a microphone on its way
/// to Discord among them). Left alone if it's muted already, or if it's where Audio → Noise sends the microphone.
/// Windows remembers the mute, so the device is written down until it's back: if the app ends in the middle it's
/// unmuted the next time (<see cref="Recover"/>). Safe from any thread; it works in the background.
/// </summary>
internal static class Quiet
{
    /// <summary>What's muted by this and not back yet.</summary>
    public sealed class Muted
    {
        /// <summary>The playback device's endpoint id; "" = none.</summary>
        public string Device { get; set; } = "";

        /// <summary>Programs' sounds 4.35.1f–i muted whose program had closed: Windows keeps them muted, so they're still given back.</summary>
        public List<string> Sounds { get; set; } = new();
    }

    private const string FileName = "AiMuted";
    private static readonly object sync = new();
    private static Muted? muted;
    private static Task last = Task.CompletedTask;
    private static int listening;

    /// <summary>Mutes the speakers (each call has its own <see cref="End"/>).</summary>
    public static void Begin()
    {
        lock (sync) if (++listening == 1) Next(Mute);
    }

    /// <summary>The sound back as it was; done when it is.</summary>
    public static Task End()
    {
        lock (sync) return listening == 0 || --listening > 0 ? Task.CompletedTask : Next(Unmute);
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
        if (State.Device.Length > 0 || DefaultOutput() is not { } id) return;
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
    }

    private static string? DefaultOutput()
    {
        var e = CoreAudio.Enumerator();
        try
        {
            if (e.GetDefaultAudioEndpoint(CoreAudio.eRender, 0 /* eConsole */, out var d) != 0 || d == null) return null;
            try { return d.GetId(out string id) == 0 ? id : null; }
            finally { Marshal.ReleaseComObject(d); }
        }
        finally { Marshal.ReleaseComObject(e); }
    }

    private static void With(string device, Action<IAudioEndpointVolume> use)
    {
        if (CoreAudio.Activate(device, typeof(IAudioEndpointVolume).GUID) is not IAudioEndpointVolume volume) return;
        try { use(volume); }
        finally { Marshal.ReleaseComObject(volume); }
    }

    /// <summary>Unmutes the programs' sounds 4.35.1f–i left muted that are there now.</summary>
    private static void GiveBack()
    {
        var none = Guid.Empty;
        var back = new HashSet<string>();
        foreach (var device in AppAudio.Devices(false))
        {
            if (CoreAudio.Activate(device.Id, typeof(IAudioSessionManager2).GUID) is not IAudioSessionManager2 manager) continue;
            IAudioSessionEnumerator? all = null;
            try
            {
                if (manager.GetSessionEnumerator(out all) != 0 || all.GetCount(out int n) != 0) continue;
                for (int i = 0; i < n; i++)
                {
                    if (all.GetSession(i, out var session) != 0) continue;
                    try
                    {
                        if (session.GetSessionIdentifier(out string id) == 0 && State.Sounds.Contains(id)
                            && session is ISimpleAudioVolume volume && volume.SetMute(false, ref none) == 0) back.Add(id);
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
        if (back.Count == 0) return;
        State.Sounds.RemoveAll(back.Contains);
        JsonStore.Save(FileName, State);
        Logging.Log.Here.Info($"{back.Count} program(s) left muted by an earlier version unmuted, {State.Sounds.Count} not there now");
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
