using System.Runtime.InteropServices;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.0) The keyboard's volume, mute and media keys (a volume knob's too: Windows gives them as the same keys)
/// on the <see cref="StatusOverlay"/>: a low-level keyboard hook on a thread of its own, that only looks (every key goes
/// on as it was), and after a volume key Windows' default playback device's volume and mute, as Windows has set them.
/// </summary>
internal static class StatusKeys
{
    private static readonly HookProc proc = KeyHook; // (kept: Windows calls it)
    private static Thread? thread;
    private static uint threadId;

    public static void Watch(bool on)
    {
        if (on && thread == null)
        {
            using var ready = new ManualResetEventSlim();
            thread = new Thread(() => Loop(ready)) { IsBackground = true, Name = "Status keys" };
            thread.Start();
            ready.Wait();
            // (Voicemeeter connected now: the first time takes longer than it takes to act on a key)
            ThreadPool.QueueUserWorkItem(_ => StatusVoicemeeter.Read());
        }
        else if (!on && thread != null)
        {
            PostThreadMessage(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            thread = null;
        }
    }

    private static void Loop(ManualResetEventSlim ready)
    {
        threadId = GetCurrentThreadId();
        PeekMessage(out _, IntPtr.Zero, 0, 0, 0); // the thread's message queue, before anyone posts to it
        var hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
        int error = Marshal.GetLastWin32Error();
        ready.Set();
        if (hook == IntPtr.Zero) Logging.Log.Here.Warn($"Status overlay: keyboard hook not set (error {error})");
        while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
        if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
    }

    private static IntPtr KeyHook(int code, IntPtr wParam, IntPtr lParam)
    {
        int m = (int)wParam;
        if (code >= 0 && (m == WM_KEYDOWN || m == WM_SYSKEYDOWN))
        {
            int vk = Marshal.ReadInt32(lParam);
            if (vk is >= VK_VOLUME_MUTE and <= VK_MEDIA_PLAY_PAUSE)
                ThreadPool.QueueUserWorkItem(_ => Pressed(vk));
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    private static void Pressed(int vk)
    {
        try
        {
            switch (vk)
            {
                case VK_VOLUME_MUTE or VK_VOLUME_DOWN or VK_VOLUME_UP: VolumeKey(); break;
                case VK_MEDIA_PLAY_PAUSE: StatusOverlay.PlayPause(); break;
                case VK_MEDIA_NEXT_TRACK: StatusOverlay.Show(StatusOverlay.Glyphs.Next, T("Next")); break;
                case VK_MEDIA_PREV_TRACK: StatusOverlay.Show(StatusOverlay.Glyphs.Previous, T("Previous")); break;
                case VK_MEDIA_STOP: StatusOverlay.Show(StatusOverlay.Glyphs.Stop, T("Stop")); break;
            }
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"Status overlay: key {vk:X2}: {ex.Message}"); }
    }

    /// <summary>The strip or bus Voicemeeter's volume keys moved last (since 4.31.1b): shown again when a key moves
    /// nothing (it's at its end).</summary>
    private static string? voicemeeterKnob;

    /// <summary>
    /// A volume, mute key: the hook sees it before it's acted on, so what moves in the next 600 ms is shown and followed:
    /// Windows' default playback device's volume, or (since 4.31.1b) a Voicemeeter strip's or bus's gain or mute, when
    /// Voicemeeter has the keys. Nothing moved (at the end of its range): the last one shown again.
    /// </summary>
    private static void VolumeKey()
    {
        var vm = StatusVoicemeeter.Read();
        var windows = Read();
        // (no Voicemeeter: Windows' volume shown at once, as before)
        if (vm == null && windows is { } v) StatusOverlay.Volume(v.Level, v.Muted);
        bool shown = vm == null && windows != null;
        string? knob = null;
        for (int i = 0; i < 15; i++)
        {
            Thread.Sleep(40);
            if (vm != null && StatusVoicemeeter.Read() is { } vmNow)
            {
                string? moved = StatusVoicemeeter.Changed(vm, vmNow);
                if (moved != null) voicemeeterKnob = knob = moved;
                if (moved != null)
                {
                    StatusVoicemeeter.Show(moved, vmNow[moved]);
                    shown = true;
                }
                vm = vmNow;
                if (knob != null) continue;
            }
            if (Read() is { } now && now != windows)
            {
                windows = now;
                StatusOverlay.Volume(now.Level, now.Muted);
                shown = true;
            }
        }
        Logging.Log.Here.Debug($"Status overlay: volume key; Voicemeeter {(vm == null ? "none" : $"{vm.Count} strips and buses")}, moved {knob ?? "nothing"}, Windows {windows?.Level:0.00}");
        if (shown) return;
        if (voicemeeterKnob != null && vm != null && vm.TryGetValue(voicemeeterKnob, out var k)) StatusVoicemeeter.Show(voicemeeterKnob, k);
        else if (windows is { } w) StatusOverlay.Volume(w.Level, w.Muted);
    }

    /// <summary>Windows' default playback device's volume (0–1) and mute; null if there's none.</summary>
    public static (double Level, bool Muted)? Read()
    {
        var e = CoreAudio.Enumerator();
        try
        {
            if (e.GetDefaultAudioEndpoint(CoreAudio.eRender, 1 /* eMultimedia */, out var device) != 0 || device == null) return null;
            try
            {
                var iid = typeof(IAudioEndpointVolume).GUID;
                if (device.Activate(ref iid, CoreAudio.CLSCTX_ALL, IntPtr.Zero, out var o) != 0 || o is not IAudioEndpointVolume volume) return null;
                try
                {
                    if (volume.GetMasterVolumeLevelScalar(out float level) != 0) return null;
                    volume.GetMute(out bool muted);
                    return (level, muted);
                }
                finally { Marshal.ReleaseComObject(volume); }
            }
            finally { Marshal.ReleaseComObject(device); }
        }
        finally { Marshal.ReleaseComObject(e); }
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid context);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid context);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    private const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    private const int VK_VOLUME_MUTE = 0xAD, VK_VOLUME_DOWN = 0xAE, VK_VOLUME_UP = 0xAF, VK_MEDIA_NEXT_TRACK = 0xB0,
        VK_MEDIA_PREV_TRACK = 0xB1, VK_MEDIA_STOP = 0xB2, VK_MEDIA_PLAY_PAUSE = 0xB3;
    private const uint WM_QUIT = 0x12;

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool PeekMessage(out MSG msg, IntPtr hwnd, uint min, uint max, uint remove);
    [DllImport("user32.dll")] private static extern int GetMessage(out MSG msg, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")] private static extern bool PostThreadMessage(uint threadId, uint msg, IntPtr wParam, IntPtr lParam);
}
