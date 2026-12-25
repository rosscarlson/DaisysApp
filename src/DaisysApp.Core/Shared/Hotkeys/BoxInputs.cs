using System.Windows;

namespace DaisysApp.Shared.Hotkeys;

/// <summary>
/// (Core 0.74) The button box's inputs straight from its module (Gaming → ButtonBox), bindable as shortcuts: a binding's
/// value <c>"ButtonBox Knob1Right"</c> (<see cref="Value"/>) is pressed when the box says so, with no joystick button or
/// key in between. <see cref="ShortcutBox"/> takes one while it's listening (its ButtonBox only box picks nothing
/// else); <see cref="Hotkeys"/> does the binding; the box's module skips its own action for an input that's linked
/// (<see cref="Linked"/>) and shows what it's linked to (<see cref="LinksOf"/>).
/// </summary>
public static class BoxInputs
{
    public const string Prefix = "ButtonBox ";

    /// <summary>A binding's value that's one of the box's inputs.</summary>
    public static bool Is(string? value) => value != null && value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>The value for an input ("Knob1Right" → "ButtonBox Knob1Right").</summary>
    public static string Value(string input) => Prefix + input;

    /// <summary>The input of a value ("Knob1Right"), or null: not one of the box's.</summary>
    public static string? InputOf(string? value) => Is(value) ? value![Prefix.Length..].Trim() : null;

    /// <summary>Names an input in words ("Knob 1 — Turn right"), set by the box's module.</summary>
    public static Func<string, string>? Names { get; set; }

    /// <summary>The box's module is there (and so can be listened to).</summary>
    public static bool Provided { get; set; }

    /// <summary>The box's own joystick (its USB name, "ButtonBox"): ignored while a shortcut's being picked, so its
    /// input is taken as itself, not as the joystick button the box also presses.</summary>
    public static string? JoystickName { get; set; }

    /// <summary>"ButtonBox Knob 1 — Turn right".</summary>
    public static string Describe(string value) => InputOf(value) is { } i ? "ButtonBox " + (Names?.Invoke(i) ?? i) : value;

    /// <summary>An input pressed and let go (the value), on the UI thread.</summary>
    public static event Action<string>? Pressed;
    public static event Action<string>? Released;

    /// <summary>From the box's module, on any thread: an input went down or up.</summary>
    public static void Raise(string input, bool down)
    {
        var app = Application.Current;
        if (app == null) return;
        string v = Value(input);
        app.Dispatcher.BeginInvoke(() => (down ? Pressed : Released)?.Invoke(v));
    }

    private static volatile HashSet<string> linked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The input is bound to something now (on any thread): the box's module leaves it to that.</summary>
    public static bool Linked(string input) => linked.Contains(input);

    /// <summary>Which inputs are linked changed (on the UI thread).</summary>
    public static event Action? LinksChanged;

    internal static void SetLinked(IEnumerable<string> inputs)
    {
        var now = new HashSet<string>(inputs, StringComparer.OrdinalIgnoreCase);
        if (now.SetEquals(linked)) return;
        linked = now;
        LinksChanged?.Invoke();
    }

    /// <summary>The bindings on an input ("Knob1Right"), on the UI thread.</summary>
    public static IReadOnlyList<Hotkey> LinksOf(string input) =>
        Hotkeys.All.Where(h => h.Value is { } v && string.Equals(InputOf(v), input, StringComparison.OrdinalIgnoreCase)).ToList();
}
