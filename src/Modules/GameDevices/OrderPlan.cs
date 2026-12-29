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
