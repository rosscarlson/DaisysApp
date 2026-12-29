using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shell;

namespace DaisysApp.Applets.GameDevices;

/// <summary>
/// Giving devices the joystick numbers asked for. Windows has no sure way: <see cref="Assign"/> is DirectInput's own
/// (IDirectInputJoyConfig8, no administrator rights), and <see cref="ReorderTask"/> what's left when that's ignored. The
/// caller reads the numbers afterwards: only that says it worked.
/// </summary>
internal static class JoyOrder
{
    /// <summary>A device and the number (from 0) it's to have.</summary>
    internal sealed record Move(Guid Instance, string Path, int Id);

    private const int Numbers = Joystick.Max;
    private const uint SetType = Joystick.DIJC_REGHWCONFIGTYPE;
    private const uint Exclusive = 1, Background = 8;

    /// <summary>Asks DirectInput for each number. False if it wouldn't let us try at all.</summary>
    public static bool Assign(IEnumerable<Move> moves, IntPtr window)
    {
        var joy = Joystick.OpenConfig();
        if (joy == null) return false;
        try
        {
            int hr = joy.SetCooperativeLevel(window, Exclusive | Background);
            if (hr == 0) hr = joy.Acquire();
            if (hr != 0)
            {
                Logging.Log.Here.Warn($"Joystick configuration: {hr:X8}");
                return false;
            }
            foreach (var m in moves)
            {
                var (from, config) = Find(joy, m.Instance);
                if (from < 0 || from == m.Id) continue;
                hr = joy.SetConfig(m.Id, config!, SetType);
                Logging.Log.Here.Info($"SetConfig {from} → {m.Id}: {hr:X8}");
            }
            joy.SendNotify();
            joy.Unacquire();
            return true;
        }
        finally { Marshal.ReleaseComObject(joy); }
    }

    /// <summary>Has Windows look at the devices again: numbers are given out when something asks.</summary>
    public static void Look()
    {
        Joystick.ConfigChanged();
        if (Joystick.OpenConfig() is not { } joy) return;
        Find(joy, Guid.Empty);
        Marshal.ReleaseComObject(joy);
    }

    private static (int Id, byte[]? Config) Find(Joystick.IJoyConfig joy, Guid instance)
    {
        for (int id = 0; id < Numbers; id++)
            if (Joystick.Config(joy, id) is { } config && Joystick.InstanceIn(config) == instance) return (id, config);
        return (-1, null);
    }

    /// <summary>
    /// Takes joystick number <paramref name="id"/> (from 0) from what has it but isn't a game controller here: while a
    /// device is away its number can go to another part of a wheel (Fanatec's third), and older games don't see the device
    /// when it's back. The number is that part's own "Joystick Id"; without it Windows gives it to the device that kept it.
    /// </summary>
    public static bool Free(int id, int vid, int pid, IReadOnlySet<Guid> here)
    {
        bool freed = false;
        using var root = Registry.CurrentUser.OpenSubKey($@"{ReorderTask.Keys}\VID_{vid:X4}&PID_{pid:X4}\Calibration");
        foreach (var n in root?.GetSubKeyNames() ?? Array.Empty<string>())
        {
            using var key = root!.OpenSubKey(n, writable: true);
            if (key?.GetValue("GUID") is not byte[] { Length: 16 } guid || here.Contains(new Guid(guid))) continue;
            if (key.GetValue("Joystick Id") is not byte[] { Length: 4 } number || BitConverter.ToInt32(number) != id) continue;
            key.DeleteValue("Joystick Id");
            Logging.Log.Here.Info($"Joystick number {id + 1} taken from {vid:X4}:{pid:X4} {new Guid(guid)}, which isn't a controller here");
            freed = true;
        }
        return freed;
    }

    /// <summary>DirectInput's place among the devices of its VID and PID for each instance (the first in Windows' HID list
    /// gets the first, whichever it is).</summary>
    public static Dictionary<Guid, int> Places(int vid, int pid)
    {
        var places = new Dictionary<Guid, int>();
        using var root = Registry.CurrentUser.OpenSubKey($@"{ReorderTask.Keys}\VID_{vid:X4}&PID_{pid:X4}\Calibration");
        foreach (var n in root?.GetSubKeyNames() ?? Array.Empty<string>())
        {
            using var key = root!.OpenSubKey(n);
            if (int.TryParse(n, out int place) && key?.GetValue("GUID") is byte[] { Length: 16 } guid) places[new Guid(guid)] = place;
        }
        return places;
    }

    /// <summary>A device's interface path as the instance id Windows' device tree knows it by.</summary>
    public static string InstanceId(string path)
    {
        string s = path.StartsWith(@"\\?\") ? path[4..] : path;
        int end = s.LastIndexOf("#{", StringComparison.Ordinal);
        return (end > 0 ? s[..end] : s).Replace('#', '\\');
    }
}

/// <summary>
/// As administrator, the way plugging devices in one at a time would: the devices that have to move are switched off,
/// the numbers kept for them set, and they're switched on lowest first, each taking the lowest number free. Not lasting:
/// a device left off comes back with a replug or a restart. Arguments: the file to write what went wrong to, "force"
/// (the programs keeping a device on are closed, "Closed: name (id)" lines) or "ask", "numbers" or "order", then
/// instance|path|number|name, a device each; for "order" also "Parts: path|3 1 2", a device's parts kept in that order.
/// </summary>
/// <remarks>
/// "order" is DirectInput's order, the devices given in the order wanted. It's the order of Windows' list of HID
/// interfaces, where a device replugged or switched off and on keeps its place and only one made anew goes last. So the
/// ones out of place, with all their parts (<see cref="OrderPlan.WithParts"/>), are uninstalled (as Device Manager does) and found again, one at a time.
/// </remarks>
public sealed class ReorderTask : IModuleTask
{
    public const int Done = 0, Refused = 2, NotBack = 3, NoEffect = 4;

    internal const string Keys = @"System\CurrentControlSet\Control\MediaProperties\PrivateProperties\DirectInput";
    internal const string PartsMark = "Parts: ";
    private const int NoUi = 4, Absolute = 1;
    private const int Settle = 1500;

    public int Run(string[] args)
    {
        string report = args[0];
        bool force = args[1] == "force";
        var lines = new List<string>();
        bool order = args[2] == "order";
        var kept = args.Skip(3).Where(a => a.StartsWith(PartsMark)).Select(a => a[PartsMark.Length..].Split('|')).ToDictionary(p => p[0], p => p[1], StringComparer.OrdinalIgnoreCase);
        var moves = args.Skip(3).Where(a => !a.StartsWith(PartsMark)).Select(a => a.Split('|', 4)).Select(p => (Move: new JoyOrder.Move(Guid.Parse(p[0]), p[1], int.Parse(p[2])), Name: p.Length > 3 ? p[3] : p[1]))
            .Where(m => m.Move.Path.StartsWith(@"HID\", StringComparison.OrdinalIgnoreCase) && (order || m.Move.Id is >= 0 and < 16)).ToList();
        if (order) return Order(moves, kept, force, report, lines);
        moves = moves.OrderBy(m => m.Move.Id).ToList();
        var off = new List<(string Name, int Node)>();
        var since = DateTime.Now.AddSeconds(-1);
        int result = Done;
        try
        {
            // every one found before any is switched off
            var nodes = new List<int>();
            foreach (var (m, name) in moves)
            {
                int cr = CM_Locate_DevNodeW(out int node, m.Path, 0);
                if (cr != 0)
                {
                    lines.Add($"{name}: not found ({m.Path}, CR {cr:X})");
                    return result = Refused;
                }
                nodes.Add(node);
            }
            for (int i = 0; i < moves.Count; i++)
            {
                var (m, name) = moves[i];
                int cr = SwitchOff(nodes[i], force, ref since, lines);
                if (cr != 0)
                {
                    lines.Add($"{name}: refused (CR {cr:X}{(cr == VetoedCode ? ", vetoed" : "")})");
                    return result = Refused;
                }
                lines.Add($"{name}: off");
                off.Add((name, nodes[i]));
            }
            Thread.Sleep(Settle);
            foreach (var (m, _) in moves) Keep(m);
            JoyOrder.Look();
            return Done;
        }
        catch (Exception ex)
        {
            lines.Add(ex.Message);
            throw;
        }
        finally
        {
            foreach (var (name, node) in off)
            {
                int cr = CM_Enable_DevNode(node, 0);
                if (cr != 0) lines.Add($"{name}: not switched back on (CR {cr:X})");
                Thread.Sleep(Settle);
                JoyOrder.Look();
            }
            if (result == Refused) lines.AddRange(Vetoes(since));
            try { File.WriteAllLines(report, lines); } catch { }
        }
    }

    /// <summary>DirectInput's order (the remarks above). Only one device is off at a time, and it stops at the first that
    /// can't be, or if Windows doesn't put it last after all.</summary>
    private static int Order(List<(JoyOrder.Move Move, string Name)> wanted, Dictionary<string, string> kept, bool force, string report, List<string> lines)
    {
        var since = DateTime.Now.AddSeconds(-1);
        int result = Done;
        try
        {
            var names = wanted.ToDictionary(w => w.Move.Path, w => w.Name, StringComparer.OrdinalIgnoreCase);
            var before = HidList();
            var all = OrderPlan.WithParts(wanted.Select(w => w.Move.Path).ToList(), before, kept);
            for (int i = 0; i < all.Count; i++)
                if (!names.ContainsKey(all[i])) names[all[i]] = $"{System.Text.RegularExpressions.Regex.Match(all[i], @"(?<=\\)[^\\]+").Value} (part)";
            var todo = OrderPlan.ToEnd(all, before);
            lines.Add("To the end, in turn: " + string.Join(", ", todo.Select(p => names[p])));
            foreach (var path in todo)
            {
                string name = names[path];
                int cr = CM_Locate_DevNodeW(out int node, path, 0);
                int above = 0;
                if (cr == 0) cr = CM_Get_Parent(out above, node, 0);
                if (cr != 0)
                {
                    lines.Add($"{name}: not found ({path}, CR {cr:X})");
                    return result = Refused;
                }
                // off first: that's what a program with it open stops, and says which
                cr = SwitchOff(node, force, ref since, lines);
                if (cr != 0)
                {
                    lines.Add($"{name}: refused (CR {cr:X}{(cr == VetoedCode ? ", vetoed" : "")})");
                    return result = Refused;
                }
                int error = Uninstall(path);
                if (error != 0)
                {
                    CM_Enable_DevNode(node, 0);
                    lines.Add($"{name}: refused (uninstall {error:X})");
                    return result = Refused;
                }
                if (!Back(path, above))
                {
                    lines.Add($"{name}: not back");
                    return result = NotBack;
                }
                var now = HidList();
                if (now.FindIndex(p => p.Equals(path, StringComparison.OrdinalIgnoreCase)) is var at
                    && now.FindLastIndex(p => names.ContainsKey(p)) != at)
                {
                    lines.Add($"{name}: back, but not last");
                    return result = NoEffect;
                }
                lines.Add($"{name}: last");
            }
            return Done;
        }
        catch (Exception ex)
        {
            lines.Add(ex.Message);
            throw;
        }
        finally
        {
            JoyOrder.Look();
            if (result == Refused) lines.AddRange(Vetoes(since));
            try { File.WriteAllLines(report, lines); } catch { }
        }
    }

    /// <summary>Has what the device is on look for it again until it's there and working; after 8 s that is switched off and
    /// on too, as a replug would.</summary>
    private static bool Back(string path, int above)
    {
        for (int i = 0; i < 50; i++)
        {
            if (i % 10 == 0) CM_Reenumerate_DevNode(above, 1);   // (CM_REENUMERATE_SYNCHRONOUS)
            if (HidList().Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                Thread.Sleep(300);
                return true;
            }
            if (i == 20 && Disable(above) == 0) CM_Enable_DevNode(above, 0);
            Thread.Sleep(400);
        }
        return false;
    }

    /// <summary>Windows' list of the HID devices there, by instance id, in its order: DirectInput's.</summary>
    internal static List<string> HidList()
    {
        var hid = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        for (int tries = 0; tries < 5; tries++)
        {
            if (CM_Get_Device_Interface_List_SizeW(out int size, ref hid, null, 0) != 0) break;
            var buffer = new char[size + 512];
            if (CM_Get_Device_Interface_ListW(ref hid, null, buffer, buffer.Length, 0) == 0)
                return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(JoyOrder.InstanceId).ToList();
        }
        throw new InvalidOperationException("Windows wouldn't list the HID devices");
    }

    /// <summary>What Device Manager's Uninstall Device does (its driver stays). 0, or Windows' error.</summary>
    private static int Uninstall(string path)
    {
        IntPtr set = SetupDiCreateDeviceInfoList(IntPtr.Zero, IntPtr.Zero);
        if (set == new IntPtr(-1)) return Marshal.GetLastWin32Error();
        try
        {
            var data = new DevInfo { Size = Marshal.SizeOf<DevInfo>() };
            if (!SetupDiOpenDeviceInfoW(set, path, IntPtr.Zero, 0, ref data)) return Marshal.GetLastWin32Error();
            return DiUninstallDevice(IntPtr.Zero, set, ref data, 0, out _) ? 0 : Marshal.GetLastWin32Error();
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
    }

    /// <summary>Switches it off; forced, the programs Windows says keep it on are closed, and it's tried again.</summary>
    private static int SwitchOff(int node, bool force, ref DateTime since, List<string> lines)
    {
        int cr = Disable(node);
        for (int round = 0; cr == VetoedCode && force && round < 3; round++)
        {
            var tried = DateTime.Now;
            if (Close(Vetoes(since), lines) == 0) break;
            Thread.Sleep(500);
            since = tried;
            cr = Disable(node);
        }
        return cr;
    }

    private const int VetoedCode = 0x17;   // CR_REMOVE_VETOED

    private static int Disable(int node)
    {
        int cr = CM_Disable_DevNode(node, NoUi);
        return cr == 0 ? 0 : CM_Disable_DevNode(node, NoUi | Absolute);
    }

    /// <summary>Windows' own and Daisy's App are never closed.</summary>
    private static readonly HashSet<string> Kept = new(StringComparer.OrdinalIgnoreCase)
        { "System", "Idle", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost", "dwm", "explorer", "fontdrvhost", "Registry", "audiodg" };

    /// <summary>Starts a report's line with a <see cref="ClosedProgram"/>.</summary>
    internal const string ClosedMark = "Program: ";

    /// <summary>Closes the programs in these "Vetoed:" lines; how many were.</summary>
    private static int Close(IEnumerable<string> vetoes, List<string> lines)
    {
        int n = 0;
        string me = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "");
        var closing = new List<(System.Diagnostics.Process Process, ClosedProgram Program)>();
        foreach (var id in vetoes.Select(v => System.Text.RegularExpressions.Regex.Match(v, @"process id (\d+)")).Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).Distinct())
        {
            try
            {
                var p = System.Diagnostics.Process.GetProcessById(id);
                string name = p.ProcessName;
                if (id == Environment.ProcessId || id <= 4 || Kept.Contains(name) || name.Equals(me, StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith("DaisysApp", StringComparison.OrdinalIgnoreCase))
                {
                    lines.Add($"Not closed: {name} ({id})");
                    continue;
                }
                closing.Add((p, ClosedProgram.Of(id, name)));
            }
            catch (Exception ex) { lines.Add($"Couldn't close {id}: {ex.Message}"); }
        }
        // (what each is, for starting it again, is asked before any is closed)
        foreach (var (p, program) in closing)
            using (p)
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                    lines.Add($"Closed: {program.Name} ({p.Id})");
                    lines.Add(ClosedMark + System.Text.Json.JsonSerializer.Serialize(program));
                    n++;
                }
                catch (Exception ex) { lines.Add($"Couldn't close {program.Name}: {ex.Message}"); }
        return n;
    }

    /// <summary>The programs Windows says stopped a device being switched off since then (Kernel-PnP's event 225).</summary>
    private static IEnumerable<string> Vetoes(DateTime since)
    {
        var found = new List<string>();
        try
        {
            string query = $"*[System[Provider[@Name='Microsoft-Windows-Kernel-PnP'] and (EventID=225) and TimeCreated[@SystemTime>='{since.ToUniversalTime():o}']]]";
            using var reader = new System.Diagnostics.Eventing.Reader.EventLogReader(new System.Diagnostics.Eventing.Reader.EventLogQuery("System", System.Diagnostics.Eventing.Reader.PathType.LogName, query));
            for (var e = reader.ReadEvent(); e != null && found.Count < 10; e = reader.ReadEvent())
                using (e)
                {
                    string text = "";
                    try { text = e.FormatDescription() ?? ""; } catch { }
                    if (text.Length == 0) text = string.Join(", ", e.Properties.Select(p => p.Value?.ToString()));
                    found.Add("Vetoed: " + text.Trim());
                }
        }
        catch (Exception ex) { found.Add("Couldn't read the vetoes: " + ex.Message); }
        return found;
    }

    /// <summary>The number kept for the device: on the key whose GUID value is its instance.</summary>
    private static void Keep(JoyOrder.Move m)
    {
        using var root = Registry.CurrentUser.OpenSubKey(Keys);
        if (root == null) return;
        foreach (var product in root.GetSubKeyNames())
        {
            using var calibration = root.OpenSubKey(product + @"\Calibration");
            if (calibration == null) continue;
            foreach (var n in calibration.GetSubKeyNames())
            {
                using var key = calibration.OpenSubKey(n, writable: true);
                if (key?.GetValue("GUID") is byte[] { Length: 16 } guid && new Guid(guid) == m.Instance)
                    key.SetValue("Joystick Id", BitConverter.GetBytes(m.Id), RegistryValueKind.Binary);
            }
        }
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Locate_DevNodeW(out int node, string id, int flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Disable_DevNode(int node, int flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Enable_DevNode(int node, int flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct DevInfo { public int Size; public Guid Class; public int Node; public IntPtr Reserved; }

    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_Parent(out int parent, int node, int flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Reenumerate_DevNode(int node, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Get_Device_Interface_List_SizeW(out int size, ref Guid type, string? id, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Get_Device_Interface_ListW(ref Guid type, string? id, [Out] char[] buffer, int size, int flags);
    [DllImport("setupapi.dll", SetLastError = true)] private static extern IntPtr SetupDiCreateDeviceInfoList(IntPtr type, IntPtr window);
    [DllImport("setupapi.dll", SetLastError = true)] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool SetupDiOpenDeviceInfoW(IntPtr set, string id, IntPtr window, int flags, ref DevInfo data);
    [DllImport("newdev.dll", SetLastError = true)] private static extern bool DiUninstallDevice(IntPtr window, IntPtr set, ref DevInfo data, int flags, out bool reboot);
}
