using DaisysApp.Controllers;

namespace DaisysApp.Applets.GameDevices;

/// <summary>Pretend devices moving by themselves, one of each type, for trying the tab on a PC with none
/// (DAISYSAPP_FAKE_CONTROLLER=1).</summary>
internal static class FakeDevices
{
    public static bool On => GameControllers.Fake;

    /// <summary>Only the pretend ones on the list, on a PC with real ones (DAISYSAPP_FAKE_ONLY=1 as well).</summary>
    public static bool Only { get; } = On && Environment.GetEnvironmentVariable("DAISYSAPP_FAKE_ONLY") == "1";

    private static readonly (string Name, int Pid, int Axes, int Buttons, int Povs)[] Table =
    {
        ("Test Pedals", 0xFA01, 3, 0, 0), ("Test Wheel", 0xFA02, 1, 24, 1), ("Test TPR Rudder", 0xFA03, 3, 0, 0), ("Test Xbox Controller", 0xFA04, 5, 10, 1),
        ("Test Stick", 0xFA05, 4, 12, 1), ("Test Throttle", 0xFA06, 3, 16, 0), ("Test G29 Driving", 0xFA07, 4, 24, 1), ("Test Shifter", 0xFA08, 0, 8, 0),
        ("Test Handbrake", 0xFA09, 1, 0, 0), ("Test Yoke", 0xFA0A, 3, 8, 1), ("Test HOTAS", 0xFA0B, 5, 20, 1), ("Test Button Box", 0xFA0C, 0, 32, 2),
        ("Test Sequential Shifter", 0xFA0D, 0, 2, 0),
    };

    private static readonly Dictionary<Guid, int> moved = new();

    /// <summary>What a real device gets from <see cref="JoyOrder"/>.</summary>
    public static void Move(Guid instance, int id) => moved[instance] = id;

    private static List<Guid> order = new();

    /// <summary>These in this order, after the rest: what <see cref="ReorderTask"/> does to real ones.</summary>
    public static void Reorder(List<Guid> wanted) => order = wanted;

    /// <summary>Said to have their parts mixed up, until reordered (DAISYSAPP_FAKE_MIXED: their keys).</summary>
    public static HashSet<string> Mixed => order.Count > 0 ? new() : (Environment.GetEnvironmentVariable("DAISYSAPP_FAKE_MIXED") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    /// <summary>Programs said to have been closed (DAISYSAPP_FAKE_CLOSED: their files).</summary>
    public static void Closed(List<ClosedProgram> into)
    {
        foreach (var path in (Environment.GetEnvironmentVariable("DAISYSAPP_FAKE_CLOSED") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            into.Add(new(System.IO.Path.GetFileNameWithoutExtension(path), path, "", System.IO.Path.GetDirectoryName(path) ?? "", false,
                path.Contains("Service") ? ClosedProgram.Not.Service : ClosedProgram.Not.None));
    }

    public static List<ControllerInfo> List() => Made().OrderBy(c => order.IndexOf(c.Instance)).ToList();

    private static List<ControllerInfo> Made() => Table.Select((t, i) =>
        new ControllerInfo(new Guid($"6a1c0de0-0000-4000-8000-00000000{t.Pid:x4}"), Guid.Empty, t.Name, 0x1209, t.Pid, 1, 4, t.Buttons, t.Povs,
            Enumerable.Range(0, 8).Select(a => a < t.Axes).ToArray()) { JoystickId = moved.GetValueOrDefault(new Guid($"6a1c0de0-0000-4000-8000-00000000{t.Pid:x4}"), i), ForceFeedback = i == 1 }).ToList();

    public static bool Is(ControllerInfo c) => c.Vid == 0x1209 && c.Pid is >= 0xFA01 and <= 0xFA0D;

    public static void Read(ControllerInfo c, ControllerState s)
    {
        double t = Environment.TickCount64 / 1000.0;
        for (int i = 0; i < 8; i++) s.Axes[i] = c.HasAxis[i] ? 0.5 + 0.5 * Math.Sin(t * (0.7 + 0.31 * i) + i) : double.NaN;
        int step = (int)(t / 1.5);
        for (int i = 0; i < c.Buttons; i++) s.Buttons[i] = i == step % c.Buttons && (int)(t / 0.75) % 2 == 0;
        if (c.Povs > 0) s.Povs[0] = step % 3 == 0 ? step % 8 * 4500 : -1;
    }
}
