using System.Text.RegularExpressions;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.SimEffects.BassShaker;

/// <summary>
/// Windows can give a playback device a new id (and a number in its name: "Speakers (2- USB Audio)") after a restart
/// or a different USB port, which left a device's entry *Not connected*. An entry whose id isn't among the devices
/// plugged in is found again by its <see cref="ShakerDevice.Hardware"/> name: the same name first, then the same
/// name without Windows' number, then the name before its brackets ("Speakers"), when only one device has it; an entry keeps its key, so its effects' levels and its shortcuts stay with it.
/// </summary>
internal static partial class HardwareMatch
{
    /// <summary>Entries moved onto the devices plugged in, where one has their device's name; true if any moved.</summary>
    public static bool Relink(IList<ShakerDevice> entries, IReadOnlyList<DeviceInfo> active)
    {
        bool moved = false;
        var ids = active.Select(a => a.Id).ToHashSet();
        // (an entry whose device is there: its name kept up to date)
        foreach (var d in entries)
            if (active.FirstOrDefault(a => a.Id == d.DeviceId) is { } a && a.Name != d.Hardware)
            {
                if (d.Name == d.Hardware) d.Name = a.Name;
                d.Hardware = a.Name;
                moved = true;
            }
        // the entries of one device (Left and Right) move together
        foreach (var group in entries.Where(d => !ids.Contains(d.DeviceId)).GroupBy(d => d.DeviceId).ToList())
        {
            var first = group.First();
            if (first.Hardware.Length == 0) continue;
            var taken = entries.Select(d => d.DeviceId).ToHashSet();
            var free = active.Where(a => !taken.Contains(a.Id)).ToList();
            var found = free.Where(a => a.Name == first.Hardware).ToList();
            if (found.Count == 0) found = free.Where(a => Plain(a.Name) == Plain(first.Hardware)).ToList();
            if (found.Count == 0) found = free.Where(a => Short(a.Name) == Short(first.Hardware)).ToList();
            if (found.Count != 1) continue;
            var to = found[0];
            var was = first.Name;
            foreach (var d in group) Move(d, to.Id, to.Name);
            Logging.Log.Here.Info($"Shaker: {was} found again as {to.Name} (Windows gave it a new id)");
            moved = true;
        }
        return moved;
    }

    /// <summary>The entry plays on this device (picked as its Hardware, or found again).</summary>
    public static void Move(ShakerDevice d, string id, string name)
    {
        if (d.Name == d.Hardware) d.Name = name;
        d.DeviceId = id;
        d.Hardware = name;
    }

    /// <summary>A device's name without the number Windows puts in front of a second one of a kind.</summary>
    private static string Plain(string name) => Number().Replace(name, "$1").Trim().ToLowerInvariant();

    /// <summary>The name before its brackets (the device without its driver's name).</summary>
    private static string Short(string name)
    {
        name = Plain(name);
        int at = name.IndexOf(" (", StringComparison.Ordinal);
        return at > 0 ? name[..at] : name;
    }

    [GeneratedRegex(@"(^|\()\d+\s*-\s*")]
    private static partial Regex Number();
}
