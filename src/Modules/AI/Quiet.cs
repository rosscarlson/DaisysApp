using System.Diagnostics;
using System.Runtime.InteropServices;
using DaisysApp.Settings;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Every other sound on this PC muted while the app listens to you (since 4.35.1f), so the microphone hears only you:
/// each program's sound on each output, as Windows' volume mixer mutes it, and only those that weren't muted already.
/// Not your own voice: what this app plays where Audio → Noise sends the microphone (AppAudio.MicrophoneOutput).
/// Windows remembers a program's mute, so what was muted is written down until it's back: if the app ends in the middle, or a program
/// closes meanwhile, it's unmuted the next time (<see cref="Recover"/>). Safe from any thread; it works in the background.
/// </summary>
internal static class Quiet
{
    /// <summary>What's muted by this and not back yet: Windows' identifiers of the sounds.</summary>
    public sealed class Muted { public List<string> Sounds { get; set; } = new(); }

    private const string FileName = "AiMuted";
    private static readonly object sync = new();
    private static readonly HashSet<string> muted = new();
    private static Task last = Task.CompletedTask;
    private static Timer? again;
    private static int listening;

    /// <summary>Starts muting (each call has its own <see cref="End"/>).</summary>
    public static void Begin()
    {
        lock (sync)
        {
            if (++listening > 1) return;
            Next(Mute);
            // (a sound that starts meanwhile)
            again = new Timer(_ => { lock (sync) if (listening > 0 && last.IsCompleted) Next(Mute); }, null, 1000, 1000);
        }
    }

    /// <summary>The sound back as it was; done when it is.</summary>
    public static Task End()
    {
        lock (sync)
        {
            if (listening == 0 || --listening > 0) return Task.CompletedTask;
            again?.Dispose();
            again = null;
            return Next(Unmute);
        }
    }

    /// <summary>At the app's start: what was left muted when it last ended.</summary>
    public static void Recover()
    {
        lock (sync) Next(() =>
        {
            if (!JsonStore.Exists(FileName)) return;
            muted.UnionWith(JsonStore.Load<Muted>(FileName).Sounds);
            if (muted.Count > 0) Unmute();
        });
    }

    private static Task Next(Action job) => last = last.ContinueWith(_ =>
    {
        try { job(); }
        catch (Exception ex) { Logging.Log.Here.Warn($"Muting while listening: {ex.Message}"); }
    }, TaskScheduler.Default);

    private static void Mute()
    {
        var clock = Stopwatch.StartNew();
        // (written down before anything is muted)
        var found = new List<string>();
        Each((id, volume, voice) => { if (!voice && volume.GetMute(out bool on) == 0 && !on) found.Add(id); });
        if (found.Count == 0) return;
        muted.UnionWith(found);
        JsonStore.Save(FileName, new Muted { Sounds = muted.ToList() });
        int n = 0;
        var none = Guid.Empty;
        Each((id, volume, voice) => { if (!voice && found.Contains(id) && volume.GetMute(out bool on) == 0 && !on && volume.SetMute(true, ref none) == 0) n++; });
        Logging.Log.Here.Info($"Listening: {n} sound(s) muted in {clock.ElapsedMilliseconds} ms");
    }

    private static void Unmute()
    {
        var clock = Stopwatch.StartNew();
        var back = new HashSet<string>();
        var none = Guid.Empty;
        Each((id, volume, _) => { if (muted.Contains(id) && volume.SetMute(false, ref none) == 0) back.Add(id); });
        muted.ExceptWith(back);
        // (one whose program has closed: kept for when it's there again)
        JsonStore.Save(FileName, new Muted { Sounds = muted.ToList() });
        Logging.Log.Here.Info($"Sound back: {back.Count} in {clock.ElapsedMilliseconds} ms{(muted.Count > 0 ? $", {muted.Count} not there now" : "")}");
    }

    /// <summary>Every program's sound on every output, and whether it's your voice on its way to a program.</summary>
    private static void Each(Action<string, ISimpleAudioVolume, bool> use)
    {
        string? microphone = AppAudio.MicrophoneOutput;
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
                        if (session.GetSessionIdentifier(out string id) == 0 && session is ISimpleAudioVolume volume)
                            use(id, volume, device.Id.Equals(microphone, StringComparison.OrdinalIgnoreCase) && session.GetProcessId(out int process) >= 0 && process == Environment.ProcessId);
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
