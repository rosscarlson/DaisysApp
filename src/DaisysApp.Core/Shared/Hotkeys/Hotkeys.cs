using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using DaisysApp.Logging;
using DaisysApp.Settings;

namespace DaisysApp.Shared.Hotkeys;

/// <summary>
/// What a module binds: what it's called, where it's kept, and what may be pressed for it. The module keeps the value
/// in its own settings (<see cref="Get"/> / <see cref="Set"/>, which saves), so its exports and old settings carry on.
/// </summary>
public sealed class HotkeySpec
{
    /// <summary>Unique and stable, e.g. "ForzaWheel.Toggle" or "Audio.Up:dev:{id}".</summary>
    public required string Id { get; init; }

    /// <summary>The module it's in, as Settings → Shortcuts groups them ("ForzaWheel").</summary>
    public required string Module { get; init; }

    /// <summary>What pressing it does ("Start / stop").</summary>
    public required string Name { get; init; }

    /// <summary>What it's for, when the module has one per thing (a device, a mirror, a profile).</summary>
    public string? Target { get; init; }

    /// <summary>When it only works somewhere ("Level Wizard"), shown beside it in Settings → Shortcuts.</summary>
    public string? Where { get; init; }

    public required Func<string?> Get { get; init; }

    /// <summary>Stores and saves a new value (null: none).</summary>
    public required Action<string?> Set { get; init; }

    /// <summary>The value it came with, for Reset in Settings → Shortcuts.</summary>
    public string? Default { get; init; }

    /// <summary>A key by itself (F9, NumPad5…) may be picked, not only a combination with Ctrl, Alt or Shift.</summary>
    public bool Plain { get; init; }

    /// <summary>A controller / wheel / button box button may be picked.</summary>
    public bool Buttons { get; init; } = true;

    /// <summary>Called once when what was pressed is let go, for something held down (hold to talk); null: not watched.</summary>
    public Action? Released { get; init; }
}

/// <summary>A binding, from <see cref="Hotkeys.Add"/>. Dispose it when what it's for goes away.</summary>
public sealed class Hotkey : IDisposable
{
    internal Hotkey(HotkeySpec spec, Action pressed, Logger log)
    {
        Spec = spec;
        Pressed = pressed;
        Log = log;
    }

    /// <summary>The log of the module that added it.</summary>
    internal Logger Log { get; }

    public HotkeySpec Spec { get; internal set; }
    internal Action Pressed { get; set; }
    internal bool Gone { get; private set; }

    public string Id => Spec.Id;

    /// <summary>
    /// Whether it's registered (on by default). One that only works somewhere (the Level Wizard, while it's open) is
    /// off the rest of the time: still listed, but its key is left to other programs.
    /// </summary>
    public bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value) return;
            enabled = value;
            Hotkeys.MarkDirty();
        }
    }
    private bool enabled = true;

    /// <summary>
    /// (Core 0.75) Its press shows on the Status overlay (the bell beside its ×): off at first, kept by its id in the
    /// overlay's settings. A module's own statuses (a volume's level) show either way.
    /// </summary>
    public bool Notify
    {
        get => Shell.StatusOverlay.ShowsShortcut(Id);
        set
        {
            if (Notify == value) return;
            Shell.StatusOverlay.ShowShortcut(Id, value);
            RaiseChanged();
        }
    }

    /// <summary>The key combination or controller button, or null.</summary>
    public string? Value => Spec.Get() is { } v && !string.IsNullOrWhiteSpace(v) ? v : null;

    /// <summary>
    /// (Core 0.78) More keys or buttons that do the same (ShortcutBox's +), kept by Core by the binding's id (the
    /// module keeps only <see cref="Value"/>); they act only while it has a value.
    /// </summary>
    public IReadOnlyList<string> Extras => Value == null ? Array.Empty<string>() : Hotkeys.ExtrasOf(Id);

    /// <summary>(Core 0.78) Its value and its extras.</summary>
    public IEnumerable<string> Values => Value is { } v ? Hotkeys.ExtrasOf(Id).Prepend(v) : Enumerable.Empty<string>();

    /// <summary>(Core 0.78) Sets extra number <paramref name="index"/> (its count: adds one; null: removes it), saved and
    /// registered at once.</summary>
    public void BindExtra(int index, string? value) => Hotkeys.SetExtra(Id, index, string.IsNullOrWhiteSpace(value) ? null : value);

    /// <summary>(Core 0.78) An extra is taken by another program.</summary>
    public bool ExtraFailed(string value)
    {
        Hotkeys.Flush();
        return failedExtras.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
    internal readonly List<string> failedExtras = new();

    /// <summary>(Core 0.78) Pressing <paramref name="shortcut"/> does it: its value or one of its extras.</summary>
    internal bool Has(string shortcut) => Value is { } v && (ControllerButtons.Same(v, shortcut) || Hotkeys.ExtrasOf(Id).Any(x => ControllerButtons.Same(x, shortcut)));

    /// <summary>The value as it's shown (a controller button by its controller's name), or null.</summary>
    public string? Text => Value is { } v ? ControllerButtons.Describe(v) : null;

    /// <summary>"ForzaWheel · Start / stop", with its target when it has one.</summary>
    public string Label => Spec.Target is { } t ? $"{Spec.Module} · {t} · {Spec.Name}" : $"{Spec.Module} · {Spec.Name}";

    /// <summary>The key combination is taken by another program, so it doesn't work.</summary>
    public bool Failed
    {
        get
        {
            Hotkeys.Flush();
            return failed;
        }
        internal set => failed = value;
    }
    private bool failed;
    internal bool FailedNow => failed;

    /// <summary>The other bindings on the same key or button (each acts when it's pressed).</summary>
    public IReadOnlyList<Hotkey> Clashes => Value is { } v ? ClashesOf(v) : Array.Empty<Hotkey>();

    /// <summary>(Core 0.78) The other bindings on <paramref name="value"/> (one of its extras).</summary>
    public IReadOnlyList<Hotkey> ClashesOf(string value) => Hotkeys.All.Where(h => h != this && h.Has(value)).ToList();

    /// <summary>Raised on the UI thread when its value, or whether it works, changed.</summary>
    public event Action? Changed;
    internal void RaiseChanged() => Changed?.Invoke();

    /// <summary>Binds a new value (null: none): stored through the spec's Set, and registered at once.</summary>
    public void Bind(string? value)
    {
        Spec.Set(string.IsNullOrWhiteSpace(value) ? null : value);
        Hotkeys.Apply();
    }

    /// <summary>(Core 0.79) Takes one value off it, its value or an extra (the first extra, if any, becomes its value).</summary>
    public void Unbind(string value)
    {
        var extras = Hotkeys.ExtrasOf(Id);
        int i = extras.ToList().FindIndex(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase));
        if (i >= 0) { BindExtra(i, null); return; }
        if (!string.Equals(Value, value, StringComparison.OrdinalIgnoreCase)) return;
        string? next = extras.Count > 0 ? extras[0] : null;
        if (next != null) Hotkeys.SetExtra(Id, 0, null);
        Bind(next);
    }

    /// <summary>After the module changed the value itself (an import, a profile switch).</summary>
    public void Refresh() => Hotkeys.MarkDirty();

    public void Dispose()
    {
        if (Gone) return;
        Gone = true;
        Hotkeys.Remove(this);
    }
}

/// <summary>
/// Every shortcut in the app, whichever module it's for: key combinations registered system-wide (<see
/// cref="HotkeyManager"/>) and controller buttons (<see cref="ControllerButtons"/>, listened for while one is bound).
/// A module adds its bindings with <see cref="Add"/> (or <see cref="Replace"/> for one per thing) and gets called when
/// one is pressed; Core's <see cref="ShortcutBox"/> picks a value, <see cref="HotkeyWindow"/> shows them, and Settings →
/// Shortcuts lists them all. Use it on the UI thread.
/// </summary>
public static class Hotkeys
{
    private static readonly List<Hotkey> all = new();
    private static HotkeyManager? keys;
    private static IDisposable? buttons;
    private static int suspended;
    private static bool dirty, flushQueued;
    // held down, for bindings that want to know when it's let go (a key's state is read: Windows only reports its press)
    private static readonly List<(string Shortcut, Hotkey Binding, uint Vk)> held = new();
    private static DispatcherTimer? heldWatch;
    // (Core 0.78) each binding's extras, by its id ("Shortcuts.json")
    private const string ExtrasFile = "Shortcuts";
    private static Dictionary<string, List<string>>? extras;
    private static Dictionary<string, List<string>> Extras => extras ??= new(JsonStore.Load<ExtrasSettings>(ExtrasFile).Extras, StringComparer.OrdinalIgnoreCase);

    private sealed class ExtrasSettings
    {
        public Dictionary<string, List<string>> Extras { get; set; } = new();
    }

    internal static IReadOnlyList<string> ExtrasOf(string id) => Extras.TryGetValue(id, out var l) ? l : Array.Empty<string>();

    internal static void SetExtra(string id, int index, string? value)
    {
        if (!Extras.TryGetValue(id, out var l)) Extras[id] = l = new();
        if (index < 0 || index > l.Count) return;
        if (value == null) { if (index < l.Count) l.RemoveAt(index); }
        else if (index == l.Count) l.Add(value);
        else l[index] = value;
        if (l.Count == 0) Extras.Remove(id);
        SaveExtras();
        Apply();
    }

    private static void SaveExtras() => JsonStore.Save(ExtrasFile, new ExtrasSettings { Extras = Extras });

    /// <summary>Raised on the UI thread when a binding is added, removed or changed.</summary>
    public static event Action? Changed;

    public static IReadOnlyList<Hotkey> All => all.ToList();

    /// <summary>One number per key or button press (raised before its bindings act), so bindings that share a key on
    /// purpose (cameras hidden together) can act once between them.</summary>
    public static long Press { get; private set; }

    public static Hotkey? Find(string id) => all.FirstOrDefault(h => h.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Adds a binding (one with the same id is updated, and the same handle returned).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Hotkey Add(HotkeySpec spec, Action pressed) => Add(spec, pressed, Assembly.GetCallingAssembly());

    private static Hotkey Add(HotkeySpec spec, Action pressed, Assembly caller)
    {
        if (Find(spec.Id) is { } h)
        {
            h.Spec = spec;
            h.Pressed = pressed;
        }
        else all.Add(h = new Hotkey(spec, pressed, Log.For(Log.NameOf(caller))));
        MarkDirty();
        return h;
    }

    /// <summary>
    /// Puts a module's bindings for its things in place: every binding whose id starts with <paramref name="prefix"/>
    /// that isn't in <paramref name="items"/> goes, the others are added or updated.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static List<Hotkey> Replace(string prefix, IEnumerable<(HotkeySpec Spec, Action Pressed)> items)
    {
        var caller = Assembly.GetCallingAssembly();
        var list = items.Select(i => Add(i.Spec, i.Pressed, caller)).ToList();
        foreach (var old in all.Where(h => h.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !list.Contains(h)).ToList()) old.Dispose();
        return list;
    }

    internal static void Remove(Hotkey h)
    {
        if (all.Remove(h)) MarkDirty();
    }

    /// <summary>While a shortcut is being picked: nothing acts, so a combination already used can still be pressed.</summary>
    public static IDisposable Suspend()
    {
        suspended++;
        Apply();
        return new Resumer();
    }

    private sealed class Resumer : IDisposable
    {
        private bool done;

        public void Dispose()
        {
            if (done) return;
            done = true;
            suspended--;
            Apply();
        }
    }

    internal static void MarkDirty()
    {
        dirty = true;
        if (flushQueued) return;
        flushQueued = true;
        // (many added at once, at startup: registered once, after them)
        Application.Current?.Dispatcher.BeginInvoke(Flush);
    }

    internal static void Flush()
    {
        flushQueued = false;
        if (dirty) Apply();
    }

    /// <summary>Registers everything bound, now.</summary>
    internal static void Apply()
    {
        dirty = false;
        if (keys == null)
        {
            keys = MakeKeys();
            ControllerButtons.Identified += () => { Upgrade(); MarkDirty(); };
            // the button box's inputs, straight from its module (Core 0.74)
            BoxInputs.Pressed += OnPressed;
            BoxInputs.Released += OnLetGo;
        }
        // (Core 0.79) the box's inputs bound for every profile before: the profile in use's
        if (BoxInputs.Profile != null) Rename(BoxInputs.Upgrade, "is now");
        var bound = all.Where(h => h.Enabled).SelectMany(h => h.Values.Select(v => (H: h, V: (string?)v))).ToList();
        if (suspended > 0)
        {
            keys.UnregisterAll();
            StopButtons();
        }
        else
        {
            var failed = keys.RegisterAll(bound.Select(x => x.V!).Where(v => !ControllerButtons.IsButton(v) && !BoxInputs.Is(v)));
            foreach (var h in all)
            {
                bool now = h.Enabled && h.Value is { } v && failed.Contains(v, StringComparer.OrdinalIgnoreCase);
                if (now && !h.FailedNow) h.Log.Warn($"The shortcut {h.Text} ({h.Label}) is taken by another program");
                h.Failed = now;
                h.failedExtras.Clear();
                if (h.Enabled) h.failedExtras.AddRange(h.Extras.Where(x => failed.Contains(x, StringComparer.OrdinalIgnoreCase)));
            }
            if (bound.Any(x => ControllerButtons.IsButton(x.V))) buttons ??= StartButtons();
            else StopButtons();
            LookForNumbered();
        }
        BoxInputs.SetLinked(bound.Select(x => BoxInputs.InputOf(x.V)).OfType<string>());
        foreach (var h in all) h.RaiseChanged();
        Changed?.Invoke();
    }

    private static HotkeyManager MakeKeys()
    {
        var m = new HotkeyManager();
        m.Pressed += OnPressed;
        return m;
    }

    private static IDisposable StartButtons()
    {
        ControllerButtons.Pressed += OnPressed;
        ControllerButtons.Released += OnLetGo;
        return ControllerButtons.Listen();
    }

    private static void StopButtons()
    {
        if (buttons == null) return;
        ControllerButtons.Pressed -= OnPressed;
        ControllerButtons.Released -= OnLetGo;
        buttons.Dispose();
        buttons = null;
    }

    // (the bindings kept by number that were looked for already)
    private static readonly HashSet<string> lookedFor = new();

    /// <summary>A binding kept by number has its controller looked for once, even if it's off (the Level Wizard's, while
    /// it's closed): left until something listens, the number could be another controller's by then.</summary>
    private static async void LookForNumbered()
    {
        bool any = false;
        foreach (var h in all)
            foreach (var v in h.Values)
                if (ControllerButtons.IsNumbered(v)) any |= lookedFor.Add(h.Id + "\n" + v);
        if (!any) return;
        try
        {
            await ControllerButtons.LookAsync();
            Upgrade();
        }
        catch (Exception ex) { ErrorLog.Write("Controller buttons", ex); }
    }

    /// <summary>Gives every button on one controller to the same button on another (<see
    /// cref="ControllerButtons.ControllerOf"/>'s keys): a replaced one, or one Windows made a new instance for.</summary>
    public static void MoveController(string from, string to)
    {
        Rename(v => ControllerButtons.ControllerOf(v)?.Key == from ? ControllerButtons.OnController(v, to) : null, "moved to");
        Apply();
    }

    /// <summary>A button kept by its controller's number (from before Core 0.53) is kept by the controller that has the
    /// number now, so it stays with it when Windows numbers them differently.</summary>
    private static void Upgrade()
    {
        if (Rename(ControllerButtons.Upgrade, "is now")) MarkDirty();
    }

    /// <summary>(Core 0.79) Renames values (<see cref="Rename"/>) and registers them.</summary>
    internal static void RenameValues(Func<string, string?> now, string what)
    {
        if (Rename(now, what)) Apply();
    }

    /// <summary>Stores a new name for each binding <paramref name="now"/> gives one for; true if any was.</summary>
    private static bool Rename(Func<string, string?> now, string what)
    {
        bool any = false;
        foreach (var h in all.ToList())
        {
            if (h.Gone || h.Value is not { } v || now(v) is not { } name) continue;
            h.Log.Info($"Shortcut {ControllerButtons.Describe(v)} ({h.Label}) {what} {name}");
            try { h.Spec.Set(name); any = true; }
            catch (Exception ex) { ErrorLog.Write($"Shortcut {h.Label}", ex); }
        }
        // (Core 0.78) the extras too
        bool extra = false;
        foreach (var l in Extras.Values)
            for (int i = 0; i < l.Count; i++)
                if (now(l[i]) is { } name) { l[i] = name; extra = true; }
        if (extra) SaveExtras();
        return any || extra;
    }

    private static void OnPressed(string shortcut)
    {
        if (suspended > 0) return;
        Press++;
        var hit = all.Where(h => h.Enabled && h.Has(shortcut)).ToList();
        // (on the Status overlay: the key, and what it does; only the bindings whose bell is ticked, since Core 0.75)
        var shown = hit.Where(h => h.Notify).ToList();
        if (shown.Count > 0) Shell.StatusOverlay.Shortcut(ControllerButtons.Describe(shortcut), ControllerButtons.IsButton(shortcut) || BoxInputs.Is(shortcut), string.Join(" · ", shown.Select(h => h.Label)));
        foreach (var h in hit)
        {
            try
            {
                // (Info, not Debug: what a shortcut did shows in an ordinary log)
                h.Log.Info($"Shortcut {ControllerButtons.Describe(shortcut)}: {h.Label}");
                h.Pressed();
                if (h.Spec.Released != null) Hold(shortcut, h);
            }
            catch (Exception ex) { ErrorLog.Write($"Shortcut {h.Label}", ex); }
        }
    }

    private static void Hold(string shortcut, Hotkey h)
    {
        uint vk = 0;
        if (!ControllerButtons.IsButton(shortcut) && !BoxInputs.Is(shortcut) && !HotkeyManager.TryParse(shortcut, out _, out vk)) return;
        held.RemoveAll(x => x.Binding == h);
        held.Add((shortcut, h, vk));
        if (heldWatch == null)
        {
            heldWatch = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(25) };
            heldWatch.Tick += (_, _) =>
            {
                foreach (var x in held.Where(x => x.Binding.Gone || x.Vk != 0 && GetAsyncKeyState((int)x.Vk) >= 0).ToList()) LetGo(x);
            };
        }
        heldWatch.Start();
    }

    private static void OnLetGo(string shortcut)
    {
        foreach (var x in held.Where(x => x.Vk == 0 && ControllerButtons.Same(x.Shortcut, shortcut)).ToList()) LetGo(x);
    }

    private static void LetGo((string Shortcut, Hotkey Binding, uint Vk) x)
    {
        held.Remove(x);
        if (held.Count == 0) heldWatch?.Stop();
        x.Binding.Log.Info($"Shortcut {x.Shortcut} let go: {x.Binding.Label}");
        try { x.Binding.Spec.Released?.Invoke(); }
        catch (Exception ex) { ErrorLog.Write($"Shortcut {x.Binding.Label}", ex); }
    }

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);
}
