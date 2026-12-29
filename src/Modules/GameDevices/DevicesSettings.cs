using DaisysApp.Settings;
using DaisysApp.Shared.Widgets;

namespace DaisysApp.Applets.GameDevices;

/// <summary>A device's widget until 4.31.1a: where it was, and whether it was made.</summary>
public sealed class DeviceWidgetPlace : IWidgetPlace
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Opacity { get; set; } = 1;
    public bool Topmost { get; set; } = true;
    public bool ClickThrough { get; set; }
    public bool Show { get; set; }
}

/// <summary>A device seen on this PC, plugged in or not: what the user has set for it.</summary>
public sealed class KnownDevice
{
    /// <summary>Its DirectInput instance. Windows makes a new one when a device moves to another USB port, so a new
    /// instance with the VID and PID of a device not plugged in is taken for that device (<see cref="DevicesHub"/>).</summary>
    public string Key { get; set; } = "";
    public int Vid { get; set; }
    public int Pid { get; set; }
    /// <summary>The name Windows gives it.</summary>
    public string WindowsName { get; set; } = "";
    /// <summary>The user's name for it (null: Windows').</summary>
    public string? Name { get; set; }
    /// <summary>The type picked (null: as detected).</summary>
    public DeviceKind? Kind { get; set; }
    /// <summary>Roles the user put on an axis: role id → axis (0–7), -1 for none.</summary>
    public Dictionary<string, int> Roles { get; set; } = new();
    /// <summary>Axes drawn the other way up.</summary>
    public HashSet<int> Inverted { get; set; } = new();
    /// <summary>The button (0 first) that's first gear, or a sequential shifter's up (null: the type's usual).</summary>
    public int? FirstGear { get; set; }
    /// <summary>The buttons it really has, of the ones Windows says (null: all of them).</summary>
    public int? ButtonCount { get; set; }
    /// <summary>Its Device Widget until 4.31.1a (read once: one shown turns <see cref="DevicesSettings.InputsOnStatus"/> on).</summary>
    public DeviceWidgetPlace? Activity { get; set; }
    /// <summary>Alert on Change: off, it has no alerts of its own (missing, new, moved) and isn't counted in the others'
    /// order; the others still alert if their numbers change.</summary>
    public bool Alert { get; set; } = true;
    /// <summary>The order of its parts in Windows' list ("3 1 2") accepted with Update or Save as Profile (null: their own).
    /// Every profile's: Windows has one list.</summary>
    public string? Parts { get; set; }
}

/// <summary>A device's place in a profile.</summary>
public sealed class NormalSlot
{
    public string Key { get; set; } = "";
    /// <summary>Its joystick number, from 1 (null: it has none).</summary>
    public int? Number { get; set; }
    /// <summary>Its place in DirectInput's list, from 1.</summary>
    public int Position { get; set; }
}

/// <summary>A set of devices and their order that's known and fine (4.29.0; one "Normal" before): when what's plugged in
/// matches one, it's the profile in use and nothing alerts.</summary>
public sealed class DeviceProfile
{
    public string Name { get; set; } = "";
    public List<NormalSlot> Slots { get; set; } = new();
}

/// <summary>Something that differs from the profile in use. An order change stays until a profile is saved, even if the order goes back;
/// a device missing or new goes by itself when that's over. All go when what's plugged in matches a profile.</summary>
public sealed class DeviceAlert
{
    public string Id { get; set; } = "";
    public string Key { get; set; } = "";
    public DateTime When { get; set; }
    public string Text { get; set; } = "";
    /// <summary>The order changed (red, and stays), not a device missing or new.</summary>
    public bool Order { get; set; }
}

/// <summary>Saved in %APPDATA%\DaisysApp\GameDevices.json.</summary>
public sealed class DevicesSettings
{
    private const string FileName = "GameDevices";

    /// <summary>The device showing (its key).</summary>
    public string? Selected { get; set; }
    public List<KnownDevice> Known { get; set; } = new();
    /// <summary>The known sets of devices and their order; the first made from what's plugged in the first time.</summary>
    public List<DeviceProfile> Profiles { get; set; } = new();
    /// <summary>The profile in use (its name): the last one matched or saved; what's compared with when none matches.</summary>
    public string? Profile { get; set; }
    /// <summary>Before 4.29.0: the one normal order, made a profile called Normal when loaded.</summary>
    public List<NormalSlot>? Normal { get; set; }
    public bool NormalSet { get; set; }
    public List<DeviceAlert> Alerts { get; set; } = new();
    /// <summary>The blocks left open.</summary>
    public HashSet<string> Expanded { get; set; } = new();
    /// <summary>Every device's inputs on Core's Status overlay (the button by Refresh; since 4.31.1a, the Device Widgets'
    /// place).</summary>
    public bool InputsOnStatus { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public DeviceProfile? Active => Profiles.FirstOrDefault(p => p.Name == Profile);

    public static DevicesSettings Load()
    {
        var s = JsonStore.Load<DevicesSettings>(FileName);
        if (s.Normal != null && s.Profiles.Count == 0 && s.NormalSet)
        {
            s.Profiles.Add(new DeviceProfile { Name = "Normal", Slots = s.Normal });
            s.Profile = "Normal";
        }
        s.Normal = null;
        return s;
    }
    public void Save() => JsonStore.Save(FileName, this);
}
