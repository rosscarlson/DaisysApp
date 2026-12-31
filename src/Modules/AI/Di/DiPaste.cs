using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using DaisysApp.Shared.Win32;

namespace DaisysApp.Applets.AI;

/// <summary>
/// DI's paste (since 4.35.1n): Ctrl+V into the window you were in when you asked, and only while you're still in it. It presses
/// nothing else (no Enter). Only for a request that has a word for it, so a web page can't have DI type into your programs.
/// </summary>
internal static class DiPaste
{
    /// <summary>The window you're in, to paste into later.</summary>
    public static nint Here => GetForegroundWindow();

    internal static bool Asked(string words) =>
        Regex.IsMatch(words, @"\b(?:past(?:e|es|ed|ing)|insert|type|enter|fill|put|write|drop)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Text as it's pasted: no line break at its end (it would send a message, or run a command).</summary>
    internal static string Clean(string text) => Regex.Replace(text, @"[\p{Cc}-[\t\r\n]]", "").TrimEnd('\r', '\n', ' ');

    /// <summary>Presses Ctrl+V there; false if you've gone to another window, or hold a key it would mix with.</summary>
    public static async Task<bool> PasteAsync(nint into)
    {
        // (a push-to-talk key, let go of first)
        for (int i = 0; Held() && i < 60; i++) await Task.Delay(50);
        if (into == 0 || GetForegroundWindow() != into || Held()) return false;
        // (both the key and its place on the keyboard: games read that; held a moment, as they look once a frame)
        Native.INPUT Key(ushort vk, bool up) => Native.INPUT.Key(vk, (ushort)MapVirtualKeyW(vk, 0), up ? Native.KEYEVENTF_KEYUP : 0);
        bool sent;
        try
        {
            sent = Native.Send(Key(Ctrl, false)) == 1;
            await Task.Delay(40);
            sent &= GetForegroundWindow() == into && Native.Send(Key(V, false)) == 1;
            await Task.Delay(40);
        }
        finally { Native.Send(Key(V, true), Key(Ctrl, true)); }
        return sent;
    }

    private const ushort Ctrl = 0x11, V = 0x56;

    /// <summary>Shift, Ctrl, Alt or a Windows key is down.</summary>
    private static bool Held() => new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(k => (GetAsyncKeyState(k) & 0x8000) != 0);

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyW(uint code, uint mapType);
}
