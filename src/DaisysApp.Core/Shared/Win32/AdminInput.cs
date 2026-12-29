using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using DaisysApp.Logging;
using static DaisysApp.Shared.Win32.Native;

namespace DaisysApp.Shared.Win32;

/// <summary>
/// Keys and mouse for a program that runs as administrator (Star Citizen, started by its launcher so). Windows drops
/// what an ordinary program sends to one, without an error, so <see cref="Native.Send"/> passes it here while such a
/// window is in front: to a second copy of the app with administrator rights (<c>DaisysApp.exe --admin-input</c>,
/// <see cref="RunHelper"/>), over a named pipe, which sends it. The app itself stays an ordinary program.
///
/// The helper is started by a task ("Input", beside "Update": no question from Windows) the first time a program run as
/// administrator is in front, and exits when the app does. It takes input only from the app's own program file, one
/// connection at a time, and presses nothing in Windows' own programs (a terminal, regedit…), only lets go of keys there.
/// </summary>
public static class AdminInput
{
    /// <summary>The argument of the copy that sends.</summary>
    public const string Argument = "--admin-input";

    /// <summary>The most inputs one message carries.</summary>
    private const int MaxInputs = 256;

    private static string PipeName => $"{AppPaths.ShortName}.AdminInput.{Process.GetCurrentProcess().SessionId}";
    private static string TaskName => $@"{AppPaths.ShortName}\Input";
    private static readonly int inputSize = Marshal.SizeOf<INPUT>();

    // ---------------------------------------------------------------- the app's side

    private static readonly object gate = new();
    private static NamedPipeClientStream? pipe;
    private static Timer? watch;
    private static int starting;
    private static long nextStart;
    private static bool told;

    /// <summary>Watches for a program run as administrator in front, to have the helper ready before the first key (App, once).</summary>
    public static void Start()
    {
        if (Environment.IsPrivilegedProcess || watch != null) return;
        watch = new Timer(_ => { try { Watch(); } catch (Exception ex) { Log.App.Warn("Admin input", ex); } }, null, 2000, 1000);
    }

    private static void Watch()
    {
        if (pipe != null) return;
        var target = Of(GetForegroundWindow());
        if (target is { Elevated: true, Allowed: true }) StartHelper(target.Name);
    }

    /// <summary>Sends the inputs through the helper, if a program run as administrator would get them; false: send them directly.</summary>
    internal static bool TrySend(INPUT[] inputs)
    {
        if (Environment.IsPrivilegedProcess) return false;
        var front = Of(GetForegroundWindow());
        bool elevated = front.Elevated || inputs.Any(i => i.type == INPUT_MOUSE) && Of(UnderPointer()).Elevated;
        if (!elevated || inputs.Length > MaxInputs) return false;
        lock (gate)
        {
            if (pipe == null) return false;
            try
            {
                var data = new byte[4 + inputs.Length * inputSize];
                BitConverter.TryWriteBytes(data, inputs.Length);
                MemoryMarshal.AsBytes(inputs.AsSpan()).CopyTo(data.AsSpan(4));
                pipe.Write(data);
                return true;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                Log.App.Warn("Admin input: the helper went away", ex);
                pipe.Dispose();
                pipe = null; // (Watch starts it again)
                return false;
            }
        }
    }

    private static void StartHelper(string program)
    {
        if (Environment.TickCount64 < nextStart || Interlocked.Exchange(ref starting, 1) != 0) return;
        try
        {
            Log.App.Info($"Admin input: {program} runs as administrator; starting the helper that sends it keys");
            bool ran = RunTask(TaskName);
            if (!ran && RequestTask()) ran = RunTask(TaskName);
            if (ran)
            {
                var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.None, TokenImpersonationLevel.Identification);
                try
                {
                    client.Connect(10_000);
                    lock (gate) pipe = client;
                    Log.App.Info("Admin input: the helper is ready");
                    return;
                }
                catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
                {
                    client.Dispose();
                    Log.App.Warn("Admin input: the helper didn't answer", ex);
                }
            }
            else Log.App.Warn($"Admin input: no {TaskName} task, and it couldn't be added");
            nextStart = Environment.TickCount64 + 60_000;
            if (told) return;
            told = true;
            Shell.Notifications.Show(AppPaths.DisplayName, F("{0} runs as administrator, so it can't be sent keys.", program));
        }
        finally { Volatile.Write(ref starting, 0); }
    }

    private static bool RunTask(string name) => Schtasks("/run", "/tn", name) == 0;

    private static int Schtasks(params string[] args)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe")) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) info.ArgumentList.Add(a);
        using var p = Process.Start(info);
        return p != null && p.WaitForExit(10_000) ? p.ExitCode : -1;
    }

    // ---------------------------------------------------------------- the task

    // A LAN build is put in place without the installer, which adds the tasks: the app leaves this file and starts the
    // Update task (elevated), which adds the Input task and does nothing else (TaskRequested).
    private static string RequestFile => Path.Combine(Path.GetDirectoryName(AppPaths.LogFolder)!, "add-input-task");

    private static bool RequestTask()
    {
        try
        {
            File.WriteAllText(RequestFile, "");
            if (!RunTask($@"{AppPaths.ShortName}\Update")) return false;
            for (int i = 0; i < 60; i++)
            {
                Thread.Sleep(250);
                if (Schtasks("/query", "/tn", TaskName) == 0) return true;
            }
            return false;
        }
        finally { try { File.Delete(RequestFile); } catch { } }
    }

    /// <summary>For the Update task: whether it was started just to add the Input task (asked in the last minute).</summary>
    public static bool TaskRequested()
    {
        try
        {
            if (!File.Exists(RequestFile)) return false;
            bool fresh = DateTime.UtcNow - File.GetLastWriteTimeUtc(RequestFile) < TimeSpan.FromMinutes(1);
            File.Delete(RequestFile);
            return fresh;
        }
        catch { return false; }
    }

    /// <summary>Adds the Input task for this user and program (elevated; the installer's Tasks.ps1 adds the same one).
    /// <paramref name="folder"/>: where only administrators can write, for the task's file.</summary>
    public static int AddTask(string folder)
    {
        static string X(string s) => System.Security.SecurityElement.Escape(s);
        string xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo><Description>{X($"Sends {AppPaths.DisplayName}'s keys to programs that run as administrator (started by the app).")}</Description></RegistrationInfo>
              <Principals><Principal id="Author"><UserId>{X(WindowsIdentity.GetCurrent().Name)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
              <Settings>
                <MultipleInstancesPolicy>Parallel</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>4</Priority>
              </Settings>
              <Actions Context="Author"><Exec><Command>{X(Environment.ProcessPath!)}</Command><Arguments>{Argument}</Arguments></Exec></Actions>
            </Task>
            """;
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "input-task.xml");
        File.WriteAllText(file, xml, Encoding.Unicode);
        try
        {
            int code = Schtasks("/create", "/tn", TaskName, "/xml", file, "/f");
            Log.App.Info($"Admin input: {TaskName} task {(code == 0 ? "added" : $"not added ({code})")}");
            return code;
        }
        finally { try { File.Delete(file); } catch { } }
    }

    // ---------------------------------------------------------------- the helper's side (elevated)

    /// <summary>
    /// Sends what the app passes until it goes, then lets go of anything still held. <paramref name="send"/>: where it
    /// goes (a test's own; Windows by default).
    /// </summary>
    public static int RunHelper(Action<INPUT[]>? send = null)
    {
        send ??= inputs => SendDirect(inputs);
        try
        {
            var security = new PipeSecurity();
            security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User!, PipeAccessRights.ReadWrite, AccessControlType.Allow));
            // (one instance: a second helper can't make it, and exits)
            using var server = NamedPipeServerStreamAcl.Create(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 64 * 1024, 0, security);
            using (var wait = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                server.WaitForConnectionAsync(wait.Token).GetAwaiter().GetResult();
            if (!GetNamedPipeClientProcessId(server.SafePipeHandle.DangerousGetHandle(), out uint client) ||
                !string.Equals(PathOf(client), Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
            {
                Log.App.Warn($"Admin input: a connection from another program refused ({PathOf(client) ?? "unknown"})");
                return 2;
            }

            var held = new Dictionary<(uint, uint), INPUT>();
            try
            {
                var count = new byte[4];
                while (Fill(server, count))
                {
                    int n = BitConverter.ToInt32(count);
                    if (n is < 1 or > MaxInputs) return 3;
                    var data = new byte[n * inputSize];
                    if (!Fill(server, data)) break;
                    var inputs = MemoryMarshal.Cast<byte, INPUT>(data).ToArray();
                    if (!MayPress(inputs)) inputs = inputs.Where(IsRelease).ToArray();
                    if (inputs.Length == 0) continue;
                    foreach (var i in inputs) Track(held, i);
                    send(inputs);
                }
            }
            finally { if (held.Count > 0) send(held.Values.ToArray()); }
            return 0;
        }
        catch (OperationCanceledException) { return 1; } // nobody connected
        catch (Exception ex)
        {
            Log.App.Warn("Admin input: the helper stopped", ex);
            return 1;
        }
    }

    private static bool Fill(Stream from, byte[] buffer)
    {
        try { from.ReadExactly(buffer); return true; }
        catch (EndOfStreamException) { return false; }
    }

    private static bool MayPress(INPUT[] inputs)
    {
        static bool Ok(Target t) => !t.Elevated || t.Allowed;
        return Ok(Of(GetForegroundWindow())) && (inputs.All(i => i.type != INPUT_MOUSE) || Ok(Of(UnderPointer())));
    }

    private const uint MouseDowns = MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_RIGHTDOWN | MOUSEEVENTF_MIDDLEDOWN | MOUSEEVENTF_XDOWN;
    private const uint MouseUps = MouseDowns << 1;

    private static bool IsRelease(INPUT i) =>
        i.type == INPUT_KEYBOARD ? (i.U.ki.dwFlags & KEYEVENTF_KEYUP) != 0 : i.type == INPUT_MOUSE && (i.U.mi.dwFlags & ~MouseUps) == 0 && i.U.mi.dwFlags != 0;

    /// <summary>What's held, each with the input that lets go of it.</summary>
    private static void Track(Dictionary<(uint, uint), INPUT> held, INPUT i)
    {
        if (i.type == INPUT_KEYBOARD)
        {
            var key = (1u << 31 | i.U.ki.dwFlags & ~KEYEVENTF_KEYUP, (uint)i.U.ki.wVk << 16 | i.U.ki.wScan);
            if (IsRelease(i)) held.Remove(key);
            else held[key] = INPUT.Key(i.U.ki.wVk, i.U.ki.wScan, i.U.ki.dwFlags | KEYEVENTF_KEYUP);
        }
        else if (i.type == INPUT_MOUSE)
        {
            uint down = i.U.mi.dwFlags & MouseDowns, up = i.U.mi.dwFlags & MouseUps;
            uint data = (uint)i.U.mi.mouseData;
            if (up != 0) held.Remove((up, data));
            if (down != 0) held[(down << 1, data)] = INPUT.Mouse(down << 1, 0, 0, (int)data);
        }
    }

    // ---------------------------------------------------------------- whose window it is

    /// <summary>A window's program: run as administrator, and one keys may be pressed in by the helper.</summary>
    public readonly record struct Target(bool Elevated, bool Allowed, string Name);

    private static readonly Dictionary<uint, (long Until, Target Target)> known = [];

    /// <summary>The program whose window this is (kept 10 s by process: it's asked for every key).</summary>
    public static Target Of(IntPtr window)
    {
        if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out uint pid) == 0 || pid == 0) return default;
        long now = Environment.TickCount64;
        lock (known)
        {
            if (known.TryGetValue(pid, out var k) && now < k.Until) return k.Target;
            if (known.Count > 64) known.Clear();
            string? path = PathOf(pid);
            var target = new Target(IsElevated(pid), path != null && !IsWindowsOwn(path), Path.GetFileName(path) ?? $"Process {pid}");
            known[pid] = (now + 10_000, target);
            return target;
        }
    }

    private static bool IsWindowsOwn(string path) =>
        path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase) ||
        Path.GetFileName(path).Equals("WindowsTerminal.exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>High integrity or above; a process Windows won't let an ordinary program ask is one too.</summary>
    private static bool IsElevated(uint pid)
    {
        IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (process == IntPtr.Zero) return Marshal.GetLastWin32Error() == ERROR_ACCESS_DENIED;
        try
        {
            if (!OpenProcessToken(process, TOKEN_QUERY, out IntPtr token)) return Marshal.GetLastWin32Error() == ERROR_ACCESS_DENIED;
            IntPtr buffer = Marshal.AllocHGlobal(256);
            try
            {
                if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, 256, out _)) return false;
                IntPtr sid = Marshal.ReadIntPtr(buffer);
                int last = Marshal.ReadByte(GetSidSubAuthorityCount(sid)) - 1;
                return Marshal.ReadInt32(GetSidSubAuthority(sid, last)) >= SECURITY_MANDATORY_HIGH_RID;
            }
            finally { Marshal.FreeHGlobal(buffer); CloseHandle(token); }
        }
        finally { CloseHandle(process); }
    }

    private static string? PathOf(uint pid)
    {
        IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (process == IntPtr.Zero) return null;
        try
        {
            var path = new StringBuilder(1024);
            int size = path.Capacity;
            return QueryFullProcessImageNameW(process, 0, path, ref size) ? path.ToString() : null;
        }
        finally { CloseHandle(process); }
    }

    private static IntPtr UnderPointer() => GetCursorPos(out var at) ? WindowFromPoint(at) : IntPtr.Zero;

    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, TOKEN_QUERY = 8;
    private const int TokenIntegrityLevel = 25, SECURITY_MANDATORY_HIGH_RID = 0x3000, ERROR_ACCESS_DENIED = 5;

    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pt at);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Pt at);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags, StringBuilder path, ref int size);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out uint pid);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetTokenInformation(IntPtr token, int kind, IntPtr buffer, int size, out int needed);
    [DllImport("advapi32.dll")] private static extern IntPtr GetSidSubAuthority(IntPtr sid, int index);
    [DllImport("advapi32.dll")] private static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
}
