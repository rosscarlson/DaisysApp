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

    /// <summary>The profile in use: picked by hand, or the game's that last started (with <see cref="AutoSwitch"/>).</summary>
    public string Active { get; set; } = BoxProfileStore.DefaultName;

    /// <summary>A game starting picks its profile.</summary>
    public bool AutoSwitch { get; set; } = true;

    /// <summary>The round knob is on the network (at <see cref="KnobHost"/>), not its USB cable (since 4.32.0e).</summary>
    public bool KnobOnNetwork { get; set; }

    /// <summary>The round knob's COM port on USB ("COM7"), or empty: each of Espressif's is asked.</summary>
    public string KnobPort { get; set; } = "";

    /// <summary>The round knob's address on the network (its firmware: <c>firmware/knob</c> in the ButtonBox repo).</summary>
    public string KnobHost { get; set; } = "bbknob.local";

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

    /// <summary>Its place in the list and on the knob (lowest first).</summary>
    public int Order { get; set; }

    /// <summary>Before 4.32.0h, a profile could be left off the round knob; every one is on it now (kept so older files
    /// still read).</summary>
    public bool OnKnob { get; set; } = true;

    /// <summary>The knob page's subtext (the line under the name, which is the profile's) and its icon (the icon library's
    /// name, e.g. "steering").</summary>
    public string? KnobCaption { get; set; }
    public string? KnobIcon { get; set; }

    /// <summary>What the knob does once this profile is in use: a page each, turned through; HOME goes back to the profiles.</summary>
    public List<KnobFunction> KnobFunctions { get; set; } = new();

    /// <summary>The touchscreen's 4 pages of buttons in this profile, one for each push button under the screen (Button 2
    /// shows page 2; since 4.32.0j). <see cref="Normalize"/> makes it 4.</summary>
    public List<TouchScreen> Screens { get; set; } = new();

    public const int PageCount = 4;

    /// <summary>4 pages; the names given before 4.32.0j ("Buttons", "Page 2": tabs then, a header now) cleared.</summary>
    public BoxProfile Normalize()
    {
        while (Screens.Count < PageCount) Screens.Add(new TouchScreen());
        for (int i = 0; i < Screens.Count; i++)
            if (Screens[i].Name == "Buttons" || Screens[i].Name == $"Page {i + 1}") Screens[i].Name = "";
        return this;
    }

    /// <summary>Before 4.32.0j, the 4 push buttons' names on the touchscreen's strip (by input id); the strip shows the
    /// pages' names now (kept so older files still read).</summary>
    public Dictionary<string, string> ButtonNames { get; set; } = new();

    /// <summary>The System profile (by its name, always there): nothing set in it (its inputs do nothing; 4.32.0m), and
    /// the touchscreen shows what's pressed (since 4.32.0j).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSystem => Name.Equals(BoxProfileStore.SystemName, StringComparison.OrdinalIgnoreCase);

    public BoxProfile Clone() => JsonSerializer.Deserialize<BoxProfile>(JsonSerializer.Serialize(this, ProfileStore.Options), ProfileStore.Options)!;

    /// <summary>Every input as joystick 1's buttons, in the face's order (1–44): what a new box does.</summary>
    public void AllJoystick()
    {
        Inputs.Clear();
        for (int i = 0; i < BoxLayout.Inputs.Count; i++)
            Inputs[BoxLayout.Inputs[i].Id] = new J2KAction { Kind = ActionKind.Joystick, Joystick = 1, JoyButton = i + 1 };
    }
}

/// <summary>One of a profile's knob functions (a page on the knob while the profile is in use): pressed, it does
/// <see cref="Press"/>; or, a <see cref="Dial"/>, pressing starts adjusting and each click of a turn does
/// <see cref="Left"/> or <see cref="Right"/> until it's pressed again. The actions are Button2Key's.</summary>
public sealed class KnobFunction
{
    public string Name { get; set; } = "";
    public string? Subtext { get; set; }
    public string? Icon { get; set; }
    public bool Dial { get; set; }
    public J2KAction? Press { get; set; }
    public J2KAction? Left { get; set; }
    public J2KAction? Right { get; set; }
}

/// <summary>One of a profile's touchscreen pages: a grid of buttons, each a Button2Key action (pressed for a moment
/// when it's touched).</summary>
public sealed class TouchScreen
{
    /// <summary>Optional: shown at the top of the page and on the strip (none: no header, "Page 2" on the strip).</summary>
    public string Name { get; set; } = "";
    public int Columns { get; set; } = 4;
    public int Rows { get; set; } = 3;

    /// <summary>By cell, left to right then down (0 = top left).</summary>
    public Dictionary<int, TouchButton> Buttons { get; set; } = new();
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
                        p.Normalize();
                        // System's inputs were all joystick buttons before 4.32.0m: nothing now
                        if (p.IsSystem && p.Inputs.Count > 0) { p.Inputs.Clear(); Save(p); }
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
        // the System profile, first unless it's been moved
        if (!list.Any(p => p.IsSystem))
        {
            var sys = new BoxProfile { Name = SystemName, Order = list.Min(p => p.Order) - 1, KnobIcon = "cog" }.Normalize();
            Save(sys);
            list.Add(sys);
        }
        return Sort(list);
    }

    /// <summary>In the user's order (then by name, for profiles from before 4.29.1b, all 0).</summary>
    public static List<BoxProfile> Sort(IEnumerable<BoxProfile> list) =>
        list.OrderBy(p => p.Order).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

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
