using System.Windows;

namespace DaisysApp.Shared.Hotkeys;

/// <summary>
/// (Core 0.74) The button box's inputs straight from its module (Gaming → ButtonBox), bindable as shortcuts: a binding's
/// value <c>"ButtonBox Knob1Right"</c> (<see cref="Value"/>) is pressed when the box says so, with no joystick button or
/// key in between. <see cref="ShortcutBox"/> takes one while it's listening (its ButtonBox only box picks nothing
/// else); <see cref="Hotkeys"/> does the binding; the box's module skips its own action for an input that's linked
/// (<see cref="Linked"/>) and shows what it's linked to (<see cref="LinksOf"/>). Since Core 0.79 a value is for one of the
/// box's profiles (<see cref="Profile"/>, the one in use when it was picked): "ButtonBox Knob1Right @Forza".
/// </summary>
public static class BoxInputs
{
    public const string Prefix = "ButtonBox ";

    /// <summary>(Core 0.79) Between an input and its profile in a value: "ButtonBox Knob1Right @Forza".</summary>
    public const string ProfileMark = " @";

    /// <summary>A binding's value that's one of the box's inputs.</summary>
    public static bool Is(string? value) => value != null && value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// (Core 0.79) The box's profile in use ("Forza"), set by the box's module (on any thread). A box input picked in a
    /// shortcut window is bound in it only (<see cref="Value"/>), and acts only while it's in use: another profile has
    /// its own bindings, or none. Changing it raises <see cref="LinksChanged"/>.
    /// </summary>
    public static string? Profile
    {
        get => profile;
        set
        {
            value = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (string.Equals(profile, value, StringComparison.Ordinal)) return;
            profile = value;
            Relink();
            // (bindings from before 0.79, for every profile: given to this one)
            Application.Current?.Dispatcher.BeginInvoke(Hotkeys.MarkDirty);
        }
    }
    private static volatile string? profile;

    /// <summary>The value for an input in the profile in use ("Knob1Right" → "ButtonBox Knob1Right @Forza").</summary>
    public static string Value(string input) => Value(input, Profile);

    /// <summary>(Core 0.79) The value for an input in a profile (null: every profile, as before 0.79).</summary>
    public static string Value(string input, string? profile) => Prefix + input + (string.IsNullOrWhiteSpace(profile) ? "" : ProfileMark + profile.Trim());

    /// <summary>The input of a value ("Knob1Right"), or null: not one of the box's.</summary>
    public static string? InputOf(string? value)
    {
        if (!Is(value)) return null;
        string rest = value![Prefix.Length..];
        int at = rest.IndexOf(ProfileMark, StringComparison.Ordinal);
        return (at < 0 ? rest : rest[..at]).Trim();
    }

    /// <summary>(Core 0.79) The profile of a value ("Forza"), or null: every profile (from before 0.79) or not the box's.</summary>
    public static string? ProfileOf(string? value)
    {
        if (!Is(value)) return null;
        int at = value!.IndexOf(ProfileMark, Prefix.Length, StringComparison.Ordinal);
        return at < 0 ? null : value[(at + ProfileMark.Length)..].Trim() is { Length: > 0 } p ? p : null;
    }

    /// <summary>(Core 0.79) The value is for <paramref name="profile"/> (one with no profile is for every one).</summary>
    public static bool InProfile(string? value, string? profile) =>
        Is(value) && (ProfileOf(value) is not { } p || string.Equals(p, profile, StringComparison.OrdinalIgnoreCase));

    /// <summary>Names an input in words ("Knob 1 — Turn right"), set by the box's module.</summary>
    public static Func<string, string>? Names { get; set; }

    /// <summary>The box's module is there (and so can be listened to).</summary>
    public static bool Provided { get; set; }

    /// <summary>The box's own joystick (its USB name, "ButtonBox"): ignored while a shortcut's being picked, so its
    /// input is taken as itself, not as the joystick button the box also presses.</summary>
    public static string? JoystickName { get; set; }

    /// <summary>"ButtonBox Knob 1 — Turn right (Forza)".</summary>
    public static string Describe(string value) =>
        InputOf(value) is { } i ? "ButtonBox " + (Names?.Invoke(i) ?? i) + (ProfileOf(value) is { } p ? $" ({p})" : "") : value;

    /// <summary>An input pressed and let go (the value, in the profile in use), on the UI thread.</summary>
    public static event Action<string>? Pressed;
    public static event Action<string>? Released;

    /// <summary>From the box's module, on any thread: an input went down or up (in the profile in use).</summary>
    public static void Raise(string input, bool down)
    {
        var app = Application.Current;
        if (app == null) return;
        string v = Value(input);
        app.Dispatcher.BeginInvoke(() => (down ? Pressed : Released)?.Invoke(v));
    }

    // every bound value (all profiles), and the inputs linked in the profile in use
    private static volatile string[] values = Array.Empty<string>();
    private static volatile HashSet<string> linked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The input is bound to something in the profile in use (on any thread): the box's module leaves it to that.</summary>
    public static bool Linked(string input) => linked.Contains(input);

    /// <summary>Which inputs are linked changed, by a binding or the profile in use (on the UI thread).</summary>
    public static event Action? LinksChanged;

    internal static void SetLinked(IEnumerable<string> bound)
    {
        values = bound.Where(Is).ToArray();
        Relink();
    }

    private static void Relink()
    {
        string? now = Profile;
        var set = new HashSet<string>(values.Where(v => InProfile(v, now)).Select(InputOf).OfType<string>(), StringComparer.OrdinalIgnoreCase);
        if (set.SetEquals(linked)) return;
        linked = set;
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess()) d.BeginInvoke(() => LinksChanged?.Invoke());
        else LinksChanged?.Invoke();
    }

    /// <summary>The bindings on an input ("Knob1Right") in the profile in use, on the UI thread.</summary>
    public static IReadOnlyList<Hotkey> LinksOf(string input) => LinksOf(input, Profile);

    /// <summary>(Core 0.79) The bindings on an input in a profile, on the UI thread.</summary>
    public static IReadOnlyList<Hotkey> LinksOf(string input, string? profile) =>
        Hotkeys.All.Where(h => ValuesOf(h, input, profile).Any()).ToList();

    /// <summary>(Core 0.79) A binding's values (its value and extras) on an input in a profile.</summary>
    public static IEnumerable<string> ValuesOf(Hotkey h, string input, string? profile) =>
        h.Values.Where(v => InProfile(v, profile) && string.Equals(InputOf(v), input, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>(Core 0.79) Unlinks an input in a profile from a binding: only that profile's value goes (its other
    /// values, other profiles' included, stay).</summary>
    public static void Unlink(Hotkey h, string input, string? profile)
    {
        foreach (var v in ValuesOf(h, input, profile)) h.Unbind(v);
    }

    /// <summary>(Core 0.79) Links an input in a profile to a binding (its value if it has none, else one more extra),
    /// unless it's linked already: the button box's Copy / Paste of a control.</summary>
    public static void Link(Hotkey h, string input, string? profile)
    {
        string v = Value(input, profile);
        if (h.Values.Any(x => string.Equals(x, v, StringComparison.OrdinalIgnoreCase))) return;
        if (h.Value == null) h.Bind(v); else h.BindExtra(h.Extras.Count, v);
    }

    /// <summary>(Core 0.79) A profile was renamed: its bindings follow it.</summary>
    public static void RenameProfile(string from, string to) =>
        Hotkeys.RenameValues(v => Is(v) && string.Equals(ProfileOf(v), from, StringComparison.OrdinalIgnoreCase) ? Value(InputOf(v)!, to) : null, "follows its profile:");

    /// <summary>(Core 0.79) A profile was deleted: its bindings go (other profiles' stay).</summary>
    public static void DropProfile(string name)
    {
        foreach (var h in Hotkeys.All)
            foreach (var v in h.Values.Where(v => Is(v) && string.Equals(ProfileOf(v), name, StringComparison.OrdinalIgnoreCase)).ToList())
                h.Unbind(v);
    }

    /// <summary>A value from before 0.79 (every profile) given to the profile in use, or null.</summary>
    internal static string? Upgrade(string value) =>
        Is(value) && ProfileOf(value) == null && Profile is { } p ? Value(InputOf(value)!, p) : null;
}
