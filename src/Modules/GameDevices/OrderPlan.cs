namespace DaisysApp.Applets.GameDevices;

/// <summary>Two orders of the same devices compared, and how to get from one to the other.</summary>
internal static class OrderPlan
{
    /// <summary>
    /// The devices that moved: the fewest that, taken out, leave the rest in the order they were (one device going from
    /// the middle to the end moves every place after it, but only it moved). Both lists have the same devices.
    /// </summary>
    public static HashSet<string> Moved(IReadOnlyList<string> was, IReadOnlyList<string> now)
    {
        var place = now.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        int n = was.Count;
        var length = new int[n];
        var before = new int[n];
        int best = -1;
        for (int i = 0; i < n; i++)
        {
            length[i] = 1;
            before[i] = -1;
            for (int j = 0; j < i; j++)
                if (place[was[j]] < place[was[i]] && length[j] + 1 > length[i]) { length[i] = length[j] + 1; before[i] = j; }
            if (best < 0 || length[i] > length[best]) best = i;
        }
        var moved = was.ToHashSet();
        for (int i = best; i >= 0; i = before[i]) moved.Remove(was[i]);
        return moved;
    }

    /// <summary>The devices to send to the end of the list, one after another, for it to be in the order wanted (all
    /// Windows offers: a device made anew goes last). Ones in only one of the lists are left out.</summary>
    public static List<string> ToEnd(IReadOnlyList<string> wanted, IReadOnlyList<string> now)
    {
        var place = now.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i, StringComparer.OrdinalIgnoreCase);
        var both = wanted.Where(place.ContainsKey).ToList();
        int keep = 0;
        while (keep < both.Count && (keep == 0 || place[both[keep]] > place[both[keep - 1]])) keep++;
        return both.Skip(keep).ToList();
    }

    /// <summary>
    /// The devices wanted (HID instance ids) with every other part of them in <paramref name="now"/>, Windows' whole HID
    /// list. DirectInput gives the ids games know a device by (its instances) to the devices of one VID and PID in the
    /// list's order, also to parts that aren't controllers (a Fanatec wheel is three: Col01 the wheel, Col02, Col03): moved
    /// without them, the wheel gets another's id. So a device's collections go in their own order, and any other part keeps
    /// its place after the one it follows. <paramref name="kept"/>: the order accepted for a device's collections
    /// (<see cref="Parts"/>, by the path of any of them) instead of their own.
    /// </summary>
    public static List<string> WithParts(IReadOnlyList<string> wanted, IReadOnlyList<string> now, IReadOnlyDictionary<string, string> kept)
    {
        var rank = Ranks(kept);
        var all = wanted.ToList();
        // each device's collections in their own order, in the places they have between them
        foreach (var g in all.Select((p, i) => (Path: p, At: i, C: Collection(p))).Where(x => x.C != null).GroupBy(x => x.C!.Value.Device).ToList())
            foreach (var (at, path) in g.Select(x => x.At).Zip(g.OrderBy(x => rank(x.C!.Value)).Select(x => x.Path)).ToList()) all[at] = path;
        var products = wanted.Select(Product).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var others = now.Where(p => products.Contains(Product(p)) && !wanted.Contains(p, StringComparer.OrdinalIgnoreCase)).ToList();
        // its other collections beside them
        foreach (var p in others.OrderBy(p => Collection(p) is { } c ? rank(c) : -1).ToList())
        {
            if (Collection(p) is not { } c) continue;
            bool Sibling(string x) => Collection(x) is { } o && o.Device == c.Device;
            int at = all.FindLastIndex(x => Sibling(x) && rank(Collection(x)!.Value) < rank(c)) + 1;
            if (at == 0) at = all.FindIndex(Sibling);
            if (at < 0) continue;
            all.Insert(at, p);
            others.Remove(p);
        }
        // the rest where they are among the devices of their VID and PID
        foreach (var p in others)
        {
            int at = -1;
            for (int j = now.ToList().IndexOf(p) - 1; at < 0 && j >= 0; j--)
                if (Product(now[j]).Equals(Product(p), StringComparison.OrdinalIgnoreCase)) at = all.FindIndex(x => x.Equals(now[j], StringComparison.OrdinalIgnoreCase));
            all.Insert(at >= 0 ? at + 1 : all.FindIndex(x => Product(x).Equals(Product(p), StringComparison.OrdinalIgnoreCase)), p);
        }
        return all;
    }

    /// <summary>The ones among these devices whose collections aren't in their own order in Windows' HID list, or the one
    /// accepted for them (<paramref name="kept"/>, as for <see cref="WithParts"/>).</summary>
    public static HashSet<string> Mixed(IEnumerable<string> devices, IReadOnlyList<string> now, IReadOnlyDictionary<string, string> kept)
    {
        var rank = Ranks(kept);
        var wrong = now.Select(Collection).OfType<(string Device, int Number)>().GroupBy(c => c.Device)
            .Where(g => g.Zip(g.Skip(1)).Any(x => rank(x.First) > rank(x.Second))).Select(g => g.Key).ToHashSet();
        return devices.Where(d => Collection(d) is { } c && wrong.Contains(c.Device)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>These are in the order wanted, none with its parts mixed up: nothing has to move.</summary>
    public static bool InPlace(IReadOnlyList<string> wanted, IReadOnlyList<string> now, IReadOnlyDictionary<string, string> kept) =>
        ToEnd(wanted, now).Count == 0 && Mixed(wanted, now, kept).Count == 0;

    /// <summary>The order Windows' HID list has a device's collections in ("3 1 2"), or null when it's their own.</summary>
    public static string? Parts(string device, IReadOnlyList<string> now)
    {
        if (Collection(device) is not { } d) return null;
        var numbers = now.Select(Collection).OfType<(string Device, int Number)>().Where(c => c.Device == d.Device).Select(c => c.Number).ToList();
        return numbers.SequenceEqual(numbers.Order()) ? null : string.Join(" ", numbers);
    }

    /// <summary>A collection's place among its device's: in the order accepted, or its number (one that order hasn't: after).</summary>
    private static Func<(string Device, int Number), int> Ranks(IReadOnlyDictionary<string, string> kept)
    {
        var orders = new Dictionary<string, List<int>>();
        foreach (var (path, parts) in kept)
            if (Collection(path) is { } c) orders[c.Device] = parts.Split(' ').Select(int.Parse).ToList();
        return c => !orders.TryGetValue(c.Device, out var o) ? c.Number : o.IndexOf(c.Number) is >= 0 and var i ? i : o.Count + c.Number;
    }

    private static string Product(string id) =>
        System.Text.RegularExpressions.Regex.Match(id, @"^HID\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}", System.Text.RegularExpressions.RegexOptions.IgnoreCase) is { Success: true } m ? m.Value : id;

    /// <summary>HID\VID_0EB7&amp;PID_0004&amp;Col01\7&amp;3195032b&amp;1&amp;0000: the device it's a collection of, and which.</summary>
    private static (string Device, int Number)? Collection(string id)
    {
        var m = System.Text.RegularExpressions.Regex.Match(id, @"^(.+)&Col([0-9A-F]+)(\\.+)&[0-9A-F]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success ? ((m.Groups[1].Value + m.Groups[3].Value).ToUpperInvariant(), Convert.ToInt32(m.Groups[2].Value, 16)) : null;
    }

    /// <summary>
    /// The joystick number each device is to have: a profile's for its devices, and the others keep theirs unless one of
    /// those takes it (then the lowest free).
    /// </summary>
    public static Dictionary<string, int> Numbers(IReadOnlyDictionary<string, int> profile, IEnumerable<(string Key, int Number)> now)
    {
        var here = now.OrderBy(d => d.Number).ToList();
        var result = here.Where(d => profile.ContainsKey(d.Key)).ToDictionary(d => d.Key, d => profile[d.Key]);
        var used = result.Values.ToHashSet();
        var others = here.Where(d => !profile.ContainsKey(d.Key)).ToList();
        foreach (var d in others.Where(d => used.Add(d.Number)).ToList()) { result[d.Key] = d.Number; others.Remove(d); }
        foreach (var d in others)
            if (Enumerable.Range(1, 16).FirstOrDefault(n => !used.Contains(n)) is > 0 and var free) { used.Add(free); result[d.Key] = free; }
        return result;
    }
}
