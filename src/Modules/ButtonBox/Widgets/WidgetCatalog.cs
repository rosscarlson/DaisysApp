namespace DaisysApp.Applets.ButtonBox;

/// <summary>A kind of widget: its id (kept in the profile), group and name in the tab, the cells it covers when it's
/// placed (across × down; it can be made bigger or smaller), and how one is made.</summary>
internal sealed record WidgetKind(string Id, string Group, string Name, int W, int H, Func<LiveWidget> Make);

/// <summary>Every widget there is (since 4.33.0a), by where its figures come from. A new game's widgets (Star Citizen's
/// telemetry, later) go here, drawing from a feed in Core as these do.</summary>
internal static class WidgetCatalog
{
    public static readonly IReadOnlyList<WidgetKind> All = new WidgetKind[]
    {
        new("cpu", T("Hardware"), T("CPU"), 1, 1, HardwareWidgets.Cpu),
        new("gpu", T("Hardware"), T("GPU"), 1, 1, HardwareWidgets.Gpu),
        new("ram", T("Hardware"), T("RAM"), 1, 1, HardwareWidgets.Ram),
        new("vram", T("Hardware"), T("VRAM"), 1, 1, HardwareWidgets.Vram),
        new("cores", T("Hardware"), T("CPU cores"), 1, 1, HardwareWidgets.Cores),
        new("disk", T("Hardware"), T("Disk"), 1, 1, HardwareWidgets.Disk),
        new("net", T("Hardware"), T("Network"), 1, 1, HardwareWidgets.Network),
        new("temps", T("Hardware"), T("Temps"), 1, 1, HardwareWidgets.Temps),
        new("dash", T("SimEffects"), T("Dashboard"), 2, 2, () => new DashboardWidget()),
        new("relative", T("SimEffects"), T("Relative"), 1, 2, () => new RelativeWidget()),
        new("position", T("SimEffects"), T("Position"), 1, 2, () => new PositionWidget()),
        new("inputs", T("SimEffects"), T("Inputs"), 1, 1, () => new InputsWidget()),
        new("gforce", T("SimEffects"), T("G-force"), 1, 1, () => new GForceWidget()),
        new("tyres", T("SimEffects"), T("Tyres"), 1, 1, () => new TiresWidget()),
        new("laps", T("SimEffects"), T("Laps"), 1, 1, () => new LapsWidget()),
        new("fuel", T("SimEffects"), T("Fuel"), 1, 1, () => new FuelWidget()),
        new("power", T("SimEffects"), T("Power"), 1, 1, () => new PowerWidget()),
        new("bright", T("Tools"), T("Brightness"), 1, 1, () => new BrightnessWidget()),
        new("knobbright", T("Tools"), T("Knob brightness"), 1, 1, () => new BrightnessWidget(knob: true)),
        new("bindings", T("Tools"), T("Bindings"), 2, 2, () => new BindingsWidget()),
    };

    /// <summary>(4.33.0b) The header across the top of a widget page: its name on the left, what's pressed on the right.</summary>
    public const int HeaderH = 30;

    public static WidgetKind? Find(string id) => All.FirstOrDefault(k => k.Id == id);

    /// <summary>(4.33.0g) Where a page's widgets start: under the header, or at the top when its name isn't shown.</summary>
    public static int Top(TouchScreen s) => s.ShowName ? HeaderH : 0;

    /// <summary>A widget's place on the screen (480 × 320, under the header): its cells, with a small gap round each.</summary>
    public static System.Windows.Rect Area(TouchScreen s, PlacedWidget w)
    {
        const double gap = 4;
        double top = Top(s);
        int cols = Math.Clamp(s.Columns, 1, TouchScreen.MaxColumns), rows = Math.Clamp(s.Rows, 1, TouchScreen.MaxRows);
        double cw = (TouchPage.W - gap * (cols + 1)) / cols, ch = (TouchPage.H - top - gap * (rows + 1)) / rows;
        // whole pixels, so a widget's picture lands on the screen's
        double x = Math.Round(gap + w.Col * (cw + gap)), y = Math.Round(top + gap + w.Row * (ch + gap));
        double r = Math.Round(gap + (w.Col + w.W) * (cw + gap) - gap), b = Math.Round(top + gap + (w.Row + w.H) * (ch + gap) - gap);
        return new System.Windows.Rect(x, y, r - x, b - y);
    }

    /// <summary>A cell's place (for the tab's grid).</summary>
    public static System.Windows.Rect Cell(TouchScreen s, int col, int row) => Area(s, new PlacedWidget { Col = col, Row = row });
}
