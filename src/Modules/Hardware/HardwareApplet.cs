using DaisysApp.Applets.Hardware.GpuAssign;
using DaisysApp.Applets.Hardware.Performance;
using DaisysApp.Applets.Hardware.Sensors;
using DaisysApp.Applets.Hardware.UsbMonitor;
using DaisysApp.Applets.Hardware.UsbMonitor.Devices;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Hardware;

/// <summary>
/// Hardware tab: its tools, each on its own sub-tab. <b>Performance</b>: live graphs, processes and a log with
/// history. <b>USB Monitor</b>: every device connect, disconnect and status change. <b>Sensors</b>: every
/// LibreHardwareMonitor sensor with history. <b>GPU Assign</b> (since 4.28.0): programs kept on a graphics card. Each keeps its own settings file, as when they were separate tabs
/// (before 0.22).
/// </summary>
[Applet("Hardware", "Hardware", "", Order = 1,
    Description = "Live performance graphs and processes with a log, every USB device change, every temperature, fan and power sensor, and programs kept on a graphics card")]
public sealed class HardwareApplet : AppletGroup
{
    public const string Performance = "Performance", UsbMonitor = "UsbMonitor", Devices = "UsbDevices", Sensors = "Sensors", GpuAssign = "GpuAssign";

    public HardwareApplet()
    {
        Add(Performance, T("Performance"), "", () => new PerformanceApplet());
        Add(UsbMonitor, T("USB Monitor"), "", () => new UsbMonitorApplet());
        Add(Devices, T("Devices"), "", () => new DevicesApplet());
        Add(Sensors, T("Sensors"), "", () => new SensorsApplet());
        Add(GpuAssign, T("GPU Assign"), "", () => new GpuAssignApplet());
    }
}
