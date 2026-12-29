using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DaisysApp.Controllers;
using DaisysApp.Shared.Hotkeys;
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
/// and their inputs on Core's Status overlay. The list is Core's one list
/// (<see cref="GameControllers.ListAll"/>), looked at when the app starts, on Refresh and when Windows says a device came
/// or went; the joystick numbers are read with it. <see cref="Ticked"/> comes about 30 times a second while the tab shows
/// or the inputs go to the Status overlay.
/// </summary>
internal sealed class DevicesHub : IDisposable
{
    private const string BadgeId = "GameDevices";

    private readonly DevicesSettings settings;
    private readonly LiveDevices live;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    /// <summary>Each device's drawing on the Status overlay, while its inputs go there.</summary>
    private readonly Dictionary<string, DeviceActivity> onStatus = new();
    private readonly ControllerState reading = new();
    private List<Device> devices = new();
    private readonly IntPtr window;
    private bool listing, again, lookNext, viewShowing, disposed, applying;

    public DevicesHub(DevicesSettings settings, HwndSource window)
    {
        this.settings = settings;
        this.window = window.Handle;
        live = new LiveDevices(window.Handle);
        timer.Tick += (_, _) => Tick();
        GameControllers.Changed += Relisted;
        StatusOverlay.MadeChanged += Reading;
        // (4.31.1a: the Device Widgets became the Status overlay's; one that was open turns it on)
        if (settings.Known.Any(k => k.Activity != null))
        {
            if (settings.Known.Any(k => k.Activity?.Show == true)) settings.InputsOnStatus = true;
            foreach (var k in settings.Known) k.Activity = null;
            settings.Save();
        }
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
        Reading();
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
        bool on = (viewShowing || settings.InputsOnStatus && StatusOverlay.Made) && !applying;
        live.Running = on;
        if (on) timer.Start();
        else timer.Stop();
    }

    private void Tick()
    {
        if (settings.InputsOnStatus && StatusOverlay.Made) ToStatus();
        Ticked?.Invoke();
    }

    /// <summary>Whether every device's inputs show on the Status overlay (the green button by Refresh).</summary>
    public bool InputsOnStatus => settings.InputsOnStatus;

    public void SetInputsOnStatus(bool on)
    {
        settings.InputsOnStatus = on;
        settings.Save();
        if (!on) onStatus.Clear();
        // (none yet: made, to be placed)
        if (on && !StatusOverlay.Made) StatusOverlay.MakeWidget();
        Reading();
        Logging.Log.Here.Info($"Inputs on the Status overlay: {(on ? "on" : "off")}");
    }

    /// <summary>A device whose input changed: its name, the axis or button, and its drawing (the Device Widget's
    /// until 4.31.1a), on the Status overlay.</summary>
    private void ToStatus()
    {
        foreach (var key in onStatus.Keys.Where(k => !devices.Any(d => d.Key == k && d.Connected)).ToList()) onStatus.Remove(key);
        foreach (var d in devices.Where(d => d.Connected))
        {
            if (!onStatus.TryGetValue(d.Key, out var a)) onStatus[d.Key] = a = new DeviceActivity { OnStatus = true };
            a.Show(d, this);
            if (a.Change is { } change) StatusOverlay.Show(StatusOverlay.Glyphs.Controller, d.Name, null, null, change, a);
        }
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
        if (FakeDevices.Only) return (FakeDevices.List(), new (int, int)?[16]);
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
        mixed = Mixed(list);
        KeepPlaces();
        live.Follow(list);
        Compare();
        settings.Save();
        ShowBadge();
        Changed?.Invoke();
    }

    /// <summary>The devices (by key) whose parts Windows has out of their own order, so games know the wrong part by the
    /// id they saved. Force puts them right, saving a profile accepts them (<see cref="KnownDevice.Parts"/>).</summary>
    private HashSet<string> mixed = new();

    public bool IsMixed(string key) => mixed.Contains(key);

    /// <summary>The order accepted for the parts of the devices that have one, by path.</summary>
    private Dictionary<string, string> KeptParts(IEnumerable<ControllerInfo> list)
    {
        var kept = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in list)
            if (c.Path.Length > 0 && settings.Known.FirstOrDefault(k => k.Key == c.Instance.ToString())?.Parts is { } parts) kept[JoyOrder.InstanceId(c.Path)] = parts;
        return kept;
    }

    /// <summary>The parts of what's plugged in are fine in the order Windows has them now.</summary>
    private void AcceptParts()
    {
        if (mixed.Count == 0) return;
        var hid = FakeDevices.On ? new() : ReorderTask.HidList();
        foreach (var d in devices.Where(d => d.Info != null && mixed.Contains(d.Key)))
        {
            d.Known.Parts = FakeDevices.On ? "2 1" : OrderPlan.Parts(JoyOrder.InstanceId(d.Info!.Path), hid);
            Logging.Log.Here.Info($"{d.Name}: its parts accepted as they are ({d.Known.Parts ?? "their own order"})");
        }
        mixed = new();
    }

    private HashSet<string> Mixed(List<ControllerInfo> list)
    {
        if (FakeDevices.On) return FakeDevices.Mixed.Where(key => settings.Known.All(k => k.Key != key || k.Parts == null)).ToHashSet();
        try
        {
            var wrong = OrderPlan.Mixed(list.Where(c => c.Path.Length > 0).Select(c => JoyOrder.InstanceId(c.Path)), ReorderTask.HidList(), KeptParts(list));
            return list.Where(c => wrong.Contains(JoyOrder.InstanceId(c.Path))).Select(c => c.Instance.ToString()).ToHashSet();
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn("The devices' parts: " + ex.Message);
            return new();
        }
    }

    /// <summary>A profile's devices of one VID and PID in the order DirectInput always has them (<see cref="JoyOrder.Places"/>),
    /// in the places they have between them: one saved while a wheel's parts were mixed up could never be made.</summary>
    private void KeepPlaces()
    {
        foreach (var p in settings.Profiles)
            foreach (var g in p.Slots.Select(s => (Slot: s, Known: settings.Known.FirstOrDefault(k => k.Key == s.Key))).Where(x => x.Known != null)
                         .GroupBy(x => (x.Known!.Vid, x.Known.Pid)).Where(g => g.Count() > 1))
            {
                var places = JoyOrder.Places(g.Key.Vid, g.Key.Pid);
                var slots = g.Select(x => x.Slot).ToList();
                if (slots.Any(s => !Guid.TryParse(s.Key, out var id) || !places.ContainsKey(id))) continue;
                foreach (var (slot, position) in slots.OrderBy(s => places[Guid.Parse(s.Key)]).Zip(slots.Select(s => s.Position).Order().ToList()).ToList()) slot.Position = position;
            }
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
    /// What's plugged in is compared with the profiles: matching one, that's the profile in use and the alerts go. Matching
    /// none, it's compared with the one it's closest to (<see cref="Closest"/>), and the alerts are what differs from that
    /// now (until 4.34.0f from the last one matched, and an order change stayed listed for ever; the log has them all).
    /// </summary>
    private void Compare()
    {
        var connected = devices.Where(d => d.Connected).ToList();
        if (connected.Count > 0 && (Matching(connected) ?? Closest(connected)) is { } p && p != settings.Active)
        {
            Logging.Log.Here.Info($"Profile {p.Name}: {Order(connected)}");
            settings.Profile = p.Name;
        }
        WithMissing();
        var want = Differences(settings.Active, connected);
        var fresh = want.Where(w => settings.Alerts.All(a => a.Id != w.Id)).ToList();
        foreach (var w in want) w.When = settings.Alerts.FirstOrDefault(a => a.Id == w.Id)?.When ?? DateTime.Now;
        settings.Alerts = want;
        foreach (var a in fresh) Logging.Log.Here.Warn($"{settings.Profile}: {a.Text}");
        if (fresh.Count == 0 || applying) return;
        Logging.Log.Here.Info("Order now: " + Order(connected));
        Notifications.Show(T("Devices"), fresh.Any(a => a.Order) ? T("The order of your game controllers changed") : fresh[0].Text);
    }

    /// <summary>The profile what's plugged in is meant to be: the one with the most nearly the same devices (then the one in
    /// use, then the least out of order).</summary>
    private DeviceProfile? Closest(List<Device> connected)
    {
        return settings.Profiles.Select(p => (Profile: p, Alerts: Differences(p, connected)))
            .OrderBy(x => x.Alerts.Count(a => !a.Order)).ThenBy(x => x.Profile == settings.Active ? 0 : 1).ThenBy(x => x.Alerts.Count)
            .FirstOrDefault().Profile;
    }

    private (DeviceProfile Profile, string Devices)? picked;

    /// <summary>The profile the card on top shows: the one picked there, while the same devices are plugged in, else the one
    /// in use. Only looked at: the alerts are always the one in use's.</summary>
    public DeviceProfile? Viewed =>
        picked is { } p && settings.Profiles.Contains(p.Profile) && p.Devices == Set(devices.Where(d => d.Connected)) ? p.Profile : settings.Active;

    public void View(DeviceProfile p)
    {
        picked = (p, Set(devices.Where(d => d.Connected)));
        Changed?.Invoke();
    }

    /// <summary>The names of a profile's devices that aren't plugged in: with any, its order can't be made (its numbers
    /// would have gaps).</summary>
    public List<string> Missing(DeviceProfile p) =>
        p.Slots.Where(s => Alerting(s.Key) && !devices.Any(d => d.Connected && d.Key == s.Key)).OrderBy(s => s.Number ?? int.MaxValue).Select(s => NameOf(s.Key)).ToList();

    private static string Set(IEnumerable<Device> connected) => string.Join(" ", connected.Select(d => d.Key).Order());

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
        // (only the ones that moved, not every one they moved past)
        var moved = OrderPlan.Moved(both.OrderBy(s => s.Position).Select(s => s.Key).ToList(),
            both.Select(s => connected.First(d => d.Key == s.Key)).OrderBy(d => d.Position).Select(d => d.Key).ToList());
        foreach (var s in slots.Where(s => Alerting(s.Key)))
        {
            var d = connected.FirstOrDefault(x => x.Key == s.Key);
            if (d == null)
            {
                if (settings.Known.FirstOrDefault(k => k.Key == s.Key) is not { } k) continue;
                string missing = new Device { Known = k }.Name;
                want.Add(new DeviceAlert { Id = $"missing:{s.Key}", Key = s.Key, Text = s.Number != null ? F("{0} is missing (it's number {1})", missing, s.Number) : F("{0} is missing", missing) });
                continue;
            }
            if (d.Number != s.Number)
                want.Add(new DeviceAlert { Id = $"number:{s.Key}:{s.Number}:{d.Number}", Key = s.Key, Order = true, Text = F("{0}: number {1} → {2}", d.Name, Show(s.Number), Show(d.Number)) });
            if (mixed.Contains(s.Key))
                want.Add(new DeviceAlert { Id = $"mixed:{s.Key}", Key = s.Key, Order = true, Text = F("{0}: its parts are mixed up", d.Name) });
            if (moved.Contains(s.Key))
                want.Add(new DeviceAlert { Id = $"order:{s.Key}", Key = s.Key, Order = true, Text = F("{0}: DirectInput order {1} → {2}", d.Name, s.Position, d.Position) });
        }
        foreach (var d in connected.Where(d => d.Known.Alert && slots.All(s => s.Key != d.Key)))
            want.Add(new DeviceAlert { Id = $"new:{d.Key}", Key = d.Key, Text = F("New: {0} (number {1})", d.Name, Show(d.Number)) });
        return want;
    }

    /// <summary>A device on one side of a picture of what changed: its number there, whether that's wrong, and whether it's
    /// only on this side.</summary>
    internal sealed record Row(string Key, string Name, int? Number, bool Wrong, bool Other);

    /// <summary>What's plugged in now beside a profile, in one of Windows' two numberings.</summary>
    internal sealed record Sides(List<Row> Now, List<Row> Profile)
    {
        public bool Same => Now.All(r => !r.Wrong);
    }

    /// <summary>Both numberings, each side sorted by its own: the joystick numbers, and the places in DirectInput's order,
    /// counted 1, 2, 3… among the devices shown.</summary>
    public (Sides Numbers, Sides Order) Against(DeviceProfile p)
    {
        var differs = Differences(p, devices.Where(d => d.Connected).ToList()).Select(a => a.Id.StartsWith("number:") ? "number:" + a.Key : a.Id).ToHashSet();
        var slots = p.Slots.Where(s => Alerting(s.Key)).OrderBy(s => s.Position).ToList();
        var here = devices.Where(d => d.Connected && d.Known.Alert).OrderBy(d => d.Position).ToList();
        Row Now(Device d, int? n, string what) => new(d.Key, d.Name, n, differs.Contains(what + d.Key), slots.All(s => s.Key != d.Key));
        Row Then(NormalSlot s, int? n, string what) => new(s.Key, NameOf(s.Key), n, differs.Contains(what + s.Key), here.All(d => d.Key != s.Key));
        return (new(here.OrderBy(d => d.Number ?? int.MaxValue).Select(d => Now(d, d.Number, "number:")).ToList(),
                slots.OrderBy(s => s.Number ?? int.MaxValue).Select(s => Then(s, s.Number, "number:")).ToList()),
            new(here.Select((d, i) => Now(d, i + 1, "order:")).ToList(), slots.Select((s, i) => Then(s, i + 1, "order:")).ToList()));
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
    /// use: the alerts go. <paramref name="parts"/>: a wheel's parts that are mixed up are accepted too.</summary>
    public void SaveProfile(string name, bool parts = true)
    {
        if (parts) AcceptParts();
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

    /// <summary>The programs closed because they had a device open, until they're started again or dismissed.</summary>
    public IReadOnlyList<ClosedProgram> Closed => closedPrograms;
    private readonly List<ClosedProgram> closedPrograms = new();

    /// <summary>Starts these again, each as it was. What went wrong, or null.</summary>
    public async Task<string?> StartAgain(IReadOnlyList<ClosedProgram> programs)
    {
        var problems = new List<string>();
        foreach (var p in programs.Where(p => p.CanStart))
        {
            if (await Task.Run(p.Start) is { } problem) problems.Add(problem);
            else closedPrograms.Remove(p);
        }
        // (ones that can't be started from here were only there to be named)
        if (!closedPrograms.Any(p => p.CanStart)) closedPrograms.Clear();
        Changed?.Invoke();
        return problems.Count > 0 ? string.Join("\n", problems) : null;
    }

    public void ForgetClosed()
    {
        closedPrograms.Clear();
        Changed?.Invoke();
    }

    /// <summary>
    /// Puts what's plugged in back as the profile has it: DirectInput's order, then the numbers. Devices it has that aren't
    /// plugged in are left out, and ones it hasn't only make room. Returns what went wrong, or null; the programs closed
    /// are in <see cref="Closed"/>.
    /// </summary>
    public async Task<string?> Restore(DeviceProfile p, bool force)
    {
        var connected = devices.Where(d => d.Connected).ToList();
        picked = (p, Set(connected));
        settings.Profile = p.Name;
        var slots = p.Slots.Where(s => Alerting(s.Key)).ToList();
        var order = slots.OrderBy(s => s.Position).Select(s => connected.FirstOrDefault(d => d.Key == s.Key)).OfType<Device>().ToList();
        // (ones that aren't in it go after it, so its places are 1, 2, 3…)
        order.AddRange(connected.Where(d => d.Known.Alert && slots.All(s => s.Key != d.Key)).OrderBy(d => d.Position));
        Logging.Log.Here.Info($"Restoring {p.Name}: {string.Join(", ", order.Select(d => d.Name))}");
        // (asked once the order is made: a wheel whose parts were mixed up has its own id, and so its number, back then)
        var problem = await Change(() => OrderPlan.Numbers(p.Slots.Where(s => Alerting(s.Key) && s.Number != null).ToDictionary(s => s.Key, s => s.Number!.Value),
            devices.Where(d => d.Connected && d.Number != null).Select(d => (d.Key, d.Number!.Value))), order, force);
        picked = (p, Set(devices.Where(d => d.Connected)));
        if (problem == null && settings.Alerts.Count == 0) Notifications.Show(T("Devices"), F("{0}: everything in place", p.Name));
        return problem;
    }

    /// <summary>
    /// Gives devices these numbers (by key; the rest keep theirs). Worked and matching no profile, it's the new order of the
    /// profile in use if that has the same devices (else the alert stays, to save one).
    /// </summary>
    public async Task<string?> ApplyOrder(IReadOnlyDictionary<string, int> numbers, bool force)
    {
        var problem = await Change(() => numbers, new(), force);
        if (problem == null && settings.Alerts.Count > 0 && settings.Active is { } active && SameDevices(active)) SaveProfile(active.Name, parts: false);
        return problem;
    }

    /// <summary>
    /// DirectInput's order (none given: left as it is), by <see cref="ReorderTask"/> as administrator; then the numbers:
    /// DirectInput is asked, then, if they didn't change, the devices that have to move are switched off and on in order, as
    /// administrator. What's returned is what Windows says afterwards. <paramref name="force"/>: the programs that keep a
    /// device from being switched off are closed (<see cref="Closed"/>).
    /// </summary>
    private async Task<string?> Change(Func<IReadOnlyDictionary<string, int>> numbering, List<Device> order, bool force)
    {
        if (applying) return null;
        while (listing) await Task.Delay(50);
        applying = true;
        string? problem = null;
        try
        {
            if (FakeDevices.On)
            {
                foreach (var m in Moves(numbering())) FakeDevices.Move(m.Instance, m.Id);
                if (order.Count > 0) FakeDevices.Reorder(order.Select(d => d.Info!.Instance).ToList());
                if (force) FakeDevices.Closed(closedPrograms);
                await Task.Delay(1500);
            }
            else
            {
                var parts = KeptParts(order.Select(d => d.Info!));
                var inOrder = order.Select(d => new JoyOrder.Move(d.Info!.Instance, JoyOrder.InstanceId(d.Info.Path), 0)).ToList();
                if (inOrder.Count > 0 && !await InOrder(inOrder, parts)) problem = await Reorder("order", inOrder, force, parts);
                await FreeNumbers();
                // (DirectInput can be a few seconds behind Windows)
                for (int i = 0; problem == null && inOrder.Count > 0 && !await InOrder(inOrder, parts); i++)
                {
                    if (i == 6) { problem = T("Windows kept its own order"); break; }
                    await Task.Delay(1000);
                    await GameControllers.RefreshAsync();
                }
                // the devices by the ids they have now
                var (list, slots) = await Task.Run(() => ReadList(true));
                Apply(list, slots);
                var numbers = numbering();
                var wanted = Moves(numbers);
                Logging.Log.Here.Info("The numbers wanted: " + string.Join(", ", numbers.Select(p => $"{NameOf(p.Key)} {p.Value}")));
                if (problem == null && (await NotThere(wanted)).Count > 0)
                {
                    await Task.Run(() => { lock (GameControllers.Gate) JoyOrder.Assign(wanted, window); });
                    var left = await NotThere(wanted);
                    if (left.Count > 0) problem = await Reorder("numbers", left, force);
                }
                if (problem == null && (await NotThere(wanted)).Count is > 0 and var kept) problem = F("Windows left {0} where they were", kept);
            }
        }
        catch (Exception ex) { problem = ex.Message; }
        finally
        {
            applying = false;
            Reading();
        }
        await GameControllers.RefreshAsync();
        await Relist(true);
        if (problem != null) Logging.Log.Here.Warn("The order: " + problem);
        return problem;
    }

    /// <summary>Every device with the number it's to have (the ones not given keep theirs).</summary>
    private List<JoyOrder.Move> Moves(IReadOnlyDictionary<string, int> numbers) => devices.Where(d => d.Info != null && d.Number != null)
        .Select(d => new JoyOrder.Move(d.Info!.Instance, JoyOrder.InstanceId(d.Info.Path), (numbers.TryGetValue(d.Key, out int n) ? n : d.Number!.Value) - 1)).ToList();

    /// <summary>Joystick numbers that went to something that isn't a controller while their device was away, given back
    /// (<see cref="JoyOrder.Free"/>); also after a move that stopped halfway.</summary>
    private static async Task FreeNumbers()
    {
        await GameControllers.RefreshAsync();
        await Task.Run(() =>
        {
            var (list, slots) = ReadList(true);
            var here = list.Select(c => c.Instance).ToHashSet();
            bool freed = false;
            foreach (var c in list)
                if (c.JoystickId >= 0 && c.JoystickId < slots.Length && list.All(o => o.JoystickId != c.JoystickId || o.Instance == c.Instance))
                {
                    // (another part of the device itself, too)
                    freed |= JoyOrder.Free(c.JoystickId, c.Vid, c.Pid, here);
                    if (slots[c.JoystickId] is { } by && by != (c.Vid, c.Pid)) freed |= JoyOrder.Free(c.JoystickId, by.Vid, by.Pid, here);
                }
            if (freed) DaisysApp.Shared.Hotkeys.Joystick.ConfigChanged();
        });
    }

    /// <summary>Windows has these devices, with all their parts, in this order, and DirectInput lists them so. By their
    /// paths: the instance a device has goes by its place among the parts.</summary>
    private static Task<bool> InOrder(List<JoyOrder.Move> wanted, Dictionary<string, string> kept) => Task.Run(() =>
    {
        var hid = ReorderTask.HidList();
        var all = OrderPlan.WithParts(wanted.Select(m => m.Path).ToList(), hid, kept);
        // (a hidden part further up the list is no reason to move anything while the parts are in order)
        return (OrderPlan.ToEnd(all, hid).Count == 0 || OrderPlan.InPlace(wanted.Select(m => m.Path).ToList(), hid, kept))
            && OrderPlan.ToEnd(all, GameControllers.ListAll().Select(c => JoyOrder.InstanceId(c.Path)).Where(p => p.Length > 0).ToList()).Count == 0;
    });

    /// <summary>Runs <see cref="ReorderTask"/> with every controller let go of. What went wrong, or null.</summary>
    private async Task<string?> Reorder(string what, List<JoyOrder.Move> moves, bool force, Dictionary<string, string>? kept = null)
    {
        Reading();
        string report = Path.Combine(Path.GetTempPath(), $"DaisysApp-Reorder-{Environment.ProcessId}.txt");
        File.Delete(report);
        string Name(JoyOrder.Move m) => devices.FirstOrDefault(d => d.Info?.Instance == m.Instance)?.Name ?? m.Path;
        var args = new[] { report, force ? "force" : "ask", what }.Concat(moves.Select(m => $"{m.Instance}|{m.Path}|{m.Id}|{Name(m)}"))
            .Concat((kept ?? new()).Select(k => $"{ReorderTask.PartsMark}{k.Key}|{k.Value}"));
        int? code;
        using (GameControllers.LetGo())
        {
            await Task.Delay(1000);   // (every module's readers let go of the devices)
            await Task.Run(DaisysApp.Shared.Hotkeys.Joystick.ConfigChanged);   // (and the joystick API, which has each open)
            code = await ModuleTasks.RunAsync<ReorderTask>(args, elevated: true);
        }
        var said = File.Exists(report) ? File.ReadAllLines(report) : Array.Empty<string>();
        foreach (var line in said) Logging.Log.Here.Info("Reorder: " + line);
        foreach (var line in said.Where(l => l.StartsWith(ReorderTask.ClosedMark)))
            if (System.Text.Json.JsonSerializer.Deserialize<ClosedProgram>(line[ReorderTask.ClosedMark.Length..]) is { } program)
            {
                closedPrograms.RemoveAll(p => p.Name == program.Name && p.Path == program.Path);
                closedPrograms.Add(program);
            }
        string? refused = said.FirstOrDefault(l => l.Contains(": refused") || l.Contains(": not found"))?.Split(": ")[0];
        string? lost = said.FirstOrDefault(l => l.EndsWith(": not back"))?.Split(": ")[0];
        // (every program that has it open, so they can all be closed at once)
        var holding = said.Select(Vetoer).OfType<string>().Distinct().ToList();
        string? by = holding.Count > 0 ? string.Join(", ", holding) : null;
        return code switch
        {
            null => T("Moving them needs administrator rights"),
            ReorderTask.Refused when refused != null && by != null => F("Windows wouldn't switch {0} off. It's open in: {1}", refused, by),
            ReorderTask.Refused when refused != null => F("Windows wouldn't switch {0} off", refused),
            ReorderTask.Refused => T("Windows wouldn't release a device: close what's using it"),
            ReorderTask.NotBack when lost != null => F("{0} didn't come back: unplug it and plug it in again", lost),
            ReorderTask.NoEffect => T("Windows kept its own order"),
            ReorderTask.Done => null,
            _ => F("Couldn't move them ({0})", code),
        };
    }

    /// <summary>The program's name in a "Vetoed:" line of the task's report (Kernel-PnP's "The application X with process id N
    /// stopped the removal…").</summary>
    private static string? Vetoer(string line)
    {
        if (!line.StartsWith("Vetoed:")) return null;
        var m = System.Text.RegularExpressions.Regex.Match(line, @"application (.+?) with process id (\d+)");
        return m.Success ? Path.GetFileNameWithoutExtension(m.Groups[1].Value.Trim()) : null;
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

    public void Saved(Device d) => settings.Save();

    public void Rename(Device d, string name)
    {
        d.Known.Name = string.IsNullOrWhiteSpace(name) || name.Trim() == d.Known.WindowsName ? null : name.Trim();
        Saved(d);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        disposed = true;
        GameControllers.Changed -= Relisted;
        timer.Stop();
        StatusOverlay.MadeChanged -= Reading;
        onStatus.Clear();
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
