using System.Runtime.InteropServices;

namespace DaisysApp.Controllers;

/// <summary>
/// Every controller a module reads, opened once and read once, on one thread, for all of them (since 4.27.0): a module
/// takes a <see cref="Lease"/> on a device and reads its latest reading from it. Before, each module (ForzaWheel's
/// emulator, Button2Key, the Overlays, Devices, Set) opened the device itself and read it on its own thread, all of them
/// queueing for the one DirectInput lock (<see cref="GameControllers.Gate"/>) beside a game's force feedback, so the
/// more there were the longer each waited: Devices' picture of a wheel turned in jumps after a few hours of a game.
/// <para>
/// A device is read as often as the most eager lease asks (ForzaWheel's emulator: every millisecond; a tab: about 30
/// times a second), and only while a lease has read it in the last second: a module that stops asking costs nothing.
/// One that isn't there is looked for again every 2 seconds. A lease for force feedback has the device opened
/// exclusively with its auto-centre off (<see cref="WatchForceFeedback"/>), and every other lease reads that same one.
/// </para>
/// </summary>
public static class ControllerFeed
{
    private const int RetryMs = 2000, IdleMs = 1000;

    internal sealed class Entry
    {
        public required Guid Instance;
        // (only the feed's thread touches these four)
        public GameControllers.Reader? Reader;
        public bool Exclusive, Idle;
        public long NextOpen, NextRead;
        public readonly ControllerState Reading = new();
        // (under gate)
        public readonly ControllerState State = new();
        public readonly List<Lease> Leases = new();
        public bool Has, Gone, Kept;
        public long Version;
    }

    private static readonly object gate = new();   // the entries; never held around a DirectInput call
    private static readonly Dictionary<Guid, Entry> entries = new();
    private static readonly AutoResetEvent wake = new(false);
    /// <summary>Readers of a wheel whose force-feedback driver stopped answering: never let go (that would wait on the driver too).</summary>
    private static readonly List<GameControllers.Reader> kept = new();
    private static Thread? thread;

    /// <summary>Reads the device for the lease's holder, every <paramref name="everyMs"/> at most while it's asked.</summary>
    public static Lease Watch(Guid instance, IntPtr window, int everyMs) => Add(new Lease(instance, window, Math.Max(1, everyMs), false));

    /// <summary>
    /// As <see cref="Watch"/>, with the device opened exclusively for force feedback (waited for here, a few seconds at
    /// most): <see cref="Lease.ForceFeedback"/> is the reader to make effects on, or null if it couldn't be opened so
    /// (another program holds it: it's read without).
    /// </summary>
    public static Lease WatchForceFeedback(Guid instance, IntPtr window, int everyMs)
    {
        var lease = Add(new Lease(instance, window, Math.Max(1, everyMs), true));
        lease.Opened.Wait(3000);
        return lease;
    }

    private static Lease Add(Lease lease)
    {
        lock (gate)
        {
            if (!entries.TryGetValue(lease.Instance, out var e)) entries[lease.Instance] = e = new Entry { Instance = lease.Instance };
            e.Leases.Add(lease);
            lease.Entry = e;
            lease.Asked = Environment.TickCount64;
            if (thread == null)
            {
                thread = new Thread(Loop) { IsBackground = true, Name = "DaisysApp-Controllers", Priority = ThreadPriority.AboveNormal };
                thread.Start();
            }
        }
        wake.Set();
        return lease;
    }

    /// <summary>A module's hold on a device's readings: dispose it when it's done.</summary>
    public sealed class Lease : IDisposable
    {
        internal Lease(Guid instance, IntPtr window, int every, bool forceFeedback)
        {
            Instance = instance;
            Window = window;
            Every = every;
            WantsForce = forceFeedback;
            if (!forceFeedback) Opened.Set();
        }

        public Guid Instance { get; }
        internal readonly IntPtr Window;
        internal readonly int Every;
        internal bool WantsForce, Disposed, Owns;
        internal Entry Entry = null!;
        internal long Asked;
        internal readonly ManualResetEventSlim Opened = new(false);

        /// <summary>The device opened exclusively, for force feedback's effects (null: it isn't, or the lease isn't for that).</summary>
        public GameControllers.Reader? ForceFeedback { get; internal set; }

        /// <summary>Its latest reading into <paramref name="into"/>; false if there's none yet (or it's <see cref="Gone"/>).</summary>
        public bool Read(ControllerState into)
        {
            bool woke;
            lock (gate)
            {
                woke = Entry.Idle;
                Asked = Environment.TickCount64;
                if (Entry.Has) Entry.State.CopyTo(into);
                if (!woke) return Entry.Has;
            }
            wake.Set();
            return false;
        }

        /// <summary>Goes up with each new reading.</summary>
        public long Version { get { lock (gate) return Entry.Version; } }

        /// <summary>The device couldn't be opened or stopped answering (unplugged): looked for again every 2 seconds.</summary>
        public bool Gone { get { lock (gate) return Entry.Gone; } }

        /// <summary>
        /// The device's driver stopped answering a force: its reader is never let go nor opened again (both would wait
        /// on the driver), but still read while it answers that.
        /// </summary>
        public void Keep()
        {
            lock (gate) Entry.Kept = true;
        }

        /// <summary>Done with it (force feedback's effects first: the device they're on may be let go here).</summary>
        public void Dispose()
        {
            bool owns;
            lock (gate)
            {
                if (Disposed) return;
                Disposed = true;
                Entry.Leases.Remove(this);
                owns = Owns && !Entry.Kept;
            }
            if (owns) ForceFeedback?.Dispose();
            wake.Set();
        }
    }

    /// <summary>Has the thread look at every device now.</summary>
    internal static void Wake() => wake.Set();

    private static void Loop()
    {
        IDisposable? fine = null;
        while (true)
        {
            long now = Environment.TickCount64;
            List<(Entry E, List<Lease> Leases, bool Kept)> list;
            lock (gate)
            {
                list = entries.Values.Select(e => (e, e.Leases.ToList(), e.Kept)).ToList();
                foreach (var e in entries.Values.Where(e => e.Leases.Count == 0).ToList()) entries.Remove(e.Instance);
            }
            long next = now + 250;
            int every = int.MaxValue;
            foreach (var (e, leases, isKept) in list)
            {
                try { next = Math.Min(next, Step(e, leases, isKept, now, ref every)); }
                catch (Exception ex) { Logging.Log.App.Warn($"Controller {e.Instance}: {ex.Message}"); }
            }
            // a fine timer while something reads more often than Windows' usual 15.6 ms
            if (every < 15) fine ??= Shared.Win32.HighResTimer.Hold();
            else { fine?.Dispose(); fine = null; }
            int wait = (int)Math.Clamp(next - Environment.TickCount64, 0, 250);
            if (wait > 0) wake.WaitOne(wait);
        }
    }

    /// <summary>One device: opened, read or let go as its leases want; when it next wants a look.</summary>
    private static long Step(Entry e, List<Lease> leases, bool isKept, long now, ref int every)
    {
        if (leases.Count == 0)
        {
            Close(e, isKept);
            return long.MaxValue;
        }
        // (closed, also one nobody has read for a while, which would never notice: until 4.34.0n an idle lease, as
        // ForzaWheel's when it's off, kept the wheel's driver, and so the wheel, open)
        if (GameControllers.Away && !isKept)
        {
            Close(e, false);
            e.NextOpen = now + 250;
            lock (gate) e.Gone = true;
            foreach (var l in leases) l.Opened.Set();
            return e.NextOpen;
        }
        bool force = !isKept && leases.Any(l => l.WantsForce);
        // (a kept reader stays as it is: opening the device again would wait on its driver)
        if (e.Reader != null && !isKept && e.Exclusive != force) Close(e, false);
        if (e.Reader == null)
        {
            if (now < e.NextOpen) return e.NextOpen;
            var window = leases.Select(l => l.Window).FirstOrDefault(w => w != IntPtr.Zero && IsWindow(w));
            if (window == IntPtr.Zero)
            {
                foreach (var l in leases) l.Opened.Set();
                return now + RetryMs;
            }
            e.Reader = force ? GameControllers.Open(e.Instance, window, forceFeedback: true) : null;
            e.Exclusive = e.Reader != null;
            if (force && e.Reader == null)
                foreach (var l in leases.Where(l => l.WantsForce)) { l.WantsForce = false; l.Opened.Set(); } // (read without)
            e.Reader ??= GameControllers.Open(e.Instance, window);
            if (e.Reader == null)
            {
                e.NextOpen = now + RetryMs;
                lock (gate) e.Gone = true;
                foreach (var l in leases) l.Opened.Set();
                return e.NextOpen;
            }
            e.NextRead = now;
        }
        foreach (var l in leases.Where(l => !l.Opened.IsSet))
        {
            l.ForceFeedback = e.Exclusive ? e.Reader : null;
            l.Opened.Set();
        }
        long asked;
        int want;
        lock (gate)
        {
            asked = leases.Max(l => l.Asked);
            // (as often as the most eager lease still asking wants)
            want = leases.Where(l => now - l.Asked <= IdleMs).Select(l => l.Every).DefaultIfEmpty(250).Min();
        }
        // nobody has asked for a second: not read until someone does (its last reading is old by then)
        if (now - asked > IdleMs)
        {
            if (!e.Idle) lock (gate) { e.Idle = true; e.Has = false; }
            return now + 250;
        }
        if (e.Idle) lock (gate) e.Idle = false;
        every = Math.Min(every, want);
        if (now < e.NextRead) return e.NextRead;
        if (!e.Reader.Read(e.Reading))
        {
            Close(e, isKept);
            e.NextOpen = now + RetryMs;
            // (switched off and on: its forces may be taken again)
            lock (gate) { e.Gone = true; e.Kept = false; }
            return e.NextOpen;
        }
        lock (gate)
        {
            e.Reading.CopyTo(e.State);
            e.Has = true;
            e.Gone = false;
            e.Version++;
        }
        e.NextRead = Math.Max(e.NextRead + want, now + 1);
        return e.NextRead;
    }

    private static void Close(Entry e, bool isKept)
    {
        if (e.Reader is not { } r) return;
        e.Reader = null;
        e.Exclusive = false;
        bool held = false;
        lock (gate)
        {
            e.Has = false;
            // (a lease still making effects on it lets go of it: its effects mustn't outlive the device)
            if (!isKept)
                foreach (var l in e.Leases.Where(l => l.ForceFeedback == r)) { l.Owns = held = true; }
        }
        if (isKept) { lock (kept) kept.Add(r); }
        else if (!held) r.Dispose();
    }

    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
}
