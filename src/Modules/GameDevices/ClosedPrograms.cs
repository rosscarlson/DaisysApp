using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DaisysApp.Shared;
using DaisysApp.Shell;

namespace DaisysApp.Applets.GameDevices;

/// <summary>
/// A program <see cref="ReorderTask"/> closed because it had a device open, and what starts it again as it was: its file,
/// arguments and folder, and whether it ran as administrator. <see cref="Why"/>: it isn't one to start from here.
/// </summary>
internal sealed record ClosedProgram(string Name, string Path, string Arguments, string Folder, bool Admin, ClosedProgram.Not Why = ClosedProgram.Not.None)
{
    internal enum Not { None, Unknown, Service, Store, Helper }

    public bool CanStart => Why == Not.None;

    /// <summary>What a running program is (as administrator, before it's closed: a helper is told by its parent running).</summary>
    public static ClosedProgram Of(int pid, string name)
    {
        IntPtr h = OpenProcess(0x1000 /* QUERY_LIMITED_INFORMATION */ | 0x10 /* VM_READ */, false, pid);
        if (h == IntPtr.Zero) h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero) return new(name, "", "", "", false, Not.Unknown);
        try
        {
            string path = FileOf(h);
            if (path.Length == 0) return new(name, "", "", "", false, Not.Unknown);
            string own = System.IO.Path.GetDirectoryName(path) ?? "";
            var why = Not.None;
            if (ProcessIdToSessionId(pid, out int session) && session == 0) why = Not.Service;
            else if (path.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase)) why = Not.Store;
            else if (HasParentIn(pid, own)) why = Not.Helper;
            return new(name, path, ArgumentsIn(CommandLine(h), path), FolderOf(h) ?? own, IsAdmin(h), why);
        }
        finally { CloseHandle(h); }
    }

    /// <summary>Started by a program of the same folder (or one above it) that's still running: that one's to start it.</summary>
    private static bool HasParentIn(int pid, string folder)
    {
        if (!RunningPrograms.Get(0).Parents.TryGetValue(pid, out int parent) || parent <= 4) return false;
        IntPtr h = OpenProcess(0x1000, false, parent);
        if (h == IntPtr.Zero) return false;
        try
        {
            string? above = System.IO.Path.GetDirectoryName(FileOf(h));
            return !string.IsNullOrEmpty(above) && (folder + @"\").StartsWith(above.TrimEnd('\\') + @"\", StringComparison.OrdinalIgnoreCase);
        }
        finally { CloseHandle(h); }
    }

    /// <summary>A command line without the program it starts with.</summary>
    internal static string ArgumentsIn(string line, string path)
    {
        line = line.TrimStart();
        if (line.StartsWith('"'))
        {
            int end = line.IndexOf('"', 1);
            return end < 0 ? "" : line[(end + 1)..].Trim();
        }
        if (line.StartsWith(path, StringComparison.OrdinalIgnoreCase)) return line[path.Length..].Trim();
        int space = line.IndexOf(' ');
        return space < 0 ? "" : line[space..].Trim();
    }

    /// <summary>Starts it as it was; what went wrong, or null (also when it's running already).</summary>
    public string? Start()
    {
        if (!CanStart || RunningPrograms.Get(0).Has(Name)) return null;
        if (!File.Exists(Path)) return F("{0} isn't there any more", Path);
        try
        {
            string folder = Directory.Exists(Folder) ? Folder : System.IO.Path.GetDirectoryName(Path) ?? "";
            if (!Admin && ModuleTasks.IsElevated) StartAsUser(Path, Arguments, folder);
            else
                using (Process.Start(new ProcessStartInfo(Path, Arguments) { UseShellExecute = true, WorkingDirectory = folder, Verb = Admin && !ModuleTasks.IsElevated ? "runas" : "" })) { }
            Logging.Log.Here.Info($"Started again: {Path}{(Admin ? " (as administrator)" : "")}");
            return null;
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"Couldn't start {Path}: {ex.Message}");
            return F("Couldn't start {0}: {1}", Name, ex.Message);
        }
    }

    /// <summary>Without administrator rights from a copy of the app that has them: with the desktop's (Explorer's) token.</summary>
    private static void StartAsUser(string path, string arguments, string folder)
    {
        GetWindowThreadProcessId(GetShellWindow(), out int shell);
        IntPtr process = OpenProcess(0x1000, false, shell), token = IntPtr.Zero, copy = IntPtr.Zero;
        try
        {
            if (process == IntPtr.Zero || !OpenProcessToken(process, 0x2 /* DUPLICATE */, out token)
                || !DuplicateTokenEx(token, 0x18B /* ASSIGN_PRIMARY | DUPLICATE | QUERY | ADJUST_DEFAULT | ADJUST_SESSIONID */, IntPtr.Zero, 2, 1, out copy)) throw new Win32Exception();
            var start = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
            var line = new StringBuilder($"\"{path}\" {arguments}".TrimEnd());
            if (!CreateProcessWithTokenW(copy, 0, path, line, 0, IntPtr.Zero, folder, ref start, out var made)) throw new Win32Exception();
            CloseHandle(made.Process);
            CloseHandle(made.Thread);
        }
        finally
        {
            foreach (var h in new[] { process, token, copy }) if (h != IntPtr.Zero) CloseHandle(h);
        }
    }

    private static string FileOf(IntPtr process)
    {
        var text = new StringBuilder(1024);
        int size = text.Capacity;
        return QueryFullProcessImageNameW(process, 0, text, ref size) ? text.ToString() : "";
    }

    private static bool IsAdmin(IntPtr process)
    {
        if (!OpenProcessToken(process, 0x8 /* QUERY */, out var token)) return false;
        try { return GetTokenInformation(token, 20 /* TokenElevation */, out int on, 4, out _) && on != 0; }
        finally { CloseHandle(token); }
    }

    private static string CommandLine(IntPtr process)
    {
        const int size = 70000;   // (a command line is at most 32,767 characters)
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (NtQueryInformationProcess(process, 60 /* ProcessCommandLineInformation */, buffer, size, out _) != 0) return "";
            IntPtr text = Marshal.ReadIntPtr(buffer, 8);
            return text == IntPtr.Zero ? "" : Marshal.PtrToStringUni(text, (ushort)Marshal.ReadInt16(buffer) / 2);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    /// <summary>The folder it runs in (its process parameters' CurrentDirectory), or null.</summary>
    private static string? FolderOf(IntPtr process)
    {
        var buffer = Marshal.AllocHGlobal(48);
        try
        {
            if (NtQueryInformationProcess(process, 0 /* ProcessBasicInformation */, buffer, 48, out _) != 0) return null;
            if (Read(process, Marshal.ReadIntPtr(buffer, 8) + 0x20, 8) is not { } p) return null;
            if (Read(process, (IntPtr)BitConverter.ToInt64(p) + 0x38, 16) is not { } s) return null;
            int length = BitConverter.ToUInt16(s);
            string? folder = length == 0 ? null : Read(process, (IntPtr)BitConverter.ToInt64(s, 8), length) is { } text ? Encoding.Unicode.GetString(text) : null;
            return folder is { Length: > 3 } ? folder.TrimEnd('\\') : folder;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static byte[]? Read(IntPtr process, IntPtr at, int length)
    {
        var bytes = new byte[length];
        return ReadProcessMemory(process, at, bytes, length, out var read) && read == length ? bytes : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public IntPtr Reserved, Desktop, Title;
        public int X, Y, XSize, YSize, XChars, YChars, Fill, Flags;
        public short Show, Reserved2;
        public IntPtr Reserved3, In, Out, Error;
    }

    [StructLayout(LayoutKind.Sequential)] private struct ProcessInformation { public IntPtr Process, Thread; public int ProcessId, ThreadId; }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] private static extern bool ProcessIdToSessionId(int pid, out int session);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageNameW(IntPtr h, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(IntPtr h, IntPtr at, byte[] into, nint length, out nint read);
    [DllImport("ntdll.dll")] private static extern int NtQueryInformationProcess(IntPtr h, int what, IntPtr buffer, int size, out int needed);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr h, int access, out IntPtr token);
    [DllImport("advapi32.dll")] private static extern bool GetTokenInformation(IntPtr token, int what, out int value, int size, out int needed);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool DuplicateTokenEx(IntPtr token, int access, IntPtr security, int level, int type, out IntPtr copy);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessWithTokenW(IntPtr token, int logon, string path, StringBuilder line, int flags, IntPtr environment, string folder, ref StartupInfo start, out ProcessInformation made);
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern int GetWindowThreadProcessId(IntPtr window, out int pid);
}
