namespace DaisysApp.Applets.ButtonBox;

public enum ControlKind { Button, Toggle, Knob }

/// <summary>One thing a control does that can be assigned: a button's press, a toggle's up, a knob's turn left…
/// <see cref="Id"/> is what the box sends and what profiles key on.</summary>
public sealed record BoxInput(string Id, string Part);

/// <summary>One control on the box's face.</summary>
public sealed record BoxControl(string Id, ControlKind Kind, int Number, BoxInput[] Inputs)
{
    public string Name => Kind switch
    {
        // (the push buttons under the screen: "Page 2" from 4.33.0c to 4.35.1p, when each showed its page)
        ControlKind.Button => F("Button {0}", Number),
        ControlKind.Toggle => F("Switch {0}", Number),
        _ => F("Knob {0}", Number),
    };
}

/// <summary>
/// The box's face, top to bottom (the Blender plate): the touchscreen, a row of 4 push buttons, 2 rows of 4
/// momentary toggles (up, centre, down), 2 rows of 4 encoders (turn left, turn right, press), and the round knob
/// display. Input ids: <c>Button1</c>; <c>Toggle1Up</c>, <c>Toggle1Down</c>; <c>Knob1Left</c>, <c>Knob1Right</c>,
/// <c>Knob1Press</c>.
/// </summary>
public static class BoxLayout
{
    public const int Columns = 4, Buttons = 4, Toggles = 8, Knobs = 8;

    public static readonly IReadOnlyList<BoxControl> Controls = Make();

    /// <summary>Every input, in the order of the face (its place is its joystick button in the Default profile).</summary>
    public static readonly IReadOnlyList<BoxInput> Inputs = Controls.SelectMany(c => c.Inputs).ToList();

    private static List<BoxControl> Make()
    {
        var list = new List<BoxControl>();
        for (int i = 1; i <= Buttons; i++)
            list.Add(new($"Button{i}", ControlKind.Button, i, new[] { new BoxInput($"Button{i}", "Press") }));
        for (int i = 1; i <= Toggles; i++)
            list.Add(new($"Toggle{i}", ControlKind.Toggle, i, new[] { new BoxInput($"Toggle{i}Up", "Up"), new BoxInput($"Toggle{i}Down", "Down") }));
        for (int i = 1; i <= Knobs; i++)
            list.Add(new($"Knob{i}", ControlKind.Knob, i,
                new[] { new BoxInput($"Knob{i}Left", "Left"), new BoxInput($"Knob{i}Right", "Right"), new BoxInput($"Knob{i}Press", "Press") }));
        return list;
    }

    public static BoxControl? ControlOf(string inputId) => Controls.FirstOrDefault(c => c.Inputs.Any(i => i.Id == inputId));

    /// <summary>A knob's turn: one detent comes as a pulse (pressed for a moment), not a hold.</summary>
    public static bool IsTurn(string inputId) => inputId.StartsWith("Knob") && (inputId.EndsWith("Left") || inputId.EndsWith("Right"));

    /// <summary>The part's words: "Press", "Up", "Turn left"…</summary>
    public static string PartName(BoxInput i) => i.Part switch
    {
        "Up" => T("Up"),
        "Down" => T("Down"),
        "Left" => T("Turn left"),
        "Right" => T("Turn right"),
        _ => T("Press"),
    };

    public static string Describe(string inputId) =>
        ControlOf(inputId) is { } c ? F("{0} — {1}", c.Name, PartName(c.Inputs.First(i => i.Id == inputId))) : inputId;
}
