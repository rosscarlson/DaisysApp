using DaisysApp.Settings;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.1c, Core 0.71) The texts the <see cref="StatusOverlay"/> has shown, each with the user's own in its place
/// if there's one (the list in the overlay's card, <see cref="StatusTextsView"/>). A text is kept under what it belongs
/// to: a shortcut's action under its key, a button under its device, so two devices' Button 5 are two entries. Saved in
/// %APPDATA%\DaisysApp\StatusTexts.json. On the UI thread.
/// </summary>
internal static class StatusTexts
{
    private const string FileName = "StatusTexts";
    /// <summary>More than this: the oldest ones not edited are forgotten.</summary>
    private const int Most = 400;
    private static StatusTextList? list;

    private static StatusTextList List => list ??= JsonStore.Load<StatusTextList>(FileName);

    /// <summary>Raised when a text is added or edited.</summary>
    public static event Action? Changed;

    /// <summary>The user's text for <paramref name="name"/>, else itself; one not shown before is added to the list.</summary>
    public static string Named(string name, string? under, string? id)
    {
        if (string.IsNullOrWhiteSpace(name)) return name;
        id ??= under;
        var t = List.Texts.Find(x => x.Name == name && x.Id == id);
        if (t != null && t.Under == under) return t.Text ?? name;
        // (its device renamed: all of that device's)
        foreach (var x in List.Texts) if (id != null && x.Id == id) x.Under = under;
        if (t == null)
        {
            List.Texts.Add(t = new StatusText { Name = name, Under = under, Id = id });
            for (int i = 0; List.Texts.Count > Most && i < List.Texts.Count - 1;)
                if (List.Texts[i].Text == null) List.Texts.RemoveAt(i); else i++;
        }
        JsonStore.Save(FileName, List);
        Changed?.Invoke();
        return t.Text ?? name;
    }

    /// <summary>The user's own text for it; empty or its own name: back to its name.</summary>
    public static void Edit(StatusText t, string? text)
    {
        text = text?.Trim();
        t.Text = string.IsNullOrEmpty(text) || text == t.Name ? null : text;
        JsonStore.Save(FileName, List);
        Changed?.Invoke();
    }

    /// <summary>The list as it's shown: what was seen last first, each followed by the texts under it.</summary>
    public static List<(StatusText Text, bool Inner)> Shown()
    {
        var rows = new List<(StatusText, bool)>();
        foreach (var g in List.Texts.AsEnumerable().Reverse().GroupBy(t => t.Under ?? t.Name))
        {
            var own = g.Where(t => t.Under == null).ToList();
            rows.AddRange(own.Select(t => (t, false)));
            rows.AddRange(g.Where(t => t.Under != null).Select(t => (t, own.Count > 0)));
        }
        return rows;
    }
}

/// <summary>A text the overlay has shown.</summary>
public sealed class StatusText
{
    /// <summary>As the app says it ("Volume", "Button 5").</summary>
    public string Name { get; set; } = "";
    /// <summary>The user's, shown in its place; null: none.</summary>
    public string? Text { get; set; }
    /// <summary>The text it's shown under, as the app says it (a device's name, a shortcut's key); null: one of its own.</summary>
    public string? Under { get; set; }
    /// <summary>What <see cref="Under"/> is, when its name can change (a device's key); else the same.</summary>
    public string? Id { get; set; }
}

/// <summary>StatusTexts.json.</summary>
public sealed class StatusTextList
{
    /// <summary>In the order first shown.</summary>
    public List<StatusText> Texts { get; set; } = new();
}
