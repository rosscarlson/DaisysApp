using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using DaisysApp.Applets.Hardware.Performance;
using DaisysApp.Logging;
using DaisysApp.Settings;
using DaisysApp.Shared.Hardware;
using DaisysApp.Shell;
using Microsoft.Win32;
using Vortice.DXGI;

namespace DaisysApp.Applets.Hardware.GpuAssign;

/// <summary>A program kept on a graphics card (since 3.34.0): which, and where its program file is found.</summary>
public sealed class GpuRule
{
    /// <summary>The program file last seen (its full path).</summary>
    public string Path { get; set; } = "";
    /// <summary>3.34.0's choice, Windows' 1 (power saving) or 2 (high performance): made a card (<see cref="Adapter"/>) when it's read.</summary>
    public int Preference { get; set; }
    /// <summary>The card, as Windows' Specific GPU names it: vendor, device and subsystem ids ("10DE&amp;1B06&amp;66963842").</summary>
    public string Adapter { get; set; } = "";
    /// <summary>The card's name when it was picked.</summary>
    public string Gpu { get; set; } = "";
}

/// <summary>A graphics card: its number as the app counts them (GPU 0, GPU 1, as Performance shows), name and ids.</summary>
public sealed record Gpu(long Luid, int Index, string Name, string Adapter);

/// <summary>
/// A kept program now: running or not, the card it's using (null: none yet, or not running), whether that's the wrong
/// one, and (since 4.28.2) which of its helpers is on it (null: the program itself), such as Discord's gpu_encoder_helper.exe.
/// </summary>
public sealed record GpuStatus(bool Running, Gpu? On, bool Wrong, string? Who = null);

/// <summary>Saved in %APPDATA%\DaisysApp\GpuAssign.json (since 4.28.0; Performance.json's GpuRules before).</summary>
public sealed class GpuAssignSettings
{
    /// <summary>The programs kept on a card, by their file's name ("Discord.exe").</summary>
    public Dictionary<string, GpuRule> Rules { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The title bar's bubble while a program is on the wrong card.</summary>
    public bool Bubble { get; set; } = true;
    /// <summary>Performance.json's rules taken over.</summary>
    public bool Moved { get; set; }

    private sealed class OldRules { public Dictionary<string, GpuRule> GpuRules { get; set; } = new(); }

    public static GpuAssignSettings Load()
    {
        var s = JsonStore.Load<GpuAssignSettings>("GpuAssign");
        s.Rules = new(s.Rules, StringComparer.OrdinalIgnoreCase);
        if (!s.Moved)
        {
            foreach (var (name, rule) in JsonStore.Load<OldRules>("Performance").GpuRules) s.Rules.TryAdd(name, rule);
            s.Moved = true;
            s.Save();
        }
        return s;
    }

    public void Save() => JsonStore.Save("GpuAssign", this);
}

/// <summary>
/// Which graphics card a program runs on (GPU Assign, and Performance's Restart on…): Windows' own setting (Settings →
/// Display → Graphics), a value per program file in <c>HKCU\Software\Microsoft\DirectX\UserGpuPreferences</c>, which a
/// program reads as it starts. It's Windows' Specific GPU (<c>SpecificAdapter=VEN&amp;DEV&amp;SUBSYS;GpuPreference=1073741824;</c>),
/// so any card can be picked, not only "power saving" or "high performance". A program in a numbered folder takes the
/// other programs in it along (since 4.28.2: its helpers, such as Discord's gpu_encoder_helper.exe, which encodes a
/// stream, in <c>app-1.0.9268\modules\discord_voice-1\…</c>). A program that updates into a new folder
/// each time (Discord's <c>app-1.0.9…</c>) would lose it, so the choice is kept by the program's name and written again
/// for each copy of it in the folder above a numbered folder: at the start, as soon as an update puts a new one there,
/// and for any copy seen running. While a kept program runs, the card it uses is read every 10 s (Windows' GPU Process
/// Memory counters, the card it has the most on); on another than its own, the title bar's bubble says so, and
/// <see cref="Restart"/> starts it again on its own. One for the module: Performance and GPU Assign share it
/// (<see cref="Start"/>/<see cref="Stop"/> counted).
/// </summary>
public sealed partial class GpuPrefs
{
    public static GpuPrefs Shared { get; } = new();

    private const string Key = @"Software\Microsoft\DirectX\UserGpuPreferences";
    private const string Specific = "1073741824"; // Windows' GpuPreference for a card picked by name
    private const string MemoryCounter = @"\GPU Process Memory(*)\Total Committed";
    private const string BadgeId = "GpuAssign";
    private readonly GpuAssignSettings settings = GpuAssignSettings.Load();
    private readonly Dictionary<string, FileSystemWatcher> watchers = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Each kept program's helpers' file names (the other programs in its numbered folders), found as it's watched.</summary>
    private readonly Dictionary<string, HashSet<string>> helpers = new(StringComparer.OrdinalIgnoreCase);
    private readonly object gate = new();
    private Dictionary<string, GpuStatus> statuses = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<Gpu>? gpus;
    private (long Saving, long Fast)? ranked;
    private PdhQuery? query;
    private Timer? timer;
    private int users, busy;

    private GpuPrefs() { }

    /// <summary>A rule, a status or the bubble's setting changed (on any thread).</summary>
    public event Action? Changed;

    public GpuAssignSettings Settings => settings;

    /// <summary>Each kept program's status, by its file's name.</summary>
    public IReadOnlyDictionary<string, GpuStatus> Statuses { get { lock (gate) return statuses; } }

    /// <summary>The graphics cards (not Microsoft's software one), in DXGI's order, as Performance numbers them.</summary>
    public IReadOnlyList<Gpu> Gpus
    {
        get
        {
            if (gpus != null) return gpus;
            var list = new List<Gpu>();
            try
            {
                using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
                for (uint i = 0; factory.EnumAdapters1(i, out var a).Success; i++)
                    using (a)
                    {
                        var d = a.Description1;
                        if ((d.Flags & AdapterFlags.Software) != 0) continue;
                        list.Add(new Gpu(((long)d.Luid.HighPart << 32) | d.Luid.LowPart, list.Count, d.Description.Trim(),
                            $"{d.VendorId:X4}&{d.DeviceId:X4}&{d.SubsystemId:X}"));
                    }
            }
            catch (Exception ex) { Log.Here.Warn("GPU Assign: listing the graphics cards", ex); }
            return gpus = list;
        }
    }

    /// <summary>The card a rule keeps its program on (null: that card isn't in the PC now).</summary>
    public Gpu? GpuOf(GpuRule rule) => Gpus.FirstOrDefault(g => g.Adapter.Equals(rule.Adapter, StringComparison.OrdinalIgnoreCase));

    public void Start()
    {
        lock (gate) if (users++ > 0) return;
        foreach (var (name, rule) in settings.Rules.ToList())
        {
            Upgrade(rule);
            Watch(name, rule);
        }
        timer = new Timer(_ => Check(), null, 3000, 10000);
    }

    public void Stop()
    {
        lock (gate) if (users == 0 || --users > 0) return;
        timer?.Dispose();
        timer = null;
        lock (watchers)
        {
            foreach (var w in watchers.Values) w.Dispose();
            watchers.Clear();
        }
        query?.Dispose();
        query = null;
        TitleBadges.Set(BadgeId, null);
    }

    /// <summary>The rule for a program, by its file's name.</summary>
    public GpuRule? RuleFor(string path) => settings.Rules.GetValueOrDefault(System.IO.Path.GetFileName(path));

    /// <summary>Keeps <paramref name="path"/>'s program (and its copies after updates) on <paramref name="gpu"/>.</summary>
    public void Choose(string path, Gpu gpu) => Choose(System.IO.Path.GetFileName(path), path, gpu);

    /// <summary>
    /// (Since 4.28.1) Keeps a program on <paramref name="gpu"/> by its name ("discord_clips.exe"), typed or picked:
    /// its file is the one running, else one found in the folders of the programs kept already (Discord's helpers
    /// are in its own), else none until it's seen running.
    /// </summary>
    public void ChooseByName(string name, Gpu gpu)
    {
        string? path = RunningPrograms.Get().PidsOf(name).Select(PerformanceView.ImagePath).FirstOrDefault(p => p != null)
            ?? settings.Rules.Values.Where(r => r.Path.Length > 0).Select(r => Root(r.Path, out _)).Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(root => Find(root, name, true)).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        Choose(name, path ?? "", gpu);
    }

    private void Choose(string name, string path, Gpu gpu)
    {
        var rule = new GpuRule { Path = path, Adapter = gpu.Adapter, Gpu = gpu.Name };
        settings.Rules[name] = rule;
        settings.Save();
        if (path.Length > 0) Write(path, rule);
        Watch(name, rule);
        Log.Here.Info($"GPU Assign: {name} kept on GPU {gpu.Index} {gpu.Name} ({gpu.Adapter}, {(path.Length > 0 ? path : "its file not found yet")})");
        Check();
    }

    /// <summary>Windows picks again: the rule and its values go.</summary>
    public void Forget(string path)
    {
        string name = System.IO.Path.GetFileName(path);
        if (!settings.Rules.Remove(name, out var rule)) return;
        settings.Save();
        var helperFiles = Helpers(name, rule).ToList();
        lock (watchers)
        {
            if (watchers.Remove(name, out var w)) w.Dispose();
            helpers.Remove(name);
        }
        foreach (var file in Copies(name, rule).Concat(helperFiles).Append(path).Where(f => f.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)) Write(file, null);
        Log.Here.Info($"GPU Assign: {name} no longer kept on a graphics card");
        Check();
    }

    public void SetBubble(bool on)
    {
        settings.Bubble = on;
        settings.Save();
        Check();
    }

    /// <summary>
    /// Ends every copy of the program running (the main one last, so it doesn't start the others again) and starts it
    /// again from the file it ran from (the newest copy's, after an update). The number of processes ended.
    /// </summary>
    public Task<int> Restart(string name) => Task.Run(() =>
    {
        var running = Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(name)).ToList();
        string? path = running.Select(p => PerformanceView.ImagePath(p.Id)).FirstOrDefault(p => p != null) ?? settings.Rules.GetValueOrDefault(name)?.Path;
        if (settings.Rules.GetValueOrDefault(name) is { } rule)
            foreach (var (pid, _) in HelperPids(RunningPrograms.Get(0), name, rule))
                try { running.Add(Process.GetProcessById(pid)); } catch { }
        if (path == null || !File.Exists(path)) throw new FileNotFoundException(F("{0} wasn't found", name));
        var pids = running.Select(p => p.Id).ToHashSet();
        foreach (var p in running.OrderBy(p => { try { return pids.Contains(ParentOf(p)) ? 0 : 1; } catch { return 0; } }))
            try { p.Kill(); } catch { }
        foreach (var p in running)
            using (p) try { p.WaitForExit(10000); } catch { }
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(path) ?? "" });
        Log.Here.Info($"GPU Assign: restarted {name} ({running.Count} processes, {path})");
        Thread.Sleep(5000);
        Check();
        return running.Count;
    });

    private static int ParentOf(Process p) => RunningPrograms.Get(2000).Parents.GetValueOrDefault(p.Id);

    /// <summary>3.34.0's rule by Windows' ranking (1 power saving, 2 high performance) made the card it meant then.</summary>
    private void Upgrade(GpuRule rule)
    {
        if (rule.Adapter.Length > 0 || rule.Preference == 0) return;
        ranked ??= Ranked();
        long luid = rule.Preference == 1 ? ranked.Value.Saving : ranked.Value.Fast;
        if (Gpus.FirstOrDefault(g => g.Luid == luid) is not { } g) return;
        rule.Adapter = g.Adapter;
        rule.Gpu = g.Name;
        rule.Preference = 0;
        settings.Save();
    }

    /// <summary>The power saving and the high performance cards' LUIDs, as Windows ranks them.</summary>
    private static (long Saving, long Fast) Ranked()
    {
        try
        {
            using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory6>();
            return (First(factory, GpuPreference.MinimumPower), First(factory, GpuPreference.HighPerformance));
        }
        catch { return (0, 0); }

        static long First(IDXGIFactory6 f, GpuPreference p)
        {
            for (uint i = 0; f.EnumAdapterByGpuPreference(i, p, out IDXGIAdapter1? a).Success && a != null; i++)
                using (a)
                {
                    var d = a.Description1;
                    if ((d.Flags & AdapterFlags.Software) == 0) return ((long)d.Luid.HighPart << 32) | d.Luid.LowPart;
                }
            return 0;
        }
    }

    /// <summary>
    /// Every 10 s (and after a change): each kept program running has its value written for the file it runs from (a
    /// copy that came while the app wasn't watching), and the card it's using read; the bubble shows those on another.
    /// </summary>
    private void Check()
    {
        if (Interlocked.Exchange(ref busy, 1) == 1) return;
        try
        {
            var now = new Dictionary<string, GpuStatus>(StringComparer.OrdinalIgnoreCase);
            var snap = RunningPrograms.Get(3000);
            Dictionary<(int Pid, long Luid), double>? memory = null;
            foreach (var (name, rule) in settings.Rules.ToList())
            {
                var pids = snap.PidsOf(name);
                if (pids.Count == 0) { now[name] = new GpuStatus(false, null, false); continue; }
                var family = pids.Select(p => (Pid: p, Name: "")).Concat(HelperPids(snap, name, rule)).ToList();
                foreach (var path in pids.Select(PerformanceView.ImagePath).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    Write(path, rule);
                    if (!path.Equals(rule.Path, StringComparison.OrdinalIgnoreCase))
                    {
                        bool first = rule.Path.Length == 0;
                        rule.Path = path;
                        settings.Save();
                        if (first) Watch(name, rule);
                    }
                }
                memory ??= Memory();
                // Each process's card (the one it has the most on): the program's own, or the first on another card
                Gpu? on = null;
                string? who = null;
                bool off = false;
                foreach (var (pid, helper) in family)
                {
                    var card = memory.Where(m => m.Key.Pid == pid && m.Value > 0).OrderByDescending(m => m.Value)
                        .Select(m => Gpus.FirstOrDefault(g => g.Luid == m.Key.Luid)).FirstOrDefault();
                    if (card == null) continue;
                    off = !card.Adapter.Equals(rule.Adapter, StringComparison.OrdinalIgnoreCase);
                    if (off || on == null) (on, who) = (card, helper.Length > 0 ? helper : null);
                    if (off) break;
                }
                now[name] = new GpuStatus(true, on, off, off ? who : null);
            }

            bool changed;
            lock (gate)
            {
                changed = now.Count != statuses.Count || now.Any(s => statuses.GetValueOrDefault(s.Key) != s.Value);
                foreach (var (name, s) in now)
                    if (s.Wrong && statuses.GetValueOrDefault(name)?.Wrong != true)
                        Log.Here.Warn($"GPU Assign: {name}{(s.Who != null ? $" ({s.Who})" : "")} is on GPU {s.On!.Index} {s.On.Name}, not {settings.Rules.GetValueOrDefault(name)?.Gpu}: restart it");
                statuses = now;
            }
            var wrong = now.Where(s => s.Value.Wrong).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.Key)).ToList();
            if (wrong.Count == 0 || !settings.Bubble || users == 0) TitleBadges.Set(BadgeId, null);
            else TitleBadges.Set(BadgeId, F("GPU: {0}", string.Join(", ", wrong)), F("On the wrong GPU: restart {0}", string.Join(", ", wrong)),
                TitleBadges.Amber, $"Hardware/{HardwareApplet.GpuAssign}");
            if (changed) Changed?.Invoke();
        }
        catch (Exception ex) { Log.Here.Debug(() => $"GPU Assign: checking: {ex.Message}"); }
        finally { Volatile.Write(ref busy, 0); }
    }

    /// <summary>Each process's video memory on each card (Windows' GPU Process Memory counters).</summary>
    private Dictionary<(int Pid, long Luid), double> Memory()
    {
        var result = new Dictionary<(int, long), double>();
        if (query == null)
        {
            query = new PdhQuery();
            query.Add(MemoryCounter);
        }
        query.Collect();
        foreach (var (instance, bytes) in query.Values(MemoryCounter))
        {
            var m = InstanceName().Match(instance);
            if (!m.Success) continue;
            var k = (int.Parse(m.Groups[1].Value), (Convert.ToInt64(m.Groups[2].Value, 16) << 32) | Convert.ToInt64(m.Groups[3].Value, 16));
            result[k] = result.GetValueOrDefault(k) + bytes;
        }
        return result;
    }

    [GeneratedRegex(@"^pid_(\d+)_luid_(0x[0-9a-f]+)_(0x[0-9a-f]+)_", RegexOptions.IgnoreCase)]
    private static partial Regex InstanceName();

    /// <summary>
    /// The folder a program's updates land in: the one above a numbered folder ("app-1.0.9205") its file is in, or in
    /// a few folders down (Discord's helpers: <c>app-1.0.9268\modules\discord_clips-1\discord_clips\</c>), else its own.
    /// </summary>
    private static string Root(string path, out bool deep)
    {
        string folder = System.IO.Path.GetDirectoryName(path) ?? "";
        var d = new DirectoryInfo(folder);
        for (int up = 0; up < 4 && d?.Parent?.Parent != null; up++, d = d.Parent)
            if (Regex.IsMatch(d.Name, @"\d+\.\d+"))
            {
                deep = true;
                return d.Parent!.FullName;
            }
        deep = false;
        return folder;
    }

    /// <summary>The copies of a program (<paramref name="name"/>) in a folder, and in every folder in it if <paramref name="deep"/>.</summary>
    private static IEnumerable<string> Find(string folder, string name, bool deep)
    {
        try
        {
            return Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, name, new EnumerationOptions { RecurseSubdirectories = deep, IgnoreInaccessible = true, MaxRecursionDepth = 8 }).ToList()
                : [];
        }
        catch { return []; }
    }

    private static IEnumerable<string> Copies(string name, GpuRule rule)
    {
        if (rule.Path.Length == 0) return [];
        string root = Root(rule.Path, out bool deep);
        return Find(root, name, deep);
    }

    /// <summary>
    /// (Since 4.28.2) The folder above the numbered one a program's file is in itself (Discord.exe's, not a helper's),
    /// else null: its helpers are the other programs in the numbered folders below it.
    /// </summary>
    private static string? HelperRoot(GpuRule rule)
    {
        string? folder = System.IO.Path.GetDirectoryName(rule.Path);
        return folder != null && Regex.IsMatch(System.IO.Path.GetFileName(folder), @"\d+\.\d+") && Directory.GetParent(folder) is { Parent: not null } up
            ? up.FullName : null;
    }

    /// <summary>A file one of <paramref name="name"/>'s helpers: a program in a folder below its root, another name, not kept itself.</summary>
    private bool IsHelper(string name, string root, string path) =>
        path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
        && path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(System.IO.Path.GetDirectoryName(path), root, StringComparison.OrdinalIgnoreCase)
        && !System.IO.Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase)
        && !settings.Rules.ContainsKey(System.IO.Path.GetFileName(path));

    /// <summary>A kept program's helpers' files (none for a program not in a numbered folder).</summary>
    private IEnumerable<string> Helpers(string name, GpuRule rule) =>
        rule.Path.Length > 0 && HelperRoot(rule) is { } root ? Find(root, "*.exe", true).Where(f => IsHelper(name, root, f)).ToList() : [];

    /// <summary>A kept program's helpers running (their files checked: in its folder), each with its file's name; their values written.</summary>
    private List<(int Pid, string Name)> HelperPids(RunningPrograms.Snapshot snap, string name, GpuRule rule)
    {
        var found = new List<(int, string)>();
        if (rule.Path.Length == 0 || HelperRoot(rule) is not { } root) return found;
        string[] names;
        lock (watchers) names = helpers.GetValueOrDefault(name)?.ToArray() ?? [];
        foreach (var helper in names)
            foreach (var pid in snap.PidsOf(helper))
                if (PerformanceView.ImagePath(pid) is { } path && IsHelper(name, root, path))
                {
                    Write(path, rule);
                    found.Add((pid, helper));
                }
        return found;
    }

    /// <summary>
    /// Writes the rule for every copy there is, and watches for new ones: a file of its name, or a folder with one in it
    /// (an update unpacked elsewhere and moved into place).
    /// </summary>
    private void Watch(string name, GpuRule rule)
    {
        foreach (var file in Copies(name, rule)) Write(file, rule);
        if (rule.Path.Length == 0) return;
        var found = Helpers(name, rule).ToList();
        foreach (var file in found) Write(file, rule);
        string? helperRoot = HelperRoot(rule);
        lock (watchers) helpers[name] = found.Select(f => System.IO.Path.GetFileName(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        lock (watchers)
        {
            if (watchers.ContainsKey(name)) return;
            try
            {
                string root = Root(rule.Path, out bool deep);
                if (!Directory.Exists(root)) return;
                var w = new FileSystemWatcher(root) { IncludeSubdirectories = deep, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
                void Seen(string path)
                {
                    if (!settings.Rules.TryGetValue(name, out var r)) return;
                    if (System.IO.Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase)) Write(path, r);
                    else if (Directory.Exists(path))
                    {
                        foreach (var file in Find(path, name, true)) Write(file, r);
                        foreach (var file in Find(path, "*.exe", true)) Helper(file, r);
                    }
                    else Helper(path, r);
                }
                // A helper of an update (Discord's gpu_encoder_helper.exe in app-1.0.9269\modules\…)
                void Helper(string path, GpuRule r)
                {
                    if (helperRoot == null || !IsHelper(name, helperRoot, path)) return;
                    Write(path, r);
                    lock (watchers) if (helpers.TryGetValue(name, out var names)) names.Add(System.IO.Path.GetFileName(path));
                }
                w.Created += (_, e) => Seen(e.FullPath);
                w.Renamed += (_, e) => Seen(e.FullPath);
                w.EnableRaisingEvents = true;
                watchers[name] = w;
            }
            catch (Exception ex) { Log.Here.Debug(() => $"GPU Assign: watching for {name}: {ex.Message}"); }
        }
    }

    /// <summary>Sets a program file's card (null takes it out), keeping the value's other settings (HDR and the like).</summary>
    private static void Write(string path, GpuRule? rule)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(Key);
            string old = (key.GetValue(path) as string) ?? "";
            var parts = old.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !p.StartsWith("GpuPreference=", StringComparison.OrdinalIgnoreCase) && !p.StartsWith("SpecificAdapter=", StringComparison.OrdinalIgnoreCase)).ToList();
            if (rule is { Adapter.Length: > 0 }) parts.AddRange([$"SpecificAdapter={rule.Adapter}", $"GpuPreference={Specific}"]);
            else if (rule is { Preference: > 0 }) parts.Add($"GpuPreference={rule.Preference}");
            string value = string.Concat(parts.Select(p => p + ";"));
            if (old == value) return;
            if (value.Length == 0) key.DeleteValue(path, false);
            else key.SetValue(path, value);
            Log.Here.Info($"GPU Assign: {path}: {(value.Length == 0 ? "Windows picks" : value)}");
        }
        catch (Exception ex) { Log.Here.Warn($"GPU Assign: the GPU preference of {path}", ex); }
    }
}
