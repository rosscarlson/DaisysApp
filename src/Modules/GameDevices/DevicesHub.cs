using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DaisysApp.Controllers;
using DaisysApp.Shared.Hotkeys;
using DaisysApp.Shared.Widgets;
using DaisysApp.Shell;

namespace DaisysApp.Applets.GameDevices;

/// <summary>A device on the list: plugged in (<see cref="Info"/>), or in the profile in use but not plugged in.</summary>
internal sealed class Device
{
    public required KnownDevice Known { get; init; }
    public ControllerInfo? Info { get; init; }
    /// <summary>Its joystick number, from 1.</summary>
    public int? Number { get; init; }
    /// <summary>Its place in DirectInput's list, from 1.</summary>
    public int Position { get; init; }
    /// <summary>Programs using the classic joystick API can see it.</summary>
    public bool InJoystickApi { get; init; }

    public string Key => Known.Key;
    public bool Connected => Info != null;
    public string Name => string.IsNullOrWhiteSpace(Known.Name) ? Known.WindowsName : Known.Name;
    public DeviceKind Detected => Info != null ? DeviceKinds.Detect(Info) : DeviceKind.Other;
    public DeviceKind Kind => Known.Kind ?? Detected;
    public int FirstGear => Known.FirstGear ?? DeviceKinds.FirstGear(Kind, Known.WindowsName);
    public bool[] HasAxis => Info?.HasAxis ?? new bool[8];
    /// <summary>The buttons shown: as many as the user said it has, of Windows' count.</summary>
    public int Buttons => Math.Min(Known.ButtonCount ?? int.MaxValue, Info?.Buttons ?? 0);
    public Dictionary<string, int> Roles => DeviceKinds.Assign(Kind, HasAxis, Known.Roles);

    /// <summary>A reading (0 – 1) as the tab's bars show it, the way the picture goes: a reversed control turned over, and
    /// Invert turning it over again. Only what's shown: games get the reading as it is.</summary>
    public double Shown(int axis, double reading)
    {
        bool reversed = Roles.Any(r => r.Value == axis && DeviceKinds.Reversed(Kind, r.Key));
        return reversed != Known.Inverted.Contains(axis) ? 1 - reading : reading;
    }
}

/// <summary>
/// The list of devices, the profiles (known sets of devices and their order), the one in use and what differs from it,
/// and the devices' widgets. The list is Core's one list
/// (<see cref="GameControllers.ListAll"/>), looked at when the app starts, on Refresh and when Windows says a device came
/// or went; the joystick numbers are read with it. <see cref="Ticked"/> comes about 30 times a second while the tab or a
/// widget shows.
/// </summary>
internal sealed class DevicesHub : IDisposable
{
    private const string BadgeId = "GameDevices";

    private readonly DevicesSettings settings;
    private readonly LiveDevices live;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Dictionary<string, (Widget Window, DeviceActivity Body)> activities = new();
    private readonly ControllerState reading = new();
    private List<Device> devices = new();
    private readonly IntPtr window;
    private bool listing, again, lookNext, viewShowing, widgetsRestored, disposed, applying;

    public DevicesHub(DevicesSettings settings, HwndSource window)
    {
        this.settings = settings;
        this.window = window.Handle;
        live = new LiveDevices(window.Handle);
        timer.Tick += (_, _) => Tick();
        GameControllers.Changed += Relisted;
    }

    public DevicesSettings Settings => settings;

    /// <summary>The module's hidden window, which DirectInput reads controllers in the background for.</summary>
    public IntPtr Window => window;
    public IReadOnlyList<Device> Devices => devices;
    public IReadOnlyList<DeviceAlert> Alerts => settings.Alerts;
    public IReadOnlyList<DeviceProfile> Profiles => settings.Profiles;

    /// <summary>The list or the alerts changed.</summary>
    public event Action? Changed;

    public event Action? Ticked;

    public void Start()
    {
        ShowBadge();
        _ = Relist(false);
    }

    /// <summary>The tab shows (read while it does), or stopped showing.</summary>
    public void ViewShowing(bool on)
    {
        viewShowing = on;
        Reading();
        if (on) _ = Relist(false);
    }

    private void Reading()
    {
        bool on = (viewShowing || activities.Count > 0) && !applying;
        live.Running = on;
        if (on) timer.Start();
        else timer.Stop();
    }

    private void Tick()
    {
        foreach (var (key, w) in activities)
            w.Body.Show(devices.FirstOrDefault(d => d.Key == key), this);
        Ticked?.Invoke();
    }

    /// <summary>Its last reading into <paramref name="into"/>; false if there's none.</summary>
    public bool Read(Device d, ControllerState into) => d.Info != null && live.Get(d.Info.Instance, into);

    public bool Active(Device d) => d.Info != null && live.Active(d.Info.Instance);

    // ---------------------------------------------------------------- the list

    private void Relisted() => Application.Current?.Dispatcher.BeginInvoke(() => _ = Relist(true));

    /// <summary>Reads the list and the numbers (in the background: DirectInput opens each device to ask) and compares them
    /// with what's normal. <paramref name="lookAgain"/>: a device came or went, so the joystick API is told to look again.</summary>
    private async Task Relist(bool lookAgain)
    {
        if (applying) return;
        if (listing) { again = true; lookNext |= lookAgain; return; }
        listing = true;
        try
        {
            var (list, slots) = await Task.Run(() => ReadList(lookAgain));
            if (disposed) return;
            Apply(list, slots);
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"Couldn't list the devices: {ex.Message}"); }
        finally { listing = false; }
        if (again)
        {
            again = false;
            bool look = lookNext;
            lookNext = false;
            await Relist(look);
        }
    }

    private static (List<ControllerInfo> List, (int Vid, int Pid)?[] Slots) ReadList(bool lookAgain)
    {
        var l = GameControllers.ListAll();
        if (FakeDevices.On) l.InsertRange(0, FakeDevices.List());
        return (l, JoystickSlots(lookAgain));
    }

    /// <summary>The classic joystick API's 16 numbers: the VID and PID on each (null: empty).</summary>
    private static (int Vid, int Pid)?[] JoystickSlots(bool lookAgain)
    {
        var slots = new (int, int)?[16];
        lock (ControllerButtons.JoystickApi)
        {
            if (lookAgain) DaisysApp.Shared.Hotkeys.Joystick.ConfigChanged();
            for (int i = 0; i < 16; i++)
                if (joyGetDevCapsW(i, out var caps, Marshal.SizeOf<JOYCAPSW>()) == 0) slots[i] = (caps.wMid, caps.wPid);
        }
        return slots;
    }

    /// <summary>
    /// Each device's joystick number: the one DirectInput gives it (<see cref="ControllerInfo.JoystickId"/>) if the
    /// joystick API has that device there, else one the joystick API has it on (two alike: in order). A device it hasn't
    /// (it can leave some out) keeps DirectInput's number, unless that's taken, and <c>InApi</c> false.
    /// </summary>
    internal static (int? Number, bool InApi)[] Numbers(IReadOnlyList<ControllerInfo> list, IReadOnlyList<(int Vid, int Pid)?> slots)
    {
        var result = new (int? Number, bool InApi)[list.Count];
        var used = new HashSet<int>();
        for (int i = 0; i < list.Count; i++)
        {
            int id = list[i].JoystickId;
            if (id < 0 || id >= slots.Count || slots[id] != (list[i].Vid, list[i].Pid) || !used.Add(id)) continue;
            result[i] = (id + 1, true);
        }
        for (int i = 0; i < list.Count; i++)
        {
            if (result[i].Number != null) continue;
            int free = Enumerable.Range(0, slots.Count).Where(s => !used.Contains(s) && slots[s] == (list[i].Vid, list[i].Pid)).DefaultIfEmpty(-1).First();
            if (free < 0) continue;
            used.Add(free);
            result[i] = (free + 1, true);
        }
        for (int i = 0; i < list.Count; i++)
        {
            int id = list[i].JoystickId;
            if (result[i].Number == null && id >= 0 && used.Add(id)) result[i] = (id + 1, false);
        }
        return result;
    }

    private void Apply(List<ControllerInfo> list, (int Vid, int Pid)?[] slots)
    {
        var numbers = Numbers(list, slots);
        var here = list.Select(c => c.Instance.ToString()).ToHashSet();
        var now = new List<Device>();
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            now.Add(new Device
            {
                Known = KnownFor(c, here), Info = c, Number = numbers[i].Number, Position = i + 1, InJoystickApi = numbers[i].InApi,
            });
        }
        if (!settings.NormalSet && now.Count > 0)
        {
            settings.NormalSet = true;
            settings.Profiles.Add(new DeviceProfile { Name = "Default", Slots = now.Select(Slot).ToList() });
            settings.Profile = "Default";
            Logging.Log.Here.Info("Profile Default: " + Order(now));
        }
        devices = now;
        live.Follow(list);
        Compare();
        settings.Save();
        RestoreWidgets();
        ShowBadge();
        Changed?.Invoke();
    }

    /// <summary>The devices plugged in, and the ones in the profile in use that aren't (greyed), in number order.</summary>
    private void WithMissing()
    {
        var now = devices.Where(d => d.Connected).ToList();
        foreach (var s in settings.Active?.Slots ?? new())
        {
            if (now.Any(d => d.Key == s.Key)) continue;
            if (settings.Known.FirstOrDefault(k => k.Key == s.Key) is { } k)
                now.Add(new Device { Known = k, Number = s.Number, Position = s.Position });
        }
        devices = now.OrderBy(d => d.Number ?? int.MaxValue).ThenBy(d => d.Position).ToList();
    }

    private static NormalSlot Slot(Device d) => new() { Key = d.Key, Number = d.Number, Position = d.Position };

    private static string Order(IEnumerable<Device> list) =>
        string.Join(", ", list.Select(d => $"{d.Number?.ToString() ?? "-"}: {d.Name} ({d.Known.Vid:X4}:{d.Known.Pid:X4})"));

    /// <summary>
    /// What's kept for this device. A device with a new instance and the VID and PID of one not plugged in is that one,
    /// moved to another port (Windows makes a new instance then), so it keeps its name, type and place.
    /// </summary>
    private KnownDevice KnownFor(ControllerInfo c, HashSet<string> here)
    {
        string key = c.Instance.ToString();
        var k = settings.Known.FirstOrDefault(x => x.Key == key);
        if (k == null && (k = settings.Known.FirstOrDefault(x => x.Vid == c.Vid && x.Pid == c.Pid && !here.Contains(x.Key))) != null)
        {
            Logging.Log.Here.Info($"{c.Name}: a new instance, {k.Key} → {key} (another port)");
            foreach (var s in settings.Profiles.SelectMany(p => p.Slots).Where(s => s.Key == k.Key)) s.Key = key;
            foreach (var a in settings.Alerts.Where(a => a.Key == k.Key)) a.Key = key;
            if (settings.Expanded.Remove(k.Key)) settings.Expanded.Add(key);
            if (settings.Selected == k.Key) settings.Selected = key;
            if (activities.Remove(k.Key, out var moved)) activities[key] = moved;
            k.Key = key;
        }
        if (k == null)
        {
            k = new KnownDevice { Key = key, Vid = c.Vid, Pid = c.Pid };
            settings.Known.Add(k);
        }
        k.WindowsName = c.Name;
        return k;
    }

    /// <summary>
    /// What's plugged in is compared with the profiles: matching one, that's the profile in use and the alerts go (a state
    /// that's known). Matching none, alerts for what differs from the profile in use, kept (the Alerts list is saved) until
    /// a profile matches or one is saved: an order change stays even if the order goes back to one no profile has. A
    /// device missing or new isn't a change of order, so those go when it's over.
    /// </summary>
    private void Compare()
    {
        var connected = devices.Where(d => d.Connected).ToList();
        // 4.2.4: "position:" alerts came from places counted with devices that weren't there; "order:" ones replace them.
        settings.Alerts.RemoveAll(a => a.Id.StartsWith("position:") || !Alerting(a.Key));
        if (connected.Count > 0 && Matching(connected) is { } match)
        {
            if (match != settings.Active)
            {
                Logging.Log.Here.Info($"Profile {match.Name}: {Order(connected)}");
                settings.Profile = match.Name;
            }
            settings.Alerts.Clear();
            WithMissing();
            return;
        }
        WithMissing();
        var want = Differences(settings.Active, connected);
        settings.Alerts.RemoveAll(a => !a.Order && want.All(w => w.Id != a.Id));
        var fresh = want.Where(w => settings.Alerts.All(a => a.Id != w.Id)).ToList();
        foreach (var a in fresh)
        {
            a.When = DateTime.Now;
            settings.Alerts.Add(a);
            Logging.Log.Here.Warn(a.Text);
        }
        if (fresh.Count == 0) return;
        Logging.Log.Here.Info("Order now: " + Order(connected));
        Notifications.Show(T("Devices"), fresh.Any(a => a.Order) ? T("The order of your game controllers changed") : fresh[0].Text);
    }

    /// <summary>The profile what's plugged in matches (the one in use first), or null.</summary>
    private DeviceProfile? Matching(List<Device> connected) =>
        settings.Profiles.OrderBy(p => p == settings.Active ? 0 : 1).FirstOrDefault(p => Differences(p, connected).Count == 0);

    /// <summary>
    /// What differs from a profile (none: no devices in it). A device with Alert on Change off has no alerts of its own,
    /// and isn't counted in the others' order.
    /// </summary>
    /// <remarks>
    /// DirectInput's order is compared among the devices both have, so one unplugged or plugged in doesn't move the
    /// ones after it (4.2.4: an Xbox pad coming and going moved every device listed after it). Numbers are compared as
    /// they are: one changing because another came or went is a change a game sees.
    /// </remarks>
    private List<DeviceAlert> Differences(DeviceProfile? profile, List<Device> connected)
    {
        var slots = profile?.Slots ?? new List<NormalSlot>();
        var want = new List<DeviceAlert>();
        var both = slots.Where(s => Alerting(s.Key) && connected.Any(d => d.Key == s.Key)).ToList();
        var wasRank = both.OrderBy(s => s.Position).Select((s, i) => (s.Key, i)).ToDictionary(x => x.Key, x => x.i + 1);
        var nowRank = both.Select(s => connected.First(d => d.Key == s.Key)).OrderBy(d => d.Position).Select((d, i) => (d.Key, i))
            .ToDictionary(x => x.Key, x => x.i + 1);
        foreach (var s in slots.Where(s => Alerting(s.Key)))
        {
            var d = connected.FirstOrDefault(x => x.Key == s.Key);
            if (d == null)
            {
                if (settings.Known.FirstOrDefault(k => k.Key == s.Key) is not { } k) continue;
                string missing = new Device { Known = k }.Name;
                want.Add(new DeviceAlert { Id = $"missing:{s.Key}", Key = s.Key, Text = s.Number != null ? F("{0} is missing (it's number {1})", missing, s.Number) : F("{0} is missing", missing) });
            }
            else if (d.Number != s.Number)
                want.Add(new DeviceAlert { Id = $"number:{s.Key}:{s.Number}:{d.Number}", Key = s.Key, Order = true, Text = F("{0}: number {1} → {2}", d.Name, Show(s.Number), Show(d.Number)) });
            else if (wasRank[s.Key] != nowRank[s.Key])
                want.Add(new DeviceAlert { Id = $"order:{s.Key}:{s.Position}:{d.Position}", Key = s.Key, Order = true, Text = F("{0}: DirectInput order {1} → {2}", d.Name, s.Position, d.Position) });
        }
        foreach (var d in connected.Where(d => d.Known.Alert && slots.All(s => s.Key != d.Key)))
            want.Add(new DeviceAlert { Id = $"new:{d.Key}", Key = d.Key, Text = F("New: {0} (number {1})", d.Name, Show(d.Number)) });
        return want;
    }

    /// <summary>The device's Alert on Change is on (one not known: on).</summary>
    private bool Alerting(string key) => settings.Known.FirstOrDefault(k => k.Key == key)?.Alert ?? true;

    /// <summary>Alert on Change switched on or off: its alerts go, or it's compared again.</summary>
    public void SetAlert(Device d, bool on)
    {
        d.Known.Alert = on;
        Logging.Log.Here.Info($"{d.Name}: Alert on Change {(on ? "on" : "off")}");
        Compare();
        settings.Save();
        ShowBadge();
        Changed?.Invoke();
    }

    public static string Show(int? number) => number?.ToString() ?? "–";

    /// <summary>A device's name by its key, plugged in or not.</summary>
    public string NameOf(string key) =>
        settings.Known.FirstOrDefault(k => k.Key == key) is { } k ? new Device { Known = k }.Name : key;

    /// <summary>A name for a new profile: Profile 2, 3… (the first one free).</summary>
    public string NextName() =>
        Enumerable.Range(settings.Profiles.Count + 1, 100).Select(n => F("Profile {0}", n))
            .First(n => settings.Profiles.All(p => !p.Name.Equals(n, StringComparison.OrdinalIgnoreCase)));

    /// <summary>What's plugged in now, in this order, saved as this profile (one with its name is replaced) and the one in
    /// use: the alerts go.</summary>
    public void SaveProfile(string name)
    {
        name = string.IsNullOrWhiteSpace(name) ? NextName() : name.Trim();
        var connected = devices.Where(d => d.Connected).ToList();
        var p = settings.Profiles.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (p == null) settings.Profiles.Add(p = new DeviceProfile { Name = name });
        p.Slots = connected.Select(Slot).ToList();
        settings.Profile = p.Name;
        settings.NormalSet = true;
        settings.Alerts.Clear();
        Logging.Log.Here.Info($"Profile {p.Name} saved: {Order(connected)}");
        settings.Save();
        WithMissing();
        ShowBadge();
        Changed?.Invoke();
    }

    /// <summary>A profile renamed (not to nothing, nor to another's name: false).</summary>
    public bool RenameProfile(DeviceProfile p, string name)
    {
        name = name.Trim();
        if (name.Length == 0 || settings.Profiles.Any(x => x != p && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) return false;
        if (name == p.Name) return true;
        Logging.Log.Here.Info($"Profile {p.Name} renamed {name}");
        if (settings.Profile == p.Name) settings.Profile = name;
        p.Name = name;
        settings.Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>A profile deleted; if it was the one in use, what's plugged in is compared with the rest.</summary>
    public void DeleteProfile(DeviceProfile p)
    {
        settings.Profiles.Remove(p);
        Logging.Log.Here.Info($"Profile {p.Name} deleted");
        if (settings.Profile == p.Name) settings.Profile = settings.Profiles.FirstOrDefault()?.Name;
        Compare();
        settings.Save();
        ShowBadge();
        Changed?.Invoke();
    }

    /// <summary>The title bar's bubble while there's an alert: red for an order change.</summary>
    private void ShowBadge()
    {
        bool order = settings.Alerts.Any(a => a.Order);
        TitleBadges.Set(BadgeId, settings.Alerts.Count == 0 ? null : order ? T("Devices: order changed") : T("Devices: check"),
            string.Join("\n", settings.Alerts.Select(a => a.Text)), order ? TitleBadges.Red : TitleBadges.Amber);
    }

    // ---------------------------------------------------------------- the order

    /// <summary>
    /// Gives devices these numbers (by key; the rest keep theirs): DirectInput is asked, then, if the numbers didn't change,
    /// the devices that have to move are switched off and on in order, as administrator. Worked and matching no profile,
    /// it's the new order of the profile in use if that has the same devices (else the alert stays, to save one).
    /// Returns what went wrong, or null.
    /// </summary>
    /// <paramref name="force"/>: the programs that keep a device from being switched off are closed, and named in what's
    /// returned with the problem.
    public async Task<(string? Problem, List<string> Closed)> ApplyOrder(IReadOnlyDictionary<string, int> numbers, bool force)
    {
        var wanted = devices.Where(d => d.Info != null && d.Number != null)
            .Select(d => new JoyOrder.Move(d.Info!.Instance, JoyOrder.InstanceId(d.Info.Path), (numbers.TryGetValue(d.Key, out int n) ? n : d.Number!.Value) - 1)).ToList();
        Logging.Log.Here.Info("Changing the order: " + string.Join(", ", numbers.Select(p => $"{p.Key} → {p.Value}")));
        while (listing) await Task.Delay(50);
        applying = true;
        string? problem = null;
        var closed = new List<string>();
        try
        {
            if (FakeDevices.On) foreach (var m in wanted) FakeDevices.Move(m.Instance, m.Id);
            else
            {
                await Task.Run(() => { lock (GameControllers.Gate) JoyOrder.Assign(wanted, window); });
                var left = await NotThere(wanted);
                if (left.Count > 0)
                {
                    Reading();
                    string report = Path.Combine(Path.GetTempPath(), $"DaisysApp-Reorder-{Environment.ProcessId}.txt");
                    File.Delete(report);
                    string Name(JoyOrder.Move m) => devices.FirstOrDefault(d => d.Info?.Instance == m.Instance)?.Name ?? m.Path;
                    var args = new[] { report, force ? "force" : "ask" }.Concat(left.Select(m => $"{m.Instance}|{m.Path}|{m.Id}|{Name(m)}"));
                    int? code;
                    using (GameControllers.LetGo())
                    {
                        await Task.Delay(1000);   // (every module's readers let go of the devices)
                        code = await ModuleTasks.RunAsync<ReorderTask>(args, elevated: true);
                    }
                    var said = File.Exists(report) ? File.ReadAllLines(report) : Array.Empty<string>();
                    foreach (var line in said) Logging.Log.Here.Info("Reorder: " + line);
                    closed.AddRange(said.Where(l => l.StartsWith("Closed: ")).Select(l => l["Closed: ".Length..].Trim()));
                    string? refused = said.FirstOrDefault(l => l.Contains(": refused") || l.Contains(": not found"))?.Split(": ")[0];
                    string? by = said.Select(Vetoer).FirstOrDefault(v => v != null);
                    problem = code switch
                    {
                        null => T("Moving them needs administrator rights"),
                        ReorderTask.Refused when refused != null && by != null => F("Windows wouldn't switch {0} off: {1} has it open", refused, by),
                        ReorderTask.Refused when refused != null => F("Windows wouldn't switch {0} off", refused),
                        ReorderTask.Refused => T("Windows wouldn't release a device: close what's using it"),
                        ReorderTask.Done => null,
                        _ => F("Couldn't move them ({0})", code),
                    };
                }
            }
            if (problem == null && (await NotThere(wanted)).Count is > 0 and var kept) problem = F("Windows left {0} where they were", kept);
        }
        catch (Exception ex) { problem = ex.Message; }
        finally
        {
            applying = false;
            Reading();
        }
        await Relist(true);
        if (problem != null) Logging.Log.Here.Warn("The order: " + problem);
        else if (settings.Alerts.Count > 0 && settings.Active is { } active && SameDevices(active)) SaveProfile(active.Name);
        return (problem, closed);
    }

    /// <summary>The program in a "Vetoed:" line of the task's report (Kernel-PnP's "The application X with process id N
    /// stopped the removal…").</summary>
    private static string? Vetoer(string line)
    {
        if (!line.StartsWith("Vetoed:")) return null;
        var m = System.Text.RegularExpressions.Regex.Match(line, @"application (.+?) with process id (\d+)");
        return m.Success ? $"{Path.GetFileName(m.Groups[1].Value.Trim())} ({m.Groups[2].Value})" : null;
    }

    /// <summary>The profile has the devices plugged in that alert, no more and no fewer.</summary>
    private bool SameDevices(DeviceProfile p) =>
        p.Slots.Where(s => Alerting(s.Key)).Select(s => s.Key).ToHashSet()
            .SetEquals(devices.Where(d => d.Connected && d.Known.Alert).Select(d => d.Key));

    /// <summary>The devices not on the number asked for, as Windows has it now.</summary>
    private async Task<List<JoyOrder.Move>> NotThere(List<JoyOrder.Move> wanted)
    {
        await Task.Delay(500);
        await GameControllers.RefreshAsync();
        var (list, slots) = await Task.Run(() => ReadList(true));
        var numbers = Numbers(list, slots);
        return wanted.Where(m => list.FindIndex(c => c.Instance == m.Instance) is var i && (i < 0 || numbers[i].Number != m.Id + 1)).ToList();
    }

    // ---------------------------------------------------------------- what the user sets

    public void Saved(Device d)
    {
        settings.Save();
        if (activities.TryGetValue(d.Key, out var a)) a.Window.Title = d.Name;
    }

    public void Rename(Device d, string name)
    {
        d.Known.Name = string.IsNullOrWhiteSpace(name) || name.Trim() == d.Known.WindowsName ? null : name.Trim();
        Saved(d);
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- widgets

    /// <summary>Device Widget: made and shown to be placed (one made already: its edit strip).</summary>
    public void MakeActivity(Device d)
    {
        if (!activities.TryGetValue(d.Key, out var w))
        {
            (d.Known.Activity ??= new DeviceWidgetPlace()).Show = true;
            settings.Save();
            w = OpenActivity(d);
            Reading();
        }
        w.Window.BeginEdit();
    }

    private (Widget Window, DeviceActivity Body) OpenActivity(Device d)
    {
        string key = d.Key;
        var body = new DeviceActivity();
        var window = new Widget(d.Known.Activity!, settings.Save, () => DeleteActivity(key), firstSize: new Size(480, 140)) { Body = body, Title = d.Name };
        var made = (window, body);
        activities[key] = made;
        window.Show();
        return made;
    }

    private void DeleteActivity(string key)
    {
        if (!activities.Remove(key, out var w)) return;
        if (settings.Known.FirstOrDefault(k => k.Key == key) is { Activity: { } place }) place.Show = false;
        w.Window.Close();
        settings.Save();
        Reading();
    }

    /// <summary>The widgets left open when the app last closed, the first time the devices are known.</summary>
    private void RestoreWidgets()
    {
        if (widgetsRestored) return;
        widgetsRestored = true;
        foreach (var d in devices.Where(d => d.Known.Activity?.Show == true)) OpenActivity(d);
        Reading();
    }

    public void Dispose()
    {
        disposed = true;
        GameControllers.Changed -= Relisted;
        timer.Stop();
        foreach (var (_, w) in activities) w.Window.Close();
        activities.Clear();
        live.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct JOYCAPSW
    {
        public ushort wMid, wPid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
        public uint wXmin, wXmax, wYmin, wYmax, wZmin, wZmax, wNumButtons, wPeriodMin, wPeriodMax, wRmin, wRmax, wUmin, wUmax, wVmin, wVmax, wCaps, wMaxAxes, wNumAxes, wMaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szRegKey;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szOEMVxD;
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern int joyGetDevCapsW(nint id, out JOYCAPSW caps, int size);
}
