using System.IO;
using System.Text.Json;
using DaisysApp.Settings;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>The tab's own settings, in %APPDATA%\DaisysApp\ButtonBox.json. The profiles are files of their own.</summary>
public sealed class ButtonBoxSettings
{
    private const string FileName = "ButtonBox";

    /// <summary>Whether its key actions are sent at all (the box's joystick buttons are the box's own, and go on).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>(4.34.0t) The binding map widget's place (null: not made).</summary>
    public BindingMapPlace? MapWidget { get; set; }

    /// <summary>The profile in use: picked by hand, or the game's that last started (with <see cref="AutoSwitch"/>).</summary>
    public string Active { get; set; } = BoxProfileStore.DefaultName;

    /// <summary>A game starting picks its profile.</summary>
    public bool AutoSwitch { get; set; } = true;

    /// <summary>(4.35.1a) The profile a game picked goes back to System once that game stops (not if it was changed by
    /// hand meanwhile): the toggle beside Enable Widget on the System profile.</summary>
    public bool SystemWhenGameStops { get; set; } = true;

    /// <summary>The round knob is on the network (at <see cref="KnobHost"/>), not its USB cable (since 4.32.0e).</summary>
    public bool KnobOnNetwork { get; set; }

    /// <summary>The round knob's COM port on USB ("COM7"), or empty: each of Espressif's is asked.</summary>
    public string KnobPort { get; set; } = "";

    /// <summary>The round knob's address on the network (its firmware: <c>firmware/knob</c> in the ButtonBox repo).</summary>
    public string KnobHost { get; set; } = "bbknob.local";

    /// <summary>(4.33.0g) Where the firmware buttons' Download gets box.bin and knob.bin: the module's Firmware folder on
    /// GitHub (main), unless set otherwise in ButtonBox.json.</summary>
    public string FirmwareSource { get; set; } = "https://raw.githubusercontent.com/rosscarlson/DaisysApp/main/src/Modules/ButtonBox/Firmware";

    /// <summary>Turning the round knob goes the other way (it browsed backwards as built: on by default).</summary>
    public bool KnobReverse { get; set; } = true;

    /// <summary>Before 4.32.0l, the switches fitted upside down (sent to the box); which way they read is the box's own
    /// now (firmware 2.5: its System pages, knob 8). Kept so older files still read.</summary>
    public int FlippedSwitches { get; set; }

    /// <summary>Before 4.32.0l, the knobs turning the wrong way (as <see cref="FlippedSwitches"/>).</summary>
    public int FlippedKnobs { get; set; }

    /// <summary>The touchscreen's backlight, in percent (5–100), and whether it's on: the ButtonBox actions Screen
    /// brighter / dimmer / off and on (firmware 2.4; the backlight dims once its LED pin is on GPIO 44).</summary>
    public int Brightness { get; set; } = 100;
    public bool ScreenOff { get; set; }

    /// <summary>(4.33.0f) The round knob's backlight, in percent (5–100), and whether it's off (backlight 0, the panel
    /// asleep): the ButtonBox actions Knob screen brighter / dimmer / off and on (knob firmware 1.7).</summary>
    public int KnobBrightness { get; set; } = 80;
    public bool KnobScreenOff { get; set; }

    /// <summary>(4.33.0h) Star Citizen's Game Telemetry Passphrase (empty: read from the game's files), and its
    /// service's port (the game's grpc.client.server.port).</summary>
    public string ScPassphrase { get; set; } = "";
    public int ScPort { get; set; } = 2942;

    /// <summary>(4.35.1h) The plugins turned off in the Plugins Manager, by id (all are on at first).</summary>
    public List<string> PluginsOff { get; set; } = new();

    /// <summary>(4.35.1h) Elite Dangerous's journal folder (empty: Saved Games\Frontier Developments\Elite Dangerous).</summary>
    public string EliteFolder { get; set; } = "";

    /// <summary>(4.34.0l) Each knob's clicks from the top (0-11, "Knob3"), kept so its pointer in the tab still matches
    /// the real knob when DA starts again (Reset Position puts it right if it was turned with DA closed).</summary>
    public Dictionary<string, int> KnobDetents { get; set; } = new();

    /// <summary>(4.34.0z) The page each profile showed last (its push button 0–3 and which of its pages), by profile
    /// name: shown again when it comes into use, DA started again included.</summary>
    public Dictionary<string, int[]> ShownPages { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The box's COM port ("COM10"), or empty: looked for on every port of Espressif's.</summary>
    public string BoxPort { get; set; } = "";

    public static ButtonBoxSettings Load() => JsonStore.Load<ButtonBoxSettings>(FileName);
    public void Save() => JsonStore.Save(FileName, this);
}

/// <summary>One profile (usually one game): what each of the box's inputs does (keyed by input id, see
/// <see cref="BoxLayout"/>). Saved as %APPDATA%\DaisysApp\ButtonBox\Profiles\&lt;name&gt;.json.</summary>
public sealed class BoxProfile
{
    public string Name { get; set; } = BoxProfileStore.DefaultName;

    /// <summary>Programs (e.g. "eldenring.exe") that pick this profile when they start.</summary>
    public List<string> Programs { get; set; } = new();

    public Dictionary<string, J2KAction> Inputs { get; set; } = new();

    /// <summary>(4.33.0g) The user's names for the switches and knobs in this profile ("Throttle"), by control id
    /// ("Knob1", "Toggle3"); shown on the face and by the Bindings widget. None: its own name ("Knob 1").</summary>
    public Dictionary<string, string> Names { get; set; } = new();

    /// <summary>A control's name in this profile: the user's, else its own.</summary>
    public string NameOf(BoxControl c) => Names.TryGetValue(c.Id, out var n) && !string.IsNullOrWhiteSpace(n) ? n : c.Name;

    /// <summary>(4.34.0w) The words for inputs linked to another module's shortcut (by input id): shown on the knob, the
    /// binding map and the screen's header in place of that shortcut's own name.</summary>
    public Dictionary<string, string> LinkNames { get; set; } = new();

    /// <summary>(4.34.0zf) The binding map widget shows while this profile is in use (Enable Widget, beside All2Joy):
    /// off at first, on for the profiles it's wanted in (4.34.0zb's ShowMap, on at first, is left behind).</summary>
    public bool MapOn { get; set; }

    /// <summary>(4.34.0w) A linked input's words: the user's (<see cref="LinkNames"/>), else the shortcut's name; null:
    /// not linked.</summary>
    public string? LinkedName(string inputId)
    {
        if (Shared.Hotkeys.BoxInputs.LinksOf(inputId, Name) is not { Count: > 0 } links) return null;
        return LinkNames.TryGetValue(inputId, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : links[0].Spec.Name;
    }

    /// <summary>(4.34.0s) The name to show on the knob for an input used: its control's name; else a linked input's words
    /// (4.34.0w); else a switch's up's or down's Description when that has one.</summary>
    public string NameOf(BoxControl c, string inputId)
    {
        if (Names.TryGetValue(c.Id, out var n) && !string.IsNullOrWhiteSpace(n)) return n;
        if (LinkedName(inputId) is { } linked) return linked;
        if (c.Kind == ControlKind.Toggle && Inputs.TryGetValue(inputId, out var a) && !string.IsNullOrWhiteSpace(a.Description)) return a.Description.Trim();
        return c.Name;
    }

    /// <summary>Its place in the list and on the knob (lowest first).</summary>
    public int Order { get; set; }

    /// <summary>Before 4.32.0h, a profile could be left off the round knob; every one is on it now (kept so older files
    /// still read).</summary>
    public bool OnKnob { get; set; } = true;

    /// <summary>The knob page's icon (the icon library's name, e.g. "steering"; 4.34.0zh: chosen in the profile list too;
    /// its subtext is gone).</summary>
    public string? KnobIcon { get; set; }

    /// <summary>What the knob does once this profile is in use: a page each, turned through; HOME goes back to the profiles.</summary>
    public List<KnobFunction> KnobFunctions { get; set; } = new();

    /// <summary>(4.35.1q) The box's screens, one list in the user's order: Next / Previous screen and a swipe across the
    /// round knob step through it (round from the last to the first); a Show screen binding (<see cref="ShowCommand"/>,
    /// any input) jumps to one, and the steps go on from there. <see cref="Normalize"/> keeps at least one.</summary>
    public List<TouchScreen> Pages { get; set; } = new();

    /// <summary>Before 4.35.1q, the 4 push buttons' first pages (Button 2 showed page 2; since 4.32.0j): moved into
    /// <see cref="Pages"/> once (kept so older files still read).</summary>
    public List<TouchScreen> Screens { get; set; } = new();

    /// <summary>The box keeps 4 pictures (firmware's "tpages"); DA draws the screen showing into the first.</summary>
    public const int PageCount = 4;

    /// <summary>(4.33.0k to 4.35.1p) Each push button's pages after its first: moved into <see cref="Pages"/> once.</summary>
    public List<List<TouchScreen>> MorePages { get; set; } = new();

    /// <summary>(4.35.1q) The box's command that shows a screen: this + the screen's <see cref="TouchScreen.Id"/>.</summary>
    public const string ShowCommand = ":show:";

    /// <summary>(4.35.1q) The screen a Show screen action jumps to (null: not one, or that screen's gone).</summary>
    public int ScreenOf(J2KAction? a) =>
        a is { Kind: ActionKind.Profile, Profile: { } c } && c.StartsWith(ShowCommand, StringComparison.Ordinal)
            ? Pages.FindIndex(s => s.Id == c[ShowCommand.Length..]) : -1;

    /// <summary>(4.35.1q) Screen i's name: its own, or "Screen 3".</summary>
    public string ScreenName(int i) =>
        i < 0 || i >= Pages.Count ? T("(removed)") : !string.IsNullOrWhiteSpace(Pages[i].Name) ? Pages[i].Name.Trim() : DefaultScreenName(i);

    public static string DefaultScreenName(int i) => F("Screen {0}", i + 1);

    /// <summary>At least one screen, each with an id of its own (the push buttons' pages moved into one list first, once:
    /// <see cref="MovePages"/>); the names given before 4.32.0j ("Buttons", "Page 2") cleared.</summary>
    public BoxProfile Normalize()
    {
        if (Pages.Count == 0) MovePages();
        if (Pages.Count == 0) Pages.Add(new TouchScreen());
        var ids = new HashSet<string>();
        foreach (var s in Pages)
        {
            if (string.IsNullOrEmpty(s.Id) || !ids.Add(s.Id)) { s.Id = TouchScreen.NewId(); ids.Add(s.Id); }
            // a page of buttons before 4.33.0a (4 × 3 by default): a status page's 2 × 2
            if (s.Widgets.Count == 0 && (s.Columns > TouchScreen.MaxColumns || s.Rows > TouchScreen.MaxRows || (s.Columns == 4 && s.Rows == 3))) { s.Columns = 2; s.Rows = 2; }
            s.Columns = Math.Clamp(s.Columns, 1, TouchScreen.MaxColumns);
            s.Rows = Math.Clamp(s.Rows, 1, TouchScreen.MaxRows);
            foreach (var w in s.Widgets)
            {
                w.W = Math.Clamp(w.W, 1, s.Columns);
                w.H = Math.Clamp(w.H, 1, s.Rows);
                w.Col = Math.Clamp(w.Col, 0, s.Columns - w.W);
                w.Row = Math.Clamp(w.Row, 0, s.Rows - w.H);
            }
        }
        return this;
    }

    /// <summary>(4.35.1q) The 4 push buttons' pages (each button's first, then its more) into one list, in that order;
    /// empty ones (no widgets, no name) left out. Each push button then shows its first page (pressed again, the next:
    /// as it did), a Show screen binding like any other input's; one with no page does nothing.</summary>
    private void MovePages()
    {
        for (int b = 0; b < PageCount; b++)
        {
            var own = new List<TouchScreen>();
            if (b < Screens.Count && Screens[b] != null) own.Add(Screens[b]);
            if (b < MorePages.Count && MorePages[b] != null) own.AddRange(MorePages[b].Where(x => x != null));
            string? first = null;
            for (int n = 0; n < own.Count; n++)
            {
                var s = own[n];
                if (s.Name == "Buttons" || s.Name == $"Page {b + 1}") s.Name = "";
                if (s.Widgets.Count == 0 && string.IsNullOrWhiteSpace(s.Name)) continue;
                if (string.IsNullOrEmpty(s.Id)) s.Id = TouchScreen.NewId();
                Pages.Add(s);
                first ??= s.Id;
            }
            string button = "Button" + (b + 1);
            if (first != null) Inputs[button] = new J2KAction { Kind = ActionKind.Profile, Profile = ShowCommand + first };
            else Inputs.Remove(button);
        }
        if (Pages.Count == 0)
        {
            Pages.Add(new TouchScreen());
            Inputs["Button1"] = new J2KAction { Kind = ActionKind.Profile, Profile = ShowCommand + Pages[0].Id };
        }
        Screens = new();
        MorePages = new();
    }

    /// <summary>Before 4.32.0j, the 4 push buttons' names on the touchscreen's strip (by input id); the strip shows the
    /// pages' names now (kept so older files still read).</summary>
    public Dictionary<string, string> ButtonNames { get; set; } = new();

    /// <summary>(4.33.0b) The System profile's version of its defaults: 1, its Tools page (Button 1) and knob 1 on it;
    /// 2 knob 2; 3 (4.34.0p) its pages 2–4 the inputs widgets (fixed pictures before).</summary>
    public int SystemVersion { get; set; }

    /// <summary>The System profile (by its name, always there; anywhere in the list since 4.34.0p): no joystick buttons,
    /// no knob functions, its inputs the box's own commands (knob 1 the screen's brightness by default). Its pages are
    /// ordinary widget pages since 4.34.0p (Tools, then All inputs, Switches, Knobs by default).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSystem => Name.Equals(BoxProfileStore.SystemName, StringComparison.OrdinalIgnoreCase);

    public BoxProfile Clone() => JsonSerializer.Deserialize<BoxProfile>(JsonSerializer.Serialize(this, ProfileStore.Options), ProfileStore.Options)!;

    /// <summary>
    /// Every switch and knob input as joystick 1's buttons, in the face's order (1–40): what a new box does, and All2Joy
    /// (4.33.0e). The push buttons keep what they have (their screens, usually; ordinary inputs since 4.35.1q); before
    /// 4.33.0e they took 1–4 and the rest 5–44.
    /// </summary>
    public void AllJoystick()
    {
        static bool Push(string id) => id.StartsWith("Button", StringComparison.Ordinal);
        foreach (var id in Inputs.Keys.Where(k => !Push(k)).ToList()) Inputs.Remove(id);
        int n = 0;
        foreach (var i in BoxLayout.Inputs)
            if (!Push(i.Id)) Inputs[i.Id] = new J2KAction { Kind = ActionKind.Joystick, Joystick = 1, JoyButton = ++n };
    }
}

/// <summary>One of a profile's knob functions (a page on the knob while the profile is in use): pressed, it does
/// <see cref="Press"/>; or, a <see cref="Dial"/>, pressing starts adjusting and each click of a turn does
/// <see cref="Left"/> or <see cref="Right"/> until it's pressed again. The actions are Button2Key's.</summary>
public sealed class KnobFunction
{
    public string Name { get; set; } = "";
    public string? Icon { get; set; }
    public bool Dial { get; set; }
    public J2KAction? Press { get; set; }
    public J2KAction? Left { get; set; }
    public J2KAction? Right { get; set; }
}

/// <summary>One of a profile's screen pages (since 4.33.0a a status page): a grid, and widgets placed on it, each
/// filling the cells it covers.</summary>
public sealed class TouchScreen
{
    public const int MaxColumns = 4, MaxRows = 4;

    /// <summary>(4.35.1q) What a Show screen binding names it by (kept when it's renamed or moved).</summary>
    public string Id { get; set; } = NewId();

    public static string NewId() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>Optional: its name in the tab ("Screen 3" if none).</summary>
    public string Name { get; set; } = "";
    public int Columns { get; set; } = 2;
    public int Rows { get; set; } = 2;

    /// <summary>(4.33.0g) Its name and the line under it across the top (the header, with what's pressed); off: the
    /// widgets have the whole screen.</summary>
    public bool ShowName { get; set; } = true;

    /// <summary>(since 4.33.0a) The widgets on it.</summary>
    public List<PlacedWidget> Widgets { get; set; } = new();

    /// <summary>Before 4.33.0a, its touch buttons by cell (kept so older files still read; not shown any more).</summary>
    public Dictionary<int, TouchButton> Buttons { get; set; } = new();

    /// <summary>The widget covering a cell, or null.</summary>
    public PlacedWidget? At(int col, int row) => Widgets.LastOrDefault(w => col >= w.Col && col < w.Col + w.W && row >= w.Row && row < w.Row + w.H);
}

/// <summary>(since 4.33.0a) A widget on a page: its kind (<c>Widgets/WidgetCatalog</c>), the cell at its top left, and
/// the cells it covers across and down.</summary>
public sealed class PlacedWidget
{
    public string Kind { get; set; } = "";
    public int Col { get; set; }
    public int Row { get; set; }
    public int W { get; set; } = 1;
    public int H { get; set; } = 1;
}

public sealed class TouchButton
{
    public string Name { get; set; } = "";
    public string? Icon { get; set; }
    public J2KAction? Action { get; set; }
}

/// <summary>Profiles on disk: one JSON file each in %APPDATA%\DaisysApp\ButtonBox\Profiles (Button2Key's format for
/// each action).</summary>
public static class BoxProfileStore
{
    public const string DefaultName = "Default";
    public const string SystemName = "System";

    public static string Folder { get; } = Path.Combine(AppPaths.SettingsFolder, "ButtonBox", "Profiles");

    public static List<BoxProfile> LoadAll()
    {
        var list = new List<BoxProfile>();
        BoxProfile? wasPinned = null;
        try
        {
            if (Directory.Exists(Folder))
                foreach (var file in Directory.GetFiles(Folder, "*.json"))
                {
                    try
                    {
                        var p = JsonSerializer.Deserialize<BoxProfile>(File.ReadAllText(file), ProfileStore.Options);
                        if (p == null) continue;
                        if (string.IsNullOrWhiteSpace(p.Name)) p.Name = Path.GetFileNameWithoutExtension(file);
                        // (4.34.0p) the System profile was kept last whatever its Order: its Order put last, once
                        if (p.IsSystem && p.SystemVersion < 3) wasPinned = p;
                        // (4.35.1q) its pages into one list of screens: saved, so the screens' ids stay
                        bool changed = Upgrade(p) | p.Pages.Count == 0;
                        p.Normalize();
                        if (changed) Save(p);
                        if (list.Any(x => x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase))) continue;
                        list.Add(p);
                    }
                    catch (Exception ex) { Logging.ErrorLog.Write("ButtonBox profile " + Path.GetFileName(file), ex); }
                }
        }
        catch (Exception ex) { Logging.ErrorLog.Write("ButtonBox profiles", ex); }
        if (list.Count == 0)
        {
            var p = new BoxProfile().Normalize();
            p.AllJoystick();
            Save(p);
            list.Add(p);
        }
        if (wasPinned != null && list.Contains(wasPinned) && list.Any(p => !p.IsSystem))
        {
            wasPinned.Order = list.Where(p => !p.IsSystem).Max(p => p.Order) + 1;
            Save(wasPinned);
        }
        // the System profile (last when it's made)
        if (!list.Any(p => p.IsSystem))
        {
            var sys = new BoxProfile { Name = SystemName, Order = list.Max(p => p.Order) + 1, KnobIcon = "cog" };
            Upgrade(sys);
            sys.Normalize();
            Save(sys);
            list.Add(sys);
        }
        return Sort(list);
    }

    /// <summary>In the user's order (then by name, for profiles from before 4.29.1b, all 0); the System profile too
    /// (always last from 4.33.0b to 4.34.0o).</summary>
    public static List<BoxProfile> Sort(IEnumerable<BoxProfile> list) =>
        list.OrderBy(p => p.Order).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>The System profile brought up to date (true: changed, to save): its Tools page with the Brightness
    /// widget, and knob 1 on it turning the screen's brightness, its press the screen off / on (4.33.0b; nothing was set
    /// in it before); its pages 2–4 the inputs widgets (4.34.0p), where they're empty.</summary>
    public static bool Upgrade(BoxProfile p)
    {
        if (!p.IsSystem || p.SystemVersion >= 3) return false;
        // (4.35.1q) its pages are one list of screens already: left as they are
        if (p.Pages.Count > 0) { p.SystemVersion = 3; return true; }
        while (p.Screens.Count < BoxProfile.PageCount) p.Screens.Add(new TouchScreen());
        if (p.SystemVersion < 1)
        {
            p.Inputs.Clear();
            p.Inputs["Knob1Left"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":dimmer", Description = T("Brightness") };
            p.Inputs["Knob1Right"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":brighter", Description = T("Brightness") };
            p.Inputs["Knob1Press"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":screen", Description = T("Screen") };
            p.Screens[0] = new TouchScreen { Name = T("Tools"), Columns = 2, Rows = 2, Widgets = { new PlacedWidget { Kind = "bright" } } };
        }
        // (4.33.0f) knob 2: the round knob's screen, where nothing's set on it yet; its widget beside the screen's
        // when that cell is free
        if (p.SystemVersion < 2 && !p.Inputs.Keys.Any(k => k.StartsWith("Knob2", StringComparison.Ordinal)))
        {
            p.Inputs["Knob2Left"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":knobdimmer", Description = T("Knob brightness") };
            p.Inputs["Knob2Right"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":knobbrighter", Description = T("Knob brightness") };
            p.Inputs["Knob2Press"] = new J2KAction { Kind = ActionKind.Profile, Profile = ":knobscreen", Description = T("Knob screen") };
        }
        var tools = p.Screens[0];
        bool taken = tools.Widgets.Any(w => w.Col <= 1 && w.Col + w.W > 1 && w.Row <= 0 && w.Row + w.H > 0);
        if (p.SystemVersion < 2 && tools.Columns >= 2 && !taken && tools.Widgets.All(w => w.Kind != "knobbright"))
            tools.Widgets.Add(new PlacedWidget { Kind = "knobbright", Col = 1 });
        // (4.34.0p) its pages of inputs (fixed before): a 2 × 2 widget each, on pages that have nothing on them
        string[] names = { T("All inputs"), T("Switches"), T("Knobs") };
        for (int i = 0; i < 3; i++)
        {
            var s = p.Screens[i + 1];
            if (s.Widgets.Count > 0) continue;
            p.Screens[i + 1] = new TouchScreen { Name = names[i], Columns = 2, Rows = 2,
                Widgets = { new PlacedWidget { Kind = BoxInputsWidget.Ids[i], W = 2, H = 2 } } };
        }
        p.SystemVersion = 3;
        return true;
    }

    private static string PathOf(string name) => Path.Combine(Folder, ProfileStore.SafeFileName(name) + ".json");

    public static void Save(BoxProfile p)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOf(p.Name), JsonSerializer.Serialize(p, ProfileStore.Options));
        }
        catch (Exception ex) { Logging.ErrorLog.Write("Saving ButtonBox profile", ex); }
    }

    public static void Delete(string name)
    {
        try { File.Delete(PathOf(name)); }
        catch (Exception ex) { Logging.ErrorLog.Write("Deleting ButtonBox profile", ex); }
    }

    /// <summary>A name not used by any profile: the name itself, or "name (2)", "name (3)"…</summary>
    public static string FreeName(string name, IEnumerable<BoxProfile> profiles)
    {
        var used = profiles.Select(p => ProfileStore.SafeFileName(p.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!used.Contains(ProfileStore.SafeFileName(name))) return name;
        for (int i = 2; ; i++)
            if (!used.Contains(ProfileStore.SafeFileName($"{name} ({i})"))) return $"{name} ({i})";
    }
}
