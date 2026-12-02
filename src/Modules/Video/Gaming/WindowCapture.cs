using System.Runtime.InteropServices;
using DaisysApp.Logging;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace DaisysApp.Applets.Video.Gaming;

/// <summary>
/// (since 4.27.2) One window's own picture, through Windows.Graphics.Capture: what Record overlays off records, so the
/// app's overlays (widgets, the FPS overlay, mirrors) above the game are left out of the file while Discord, screenshots
/// and the virtual webcam still see them (Windows' exclude-from-capture, used until 4.27.1, left them out of everything).
/// Each picture is put where the window is on a monitor-sized picture (black around it), so the crop, the pointer and the
/// cameras work as with the monitor's. The pointer is Windows' own, drawn into the picture when asked. Windows 11 only:
/// Windows 10 draws a yellow border round a captured window, on the screen, which a game mustn't show.
/// Its WinRT classes are reached through their COM interfaces (no Windows SDK projection, which is ~25 MB).
/// </summary>
internal sealed unsafe class WindowCapture : IDisposable
{
    private const int Buffers = 2;
    private static readonly Logger log = Log.Here;

    public IntPtr Window { get; }
    private readonly ID3D11Device device;
    private readonly int pixelFormat;
    private readonly Format format;
    private IntPtr winrtDevice, item, pool, session;
    private SizeInt32 poolSize;
    private ID3D11Texture2D? canvas;
    private ID3D11RenderTargetView? canvasView;
    private PixelRect placed;

    [StructLayout(LayoutKind.Sequential)] private struct SizeInt32 { public int Width, Height; }

    private WindowCapture(IntPtr window, ID3D11Device device, bool hdr)
    {
        Window = window;
        this.device = device;
        pixelFormat = hdr ? 10 : 87; // DirectXPixelFormat: R16G16B16A16Float, B8G8R8A8UIntNormalized
        format = hdr ? Format.R16G16B16A16_Float : Format.B8G8R8A8_UNorm;
    }

    /// <summary>Whether Windows can capture a window with no border drawn round it (Windows 11).</summary>
    public static bool Supported => Environment.OSVersion.Version.Build >= 22000;

    /// <summary>Starts capturing the window on <paramref name="device"/>, or null (logged) when it can't be.</summary>
    public static WindowCapture? Open(IntPtr window, ID3D11Device device, bool hdr, bool cursor)
    {
        if (!Supported || window == IntPtr.Zero) return null;
        var c = new WindowCapture(window, device, hdr);
        try
        {
            c.Start(cursor);
            return c;
        }
        catch (Exception ex)
        {
            log.Info($"Recording: the window couldn't be captured on its own ({ex.Message}); the screen is recorded, overlays too");
            c.Dispose();
            return null;
        }
    }

    private void Start(bool cursor)
    {
        CoInitializeEx(IntPtr.Zero, 0); // (the recorder's thread is MTA already: S_FALSE)
        using (var dxgi = device.QueryInterface<IDXGIDevice>())
            Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi.NativePointer, out winrtDevice), "device");

        var interop = Factory("Windows.Graphics.Capture.GraphicsCaptureItem", IidItemInterop);
        try
        {
            Guid iid = IidItem;
            IntPtr made;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int>)Slot(interop, 3))(interop, Window, &iid, &made), "item");
            item = made;
        }
        finally { Marshal.Release(interop); }
        SizeInt32 size;
        Check(((delegate* unmanaged[Stdcall]<IntPtr, SizeInt32*, int>)Slot(item, 7))(item, &size), "size");

        var statics = Factory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", IidPoolStatics2);
        try
        {
            IntPtr made;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int, int, SizeInt32, IntPtr*, int>)Slot(statics, 6))(statics, winrtDevice, pixelFormat, Buffers, size, &made), "frame pool");
            pool = made;
        }
        finally { Marshal.Release(statics); }
        poolSize = size;

        IntPtr s;
        Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr*, int>)Slot(pool, 10))(pool, item, &s), "session");
        session = s;
        // the pointer as Windows draws it (Session2), and no yellow border round the window (Session3, Windows 11)
        SetBool(IidSession2, cursor, "pointer");
        SetBool(IidSession3, false, "border");
        Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(session, 6))(session), "start");
        log.Info($"Recording the window on its own (overlays left out): {Native.WindowTitle(Window)} {size.Width}x{size.Height}");
    }

    private void SetBool(Guid iid, bool value, string what)
    {
        if (Marshal.QueryInterface(session, in iid, out var p) < 0) throw new InvalidOperationException($"no {what} setting");
        try { Check(((delegate* unmanaged[Stdcall]<IntPtr, byte, int>)Slot(p, 7))(p, value ? (byte)1 : (byte)0), what); }
        finally { Marshal.Release(p); }
    }

    /// <summary>
    /// Waits up to <paramref name="wait"/> ms for a new picture of the window; puts the newest, where the window is on
    /// <paramref name="monitor"/>, into <paramref name="converter"/>. False when there was none.
    /// </summary>
    public bool Next(uint wait, ID3D11DeviceContext context, FrameConverter converter, PixelRect monitor)
    {
        IntPtr frame = IntPtr.Zero;
        long until = Environment.TickCount64 + wait;
        while (true)
        {
            // (the newest: older ones handed back at once)
            while (TryGetNextFrame() is var f && f != IntPtr.Zero)
            {
                if (frame != IntPtr.Zero) Close(frame);
                frame = f;
            }
            if (frame != IntPtr.Zero || Environment.TickCount64 >= until) break;
            Thread.Sleep(1);
        }
        if (frame == IntPtr.Zero) return false;
        try
        {
            SizeInt32 size;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, SizeInt32*, int>)Slot(frame, 8))(frame, &size), "content size");
            IntPtr surface;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(frame, 6))(frame, &surface), "surface");
            try
            {
                if (Marshal.QueryInterface(surface, in IidDxgiAccess, out var access) < 0) return false;
                IntPtr tex;
                try
                {
                    Guid iid = typeof(ID3D11Texture2D).GUID;
                    Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)Slot(access, 3))(access, &iid, &tex), "texture");
                }
                finally { Marshal.Release(access); }
                using var texture = new ID3D11Texture2D(tex);
                Place(context, texture, size, monitor);
            }
            finally { Marshal.Release(surface); }
            converter.SetSource(context, canvas!);
            // the window changed size: the pool's pictures too (from the next one)
            if (size.Width != poolSize.Width || size.Height != poolSize.Height)
            {
                Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int, int, SizeInt32, int>)Slot(pool, 6))(pool, winrtDevice, pixelFormat, Buffers, size), "recreate");
                poolSize = size;
            }
            return true;
        }
        finally { Close(frame); }
    }

    /// <summary>The window's picture where it is on the monitor's (black around it).</summary>
    private void Place(ID3D11DeviceContext context, ID3D11Texture2D texture, SizeInt32 size, PixelRect monitor)
    {
        if (canvas == null || canvas.Description.Width != monitor.Width || canvas.Description.Height != monitor.Height)
        {
            canvasView?.Dispose();
            canvas?.Dispose();
            canvas = device.CreateTexture2D(new Texture2DDescription
            {
                Width = (uint)monitor.Width, Height = (uint)monitor.Height, MipLevels = 1, ArraySize = 1, Format = format,
                SampleDescription = new SampleDescription(1, 0), Usage = ResourceUsage.Default, BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
            });
            canvasView = device.CreateRenderTargetView(canvas);
            placed = default;
        }
        // where Windows draws it (its visible frame, as captured), on the monitor
        var at = Bounds(Window);
        var dest = new PixelRect(at.X - monitor.X, at.Y - monitor.Y, size.Width, size.Height);
        if (!dest.Equals(placed))
        {
            context.ClearRenderTargetView(canvasView!, new Vortice.Mathematics.Color4(0, 0, 0, 1));
            placed = dest;
        }
        var td = texture.Description;
        int left = Math.Max(0, -dest.X), top = Math.Max(0, -dest.Y);
        int right = Math.Min(Math.Min(size.Width, (int)td.Width), monitor.Width - dest.X);
        int bottom = Math.Min(Math.Min(size.Height, (int)td.Height), monitor.Height - dest.Y);
        if (right <= left || bottom <= top) return;
        var box = new Vortice.Mathematics.Box(left, top, 0, right, bottom, 1);
        context.CopySubresourceRegion(canvas, 0, (uint)(dest.X + left), (uint)(dest.Y + top), 0, texture, 0, box);
    }

    private IntPtr TryGetNextFrame()
    {
        IntPtr f;
        return ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(pool, 7))(pool, &f) >= 0 ? f : IntPtr.Zero;
    }

    /// <summary>The window's frame as Windows draws it (no invisible resize borders), in desktop pixels.</summary>
    private static PixelRect Bounds(IntPtr hwnd)
    {
        if (DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var r, sizeof(RECT)) == 0)
            return PixelRect.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        return WindowTools.GetBounds(hwnd);
    }

    public void Dispose()
    {
        Close(session);
        Close(pool);
        if (item != IntPtr.Zero) Marshal.Release(item);
        if (winrtDevice != IntPtr.Zero) Marshal.Release(winrtDevice);
        session = pool = item = winrtDevice = IntPtr.Zero;
        canvasView?.Dispose();
        canvas?.Dispose();
    }

    /// <summary>IClosable.Close, then let go.</summary>
    private static void Close(IntPtr p)
    {
        if (p == IntPtr.Zero) return;
        if (Marshal.QueryInterface(p, in IidClosable, out var c) >= 0)
        {
            ((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(c, 6))(c);
            Marshal.Release(c);
        }
        Marshal.Release(p);
    }

    // ---------------------------------------------------------------- WinRT through COM

    // the interfaces' ids; a WinRT interface's own methods start at slot 6 (after IUnknown's 3 and IInspectable's 3)
    private static readonly Guid IidItemInterop = new("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356");
    private static readonly Guid IidItem = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
    private static readonly Guid IidPoolStatics2 = new("589B103F-6BBC-5DF5-A991-02E28B3B66D5");
    private static readonly Guid IidSession2 = new("2C39AE40-7D2E-5044-804E-8B6799D4CF9E");
    private static readonly Guid IidSession3 = new("F2CDD966-22AE-5EA1-9596-3A289344C3BE");
    private static readonly Guid IidDxgiAccess = new("A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1");
    private static readonly Guid IidClosable = new("30D5A829-7FA4-4026-83BB-D75BAE4EA99E");

    private static IntPtr Slot(IntPtr obj, int i) => (*(IntPtr**)obj)[i];

    private static IntPtr Factory(string runtimeClass, Guid iid)
    {
        Check(WindowsCreateString(runtimeClass, runtimeClass.Length, out var name), "class name");
        try
        {
            Check(RoGetActivationFactory(name, in iid, out var factory), runtimeClass);
            return factory;
        }
        finally { WindowsDeleteString(name); }
    }

    private static void Check(int hr, string what)
    {
        if (hr < 0) throw new InvalidOperationException($"{what}: 0x{hr:X8}");
    }

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr classId, in Guid iid, out IntPtr factory);
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string s, int length, out IntPtr hstring);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr hstring);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved, int coInit);
    [DllImport("d3d11.dll")] private static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgiDevice, out IntPtr graphicsDevice);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);
}
