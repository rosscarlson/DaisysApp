using System.IO;
using System.IO.MemoryMappedFiles;

namespace DaisysApp.Applets.Video.Gaming;

/// <summary>
/// The virtual webcam sent through shared memory that's there already (since 4.35.1s). softcam won't start while it exists, and it does as long as
/// any program has the camera open, or only loaded (Discord, a browser), long after the app that sent it has ended or stopped: the webcam couldn't be started
/// again until that program was closed. This carries on in it, as softcam's own sender would (its FrameBuffer: the same header, mutex and heartbeat).
/// The picture keeps the size it has: the programs that have the camera made room for that one.
/// </summary>
internal sealed unsafe class CameraTakeover : IDisposable
{
    // (ours: tools/build-softcam.ps1)
    private const string MemoryName = "DaisysApp Camera/SharedMemory", MutexName = "DaisysApp Camera/NamedMutex";
    private const int HeaderSize = 24, HeartbeatMs = 20;

    private readonly MemoryMappedFile memory;
    private readonly MemoryMappedViewAccessor view;
    private readonly Mutex mutex = new(false, MutexName);
    private readonly byte* header;
    private readonly ManualResetEvent ended = new(false);
    private Thread? heart;

    public int Width { get; }
    public int Height { get; }

    // (softcam's FrameBuffer::Header)
    private uint ImageOffset => *(uint*)header;
    private ref byte Active => ref header[12];
    private ref byte Opened => ref header[13];
    private ref byte Heartbeat => ref header[14];
    private ref ulong Frames => ref *(ulong*)(header + 16);

    /// <summary>A program has opened the camera.</summary>
    public bool Connected => Opened != 0;

    private CameraTakeover()
    {
        memory = MemoryMappedFile.OpenExisting(MemoryName);
        view = memory.CreateViewAccessor();
        byte* p = null;
        view.SafeMemoryMappedViewHandle.AcquirePointer(ref p);
        header = p;
        (Width, Height) = (*(ushort*)(p + 4), *(ushort*)(p + 6));
    }

    /// <summary>Takes it over; null if it isn't there (any more), or if another copy of the app is sending (<paramref name="taken"/>).</summary>
    public static CameraTakeover? Open(out bool taken)
    {
        taken = false;
        CameraTakeover c;
        try { c = new CameraTakeover(); }
        catch (FileNotFoundException) { return null; }
        if (c.Width < 1 || c.Height < 1 || c.ImageOffset < HeaderSize || c.ImageOffset + 3L * c.Width * c.Height > c.view.Capacity) { c.Release(); return null; }
        // (whoever sends counts it up every 20 ms; the programs watching give up after half a second without)
        byte was = c.Heartbeat;
        for (int i = 0; i < 12 && !taken; i++)
        {
            Thread.Sleep(50);
            taken = c.Heartbeat != was;
        }
        if (taken) { c.Release(); return null; }
        c.Locked(() => c.Active = 1);
        c.heart = new Thread(() => { while (!c.ended.WaitOne(HeartbeatMs)) c.Locked(() => c.Heartbeat++); }) { IsBackground = true, Name = "Virtual webcam heartbeat" };
        c.heart.Start();
        return c;
    }

    /// <summary>A frame: top-down BGR, <see cref="Width"/>×<see cref="Height"/>.</summary>
    public void Send(IntPtr image) => Locked(() =>
    {
        long size = 3L * Width * Height;
        Buffer.MemoryCopy((void*)image, header + ImageOffset, size, size);
        Frames++;
    });

    private void Locked(Action what)
    {
        try { mutex.WaitOne(); }
        catch (AbandonedMutexException) { } // (its last owner ended in the middle: it's ours now)
        try { what(); }
        finally { mutex.ReleaseMutex(); }
    }

    private void Release()
    {
        view.SafeMemoryMappedViewHandle.ReleasePointer();
        view.Dispose();
        memory.Dispose();
        mutex.Dispose();
    }

    public void Dispose()
    {
        ended.Set();
        heart?.Join();
        Locked(() => Active = 0);
        Release();
    }
}
