using System.Windows;
using System.Windows.Interop;
using DaisysApp.Shared.Win32;

namespace DaisysApp.Shell;

/// <summary>
/// (since Core 0.60, 4.8.0) Screen recording for other modules: Video → Recording offers its recorder (recording what
/// its Record card has chosen: the monitor, region or game, quality and sound), and SimEffects → Analysis records each
/// race with it. Null while Recording is switched off. Called on the UI thread, and the callbacks come there.
/// </summary>
public static class ScreenRecordings
{
    /// <summary>A recording started: its file, and when its first frame was (the video's 0:00).</summary>
    public sealed record Started(string File, DateTime At);

    public interface IRecorder
    {
        /// <summary>Recording, or starting to (anyone's).</summary>
        bool Busy { get; }

        /// <summary>Starts recording; <paramref name="done"/> gets what started, or (null and) why it couldn't.</summary>
        void Start(Action<Started?, string?> done);

        /// <summary>Stops the recording <see cref="Start"/> began (nothing if the user stopped it, or started their own);
        /// <paramref name="done"/> once the file is finished.</summary>
        void Stop(Action? done = null);
    }

    /// <summary>(since SimEffects Analysis 0.3.3) A product's one game (SimEffects' profile of it): its name and its
    /// programs (exe names). Recording offers it first and records its window and sound. Null in Daisy's App.</summary>
    public static (string Name, Func<IReadOnlyCollection<string>> Programs)? Game { get; set; }

    private static IRecorder? recorder;

    /// <summary>The recorder offered (null: none).</summary>
    public static IRecorder? Recorder => recorder;

    /// <summary>Raised when one is offered or withdrawn.</summary>
    public static event Action? Changed;

    public static void Offer(IRecorder? r)
    {
        recorder = r;
        Changed?.Invoke();
    }

    /// <summary>(since SimEffects Analysis 0.6.1) Recording's Record card's options, without its title, when a product
    /// moves them (<c>Video/Recording/Record</c>; since 0.6.2 onto Recording's settings card, "Video Recording"); else
    /// null.</summary>
    public static FrameworkElement? RecordOptions { get; private set; }

    public static void OfferRecordOptions(FrameworkElement options)
    {
        RecordOptions = options;
        Changed?.Invoke();
    }

    /// <summary>(since SimEffects Analysis 0.6.2) Another module's options for what it records (SimEffects → Analysis'
    /// race videos), under <see cref="RecordOptions"/> on Recording's settings card; else null.</summary>
    public static FrameworkElement? ModuleOptions { get; private set; }

    public static void OfferModuleOptions(FrameworkElement options)
    {
        ModuleOptions = options;
        Changed?.Invoke();
    }

    private static volatile bool recording;

    /// <summary>(since Core 0.61, 4.10.7) Something in the app is recording (not the virtual webcam): the tray icon's
    /// centre turns red.</summary>
    public static bool Recording => recording;

    /// <summary>Raised (on any thread) when <see cref="Recording"/> changes.</summary>
    public static event Action? RecordingChanged;

    /// <summary>The recorder says it is (or no longer is) recording; any thread.</summary>
    public static void SetRecording(bool on)
    {
        if (recording != on)
        {
            recording = on;
            RecordingChanged?.Invoke();
        }
        UpdateOverlays();
    }

    // ---------------------------------------------------------------- the app's overlays (since Core 0.68, 4.21.11)

    private static volatile bool recordOverlays = true, overlaysHidden;
    private static readonly object overlayGate = new();

    /// <summary>Video → Recording's Record overlays: off, the recorder records the window under the app's overlays
    /// (widgets, the FPS overlay, mirrors) on its own, so they're left out of the file only (since 4.27.2: Windows'
    /// exclude-from-capture, used before, left them out of Discord's stream, screenshots and the webcam too).</summary>
    public static bool RecordOverlays
    {
        get => recordOverlays;
        set { recordOverlays = value; UpdateOverlays(); }
    }

    /// <summary>The overlays are being left out now.</summary>
    public static bool OverlaysHidden => overlaysHidden;

    /// <summary>Raised (on any thread) when <see cref="OverlaysHidden"/> changes.</summary>
    public static event Action? OverlaysHiddenChanged;

    /// <summary>The recorder is about to start (any thread), so the overlays are out before its first frame;
    /// <see cref="SetRecording"/> ends it.</summary>
    public static void Starting()
    {
        UpdateOverlays();
    }

    private static void UpdateOverlays()
    {
        lock (overlayGate)
        {
            // (never for Record overlays since 4.27.2: the recorder leaves them out itself; kept for a module's own use)
            bool hide = false;
            if (hide == overlaysHidden) return;
            overlaysHidden = hide;
        }
        OverlaysHiddenChanged?.Invoke();
    }

    /// <summary>Leaves the window out of recordings while <see cref="OverlaysHidden"/>, and always while
    /// <paramref name="always"/> says so (its own setting; call <see cref="Apply"/> after it changes).</summary>
    public static void KeepOut(Window w, Func<bool>? always = null)
    {
        void Changed()
        {
            if (w.Dispatcher.CheckAccess()) Apply(w, always);
            else w.Dispatcher.BeginInvoke(() => Apply(w, always));
        }
        w.SourceInitialized += (_, _) => Apply(w, always);
        OverlaysHiddenChanged += Changed;
        w.Closed += (_, _) => OverlaysHiddenChanged -= Changed;
    }

    /// <summary>Sets the window's exclusion from capture now (once it has a handle).</summary>
    public static void Apply(Window w, Func<bool>? always = null)
    {
        if (new WindowInteropHelper(w).Handle == IntPtr.Zero) return;
        WindowTools.ExcludeFromCapture(w, overlaysHidden || always?.Invoke() == true);
    }
}
