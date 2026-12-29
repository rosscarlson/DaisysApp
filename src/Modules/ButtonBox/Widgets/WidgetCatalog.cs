namespace DaisysApp.Applets.ButtonBox;

/// <summary>A kind of widget: its id (kept in the profile), group and name in the tab, the cells it covers when it's
/// placed (across × down; it can be made bigger or smaller), and how one is made.</summary>
internal sealed record WidgetKind(string Id, string Group, string Name, int W, int H, Func<LiveWidget> Make);

/// <summary>Every widget there is (since 4.33.0a), by where its figures come from. Star Citizen's (4.33.0h) read the game's
/// own telemetry service (ScFeed).</summary>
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
        // (4.33.0n) iRacing's: its dash, and one for each of its black boxes (F1–F8)
        new("irdash", T("iRacing"), T("Dash"), 2, 2, () => new IRacingDash()),
        new("irtiming", T("iRacing"), T("Lap timing (F1)"), 2, 2, () => new IRacingTiming()),
        new("irstandings", T("iRacing"), T("Standings (F2)"), 2, 2, () => new IRacingStandings()),
        new("irrelative", T("iRacing"), T("Relative (F3)"), 2, 2, () => new RelativeWidget()),
        new("irfuel", T("iRacing"), T("Fuel (F4)"), 2, 2, () => new IRacingFuel()),
        new("irtires", T("iRacing"), T("Tyres (F5)"), 2, 2, () => new IRacingTires()),
        new("irtireinfo", T("iRacing"), T("Tyre info (F6)"), 2, 2, () => new IRacingTireInfo()),
        new("irpit", T("iRacing"), T("Pit-stop adjustments (F7)"), 2, 2, () => new IRacingPit()),
        new("irincar", T("iRacing"), T("In-car adjustments (F8)"), 2, 2, () => new IRacingInCar()),
        // (4.33.0h) Star Citizen's own telemetry (ScFeed): dashboards for the whole screen, and single readings
        new("scflight", T("Star Citizen"), T("Flight"), 2, 2, () => new ScFlightDash()),
        new("scshields", T("Star Citizen"), T("Shields & hull"), 2, 2, () => new ScShieldsDash()),
        new("scsystems", T("Star Citizen"), T("Systems"), 2, 2, () => new ScSystemsDash()),
        new("scquantum", T("Star Citizen"), T("Quantum"), 2, 2, () => new ScQuantumDash()),
        new("sccombat", T("Star Citizen"), T("Combat"), 2, 2, () => new ScCombatDash()),
        new("scpilot", T("Star Citizen"), T("Pilot"), 2, 2, () => new ScPilotDash()),
        new("scfoot", T("Star Citizen"), T("On foot"), 2, 2, () => new ScOnFootDash()),
        new("scspeed", T("Star Citizen"), T("Speed"), 1, 1, ScWidgets.Speed),
        new("scalt", T("Star Citizen"), T("Altitude"), 1, 1, ScWidgets.Altitude),
        new("scheading", T("Star Citizen"), T("Heading"), 1, 1, ScWidgets.Heading),
        new("scgear", T("Star Citizen"), T("Landing gear"), 1, 1, ScWidgets.Gear),
        new("scmode", T("Star Citizen"), T("Master mode"), 1, 1, ScWidgets.Mode),
        new("sccoupled", T("Star Citizen"), T("Flight mode"), 1, 1, ScWidgets.Coupled),
        new("scshield", T("Star Citizen"), T("Shields"), 1, 1, () => new ScShieldWidget()),
        new("schull", T("Star Citizen"), T("Hull"), 1, 1, ScWidgets.Hull),
        new("scpower", T("Star Citizen"), T("Ship power"), 1, 1, () => new ScPowerWidget()),
        new("scwarn", T("Star Citizen"), T("Warnings"), 1, 1, () => new ScWarningsWidget()),
        new("schfuel", T("Star Citizen"), T("Hydrogen"), 1, 1, ScWidgets.Fuel),
        new("scqfuel", T("Star Citizen"), T("Quantum fuel"), 1, 1, ScWidgets.QuantumFuel),
        new("scqt", T("Star Citizen"), T("Quantum drive"), 1, 1, ScWidgets.Quantum),
        new("scdoors", T("Star Citizen"), T("Doors"), 1, 1, ScWidgets.Doors),
        new("sclights", T("Star Citizen"), T("Lights"), 1, 1, ScWidgets.Lights),
        new("sccm", T("Star Citizen"), T("Countermeasures"), 1, 1, ScWidgets.Countermeasures),
        new("scg", T("Star Citizen"), T("G-force"), 1, 1, ScWidgets.GForce),
        new("schealth", T("Star Citizen"), T("Health"), 1, 1, ScWidgets.Health),
        new("scoxygen", T("Star Citizen"), T("Oxygen"), 1, 1, ScWidgets.Oxygen),
        new("scfood", T("Star Citizen"), T("Food"), 1, 1, ScWidgets.Food),
        new("scwater", T("Star Citizen"), T("Water"), 1, 1, ScWidgets.Water),
        new("scbody", T("Star Citizen"), T("Body temperature"), 1, 1, ScWidgets.BodyTemp),
        new("scair", T("Star Citizen"), T("Air"), 1, 1, ScWidgets.Air),
        new("scrad", T("Star Citizen"), T("Radiation"), 1, 1, ScWidgets.Radiation),
        new("sccrime", T("Star Citizen"), T("CrimeStat"), 1, 1, ScWidgets.CrimeStat),
        new("scplace", T("Star Citizen"), T("Location"), 1, 1, ScWidgets.Location),
        new("scmoney", T("Star Citizen"), T("aUEC"), 1, 1, ScWidgets.Money),
        new("sccontract", T("Star Citizen"), T("Contract"), 1, 1, ScWidgets.Contract),
        new("bright", T("Tools"), T("Brightness"), 1, 1, () => new BrightnessWidget()),
        new("knobbright", T("Tools"), T("Knob brightness"), 1, 1, () => new BrightnessWidget(knob: true)),
        new("bindings", T("Tools"), T("Bindings"), 2, 2, () => new BindingsWidget()),
        // (4.34.0p) the box's inputs lit while they're used (the System profile's fixed pages before)
        new("allinputs", T("Tools"), T("All inputs"), 2, 2, () => new BoxInputsWidget(BoxInputsWidget.Page.All)),
        new("switches", T("Tools"), T("Switches"), 2, 2, () => new BoxInputsWidget(BoxInputsWidget.Page.Switches)),
        new("knobs", T("Tools"), T("Knobs"), 2, 2, () => new BoxInputsWidget(BoxInputsWidget.Page.Knobs)),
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
