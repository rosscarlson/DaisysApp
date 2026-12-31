using System.Diagnostics;
using DaisysApp.Shared.Audio;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// Audio → Noise's audio: the mic captured (WASAPI, shared, so Voicemeeter and Discord keep it too), what the game
/// plays captured as the reference (a playback device's loopback, or a recording device such as a Voicemeeter Out B),
/// taken out of it 10 ms at a time (<see cref="EchoFilter"/>, then WebRTC's noise suppression), and the cleaned mic played to
/// the output picked (and to the app's output while Listen is on). No device's settings or Windows' defaults change.
/// </summary>
public sealed class NoiseEngine : IDisposable
{
    private readonly object gate = new();
    /// <summary>Held while the canceller works on a frame, so it isn't freed under one.</summary>
    private readonly object apmGate = new();
    private WebRtcApm? apm;
    private EchoFilter? filter;
    private GameQueue? game;
    private MicDelay? delay;
    private FrameSource? mic, reference;
    private WasapiOut? keepAwake;
    private OutBuffer? outBuffer, listenBuffer;
    private WasapiOut? output, listen;
    private float[] cleaned = Array.Empty<float>(), working = Array.Empty<float>(), left = Array.Empty<float>(), right = Array.Empty<float>();
    private float sent = 1;
    private long procTicks, micFrames;
    private double micPeak, refPeak, outPeak, inEnergy, outEnergy;

    public bool Running { get; private set; }
    public bool Bypass { get; set; }
    public float Gain { get; set; } = 1f;
    public string? Error { get; private set; }

    /// <summary>Raised (on any thread) when it starts, stops or fails.</summary>
    public event Action? Changed;

    public void Start(NoiseSettings s)
    {
        Stop();
        try
        {
            using var devices = new MMDeviceEnumerator();
            if (string.IsNullOrEmpty(s.Output)) throw new InvalidOperationException(T("Pick where the cleaned mic goes"));
            var micDevice = Find(devices, s.Mic, DataFlow.Capture) ?? throw new InvalidOperationException(T("The microphone isn't there"));
            bool refIsInput = s.Reference.StartsWith("in:", StringComparison.Ordinal);
            var refDevice = Find(devices, refIsInput ? s.Reference[3..] : s.Reference, refIsInput ? DataFlow.Capture : DataFlow.Render)
                ?? throw new InvalidOperationException(T("The game's device isn't there"));
            var outDevice = Find(devices, s.Output, DataFlow.Render) ?? throw new InvalidOperationException(T("The output isn't there"));
            if (!refIsInput && refDevice.ID == outDevice.ID) throw new InvalidOperationException(T("The output can't be the device it takes out"));
            if (micDevice.ID == (refIsInput ? refDevice.ID : "")) throw new InvalidOperationException(T("The microphone can't be what it takes out"));

            lock (gate)
            {
                mic = new FrameSource(micDevice, false, true, (f, _) => OnMic(f));
                reference = new FrameSource(refDevice, !refIsInput, false, OnReference);
                apm = new WebRtcApm(mic.Rate, s.Noise, s.AutoGain);
                filter = new EchoFilter(s.KeepVoice switch { <= 0 => 0.125f, 1 => 0.25f, _ => 0.5f });
                game = new GameQueue(reference.Rate);
                delay = new MicDelay(mic.Rate * 30 / 1000);
                int n = apm.CaptureFrame;
                (cleaned, working, left, right) = (new float[n], new float[n], new float[n], new float[n]);
                if (!refIsInput) keepAwake = Awake(refDevice);
                outBuffer = new OutBuffer(mic.Rate);
                output = new WasapiOut(outDevice, AudioClientShareMode.Shared, true, 20);
                output.Init(outBuffer);
                Gain = (float)s.Gain;
                procTicks = micFrames = 0;
                told = default;
                checkedAt = Environment.TickCount64;
            }
            mic.Stopped += Failed;
            reference.Stopped += Failed;
            var player = output;
            output.PlaybackStopped += (_, e) => { if (e.Exception != null && output == player) Failed(e.Exception); };
            AppAudio.MicrophoneFrom = micDevice.ID;
            AppAudio.MicrophoneOutput = outDevice.ID;
            output.Play();
            reference.Start();
            mic.Start();
            Running = true;
            Error = null;
            Logging.Log.Here.Info($"Audio → Noise: on, {micDevice.FriendlyName} ({mic.Rate} Hz) less {refDevice.FriendlyName}{(refIsInput ? "" : " (loopback)")} ({reference.Rate} Hz) to {outDevice.FriendlyName}");
        }
        catch (Exception ex)
        {
            Stop();
            string error = Message(ex);
            if (error != Error) Logging.Log.Here.Warn("Audio → Noise: couldn't start: " + ex.Message);
            Error = error;
        }
        Changed?.Invoke();
    }

    public void Stop()
    {
        bool was = Running;
        Running = false;
        AppAudio.MicrophoneOutput = null;
        AppAudio.MicrophoneFrom = null;
        FrameSource? m, r;
        WasapiOut? o, l;
        WasapiOut? k;
        WebRtcApm? a;
        lock (gate)
        {
            (m, r, o, l, k, a) = (mic, reference, output, listen, keepAwake, apm);
            mic = reference = null;
            output = listen = keepAwake = null;
            apm = null;
            outBuffer = listenBuffer = null;
        }
        m?.Dispose();
        r?.Dispose();
        try { o?.Dispose(); } catch { }
        try { l?.Dispose(); } catch { }
        try { k?.Dispose(); } catch { }
        lock (apmGate) a?.Dispose();
        if (was)
        {
            Logging.Log.Here.Info("Audio → Noise: off");
            Changed?.Invoke();
        }
    }

    /// <summary>Plays the cleaned mic on the app's output too (Settings → General → Audio), to hear it.</summary>
    public void Listen(bool on)
    {
        WasapiOut? old;
        lock (gate)
        {
            old = listen;
            listen = null;
            listenBuffer = null;
        }
        try { old?.Dispose(); } catch { }
        if (!on || !Running || mic == null) return;
        try
        {
            using var devices = new MMDeviceEnumerator();
            var dev = Find(devices, AppAudio.Output ?? "", DataFlow.Render);
            if (dev == null) return;
            var buffer = new OutBuffer(mic.Rate);
            var player = new WasapiOut(dev, AudioClientShareMode.Shared, true, 30);
            player.Init(buffer);
            player.Play();
            lock (gate)
            {
                listen = player;
                listenBuffer = buffer;
            }
        }
        catch (Exception ex) { Logging.Log.Here.Warn("Audio → Noise: Listen: " + ex.Message); }
    }

    /// <summary>The levels (dBFS peaks) since the last call, how much it took out while the game played (dB), and its
    /// processing time as a share of one core.</summary>
    public (double Mic, double Reference, double Output, double? Removed, double Cpu) TakeStats()
    {
        lock (gate)
        {
            static double Db(double peak) => 20 * Math.Log10(Math.Max(peak, 1e-5));
            double? removed = inEnergy > 1e-6 ? 10 * Math.Log10(inEnergy / Math.Max(outEnergy, 1e-9)) : null;
            double audio = micFrames * 0.01;
            double cpu = audio > 0 ? procTicks / (double)Stopwatch.Frequency / audio * 100 : 0;
            var r = (Db(micPeak), Db(refPeak), Db(outPeak), removed, cpu);
            micPeak = refPeak = outPeak = inEnergy = outEnergy = 0;
            procTicks = micFrames = 0;
            return r;
        }
    }

    // ---------------------------------------------------------------- the capture threads

    /// <summary>Silence played where the game does: Windows' loopback gives nothing while nothing plays, and the two
    /// sounds would come out of step each time.</summary>
    private static WasapiOut? Awake(MMDevice device)
    {
        try
        {
            var player = new WasapiOut(device, AudioClientShareMode.Shared, true, 100);
            player.Init(new SilenceProvider(WaveFormat.CreateIeeeFloatWaveFormat(FrameSource.Hz, 2)));
            player.Play();
            return player;
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn("Audio → Noise: silence on " + device.FriendlyName + ": " + ex.Message);
            return null;
        }
    }

    private void OnReference(float[] frame, float[] second)
    {
        game?.Write(frame, second);
        double peak = Math.Max(Peak(frame), Peak(second));
        lock (gate) if (peak > refPeak) refPeak = peak;
    }

    private bool referenceActive;

    private void OnMic(float[] frame)
    {
        long t = Stopwatch.GetTimestamp();
        lock (apmGate)
        {
            if (apm == null || filter == null || cleaned.Length != frame.Length) return;
            game!.Read(left, right);
            Array.Copy(frame, working, frame.Length);
            delay!.Process(working);
            filter.Process(working, left, right);
            apm.ProcessCapture(working, cleaned);
        }
        t = Stopwatch.GetTimestamp() - t;
        var result = Bypass ? frame : cleaned;
        // (to the app before it's silenced for everyone else)
        AppAudio.HearMicrophone(result, FrameSource.Hz);
        float g = AppAudio.MicrophonePrivate ? 0 : Gain;
        double inE = 0, outE = 0, inPeak = Peak(frame);
        for (int i = 0; i < frame.Length; i++)
        {
            inE += frame[i] * frame[i];
            outE += cleaned[i] * cleaned[i];
        }
        Tell();
        double outPk = 0;
        lock (gate)
        {
            outBuffer?.Write(result, sent, g, ref outPk);
            listenBuffer?.Write(result, sent, g, ref outPk);
            sent = g;
            procTicks += t;
            micFrames++;
            if (inPeak > micPeak) micPeak = inPeak;
            if (outPk > outPeak) outPeak = outPk;
            // "taken out" counts only while the game is playing (its peak over -50 dB in the last 100 ms)
            referenceActive = refPeak > 0.003 || (referenceActive && micFrames % 10 != 0);
            if (referenceActive)
            {
                inEnergy += inE;
                outEnergy += outE;
            }
        }
    }

    private void Failed(Exception? ex)
    {
        if (!Running) return;
        Error = ex != null ? Message(ex) : T("A device went away");
        Logging.Log.Here.Warn("Audio → Noise: stopped: " + (ex?.Message ?? "a device went away"));
        Task.Run(Stop);
    }

    private static double Peak(float[] f)
    {
        float p = 0;
        foreach (var x in f) { float a = Math.Abs(x); if (a > p) p = a; }
        return p;
    }

    private static string Message(Exception ex) => ex is System.Runtime.InteropServices.COMException { HResult: unchecked((int)0x8889000A) }
        ? T("A device is in use by another program in exclusive mode")
        : ex.Message;

    private static MMDevice? Find(MMDeviceEnumerator devices, string id, DataFlow flow)
    {
        try
        {
            if (string.IsNullOrEmpty(id)) return devices.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            var d = devices.GetDevice(id);
            return d.State == DeviceState.Active ? d : null;
        }
        catch { return null; }
    }

    public void Dispose() => Stop();

    // ---------------------------------------------------------------- pieces

    [ThreadStatic] private static bool proAudio;

    /// <summary>This sound thread ahead of a busy game's (Windows' "Pro Audio" class), once.</summary>
    private static void ProAudio()
    {
        if (proAudio) return;
        proAudio = true;
        uint task = 0;
        if (AvSetMmThreadCharacteristics("Pro Audio", ref task) == 0) Thread.CurrentThread.Priority = ThreadPriority.Highest;
    }

    [System.Runtime.InteropServices.DllImport("avrt.dll", EntryPoint = "AvSetMmThreadCharacteristicsW", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern nint AvSetMmThreadCharacteristics(string task, ref uint index);

    private long checkedAt;
    private (int Dry, int Skipped, int Slips) told;

    /// <summary>Gaps in the last minute, in the log.</summary>
    private void Tell()
    {
        long now = Environment.TickCount64;
        if (now - checkedAt < 60_000) return;
        checkedAt = now;
        if (outBuffer is not { } o || game is not { } g) return;
        var seen = (o.Dry, o.Skipped, g.Slips);
        if (seen == told) return;
        string line = $"Audio → Noise: in the last minute, {seen.Dry - told.Dry} gap(s), {seen.Skipped - told.Skipped} skip(s), {seen.Slips - told.Slips} time(s) out of step with the game; {o.Cushion} ms kept ready";
        told = seen;
        Task.Run(() => Logging.Log.Here.Info(line));
    }

    /// <summary>A capture 10 ms at a time, of a mic or of what a device plays (NAudio's own loopback comes 60 ms at a
    /// time), at the rate asked for (Windows converts).</summary>
    private sealed class Capture : WasapiCapture
    {
        private readonly bool loopback;

        public Capture(MMDevice device, bool loopback) : base(device, true, 10)
        {
            this.loopback = loopback;
            if (loopback) WaveFormat = device.AudioClient.MixFormat;
            if (WaveFormat.SampleRate != FrameSource.Hz) WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(FrameSource.Hz, WaveFormat.Channels);
        }

        protected override AudioClientStreamFlags GetAudioClientStreamFlags() =>
            (loopback ? AudioClientStreamFlags.Loopback : 0) | AudioClientStreamFlags.AutoConvertPcm | AudioClientStreamFlags.SrcDefaultQuality;
    }

    /// <summary>What the game plays, waiting for the mic: read in step with it, sample for sample, so the way from one to the
    /// other stays the same for the filter.</summary>
    private sealed class GameQueue(int rate)
    {
        private readonly float[] l = new float[rate], r = new float[rate];
        private readonly int cushion = rate * 20 / 1000, high = rate * 100 / 1000;
        private int read, count;
        private bool primed;

        /// <summary>Times the two came out of step (it learns again after).</summary>
        public int Slips;

        public void Write(float[] left, float[] right)
        {
            lock (l)
                for (int i = 0; i < left.Length; i++)
                {
                    if (count == l.Length) { read = (read + 1) % l.Length; count--; }
                    int at = (read + count++) % l.Length;
                    l[at] = left[i];
                    r[at] = right[i];
                }
        }

        public void Read(float[] left, float[] right)
        {
            lock (l)
            {
                if (count > high)
                {
                    read = (read + count - cushion - left.Length) % l.Length;
                    count = cushion + left.Length;
                    Slips++;
                }
                if (primed && count < left.Length) Slips++;
                primed = primed ? count >= left.Length : count >= cushion + left.Length;
                if (!primed)
                {
                    Array.Clear(left);
                    Array.Clear(right);
                    return;
                }
                for (int i = 0; i < left.Length; i++)
                {
                    left[i] = l[read];
                    right[i] = r[read];
                    read = (read + 1) % l.Length;
                }
                count -= left.Length;
            }
        }
    }

    /// <summary>The mic a little later, so what the game plays is always known before the mic hears it.</summary>
    private sealed class MicDelay(int samples)
    {
        private readonly float[] ring = new float[samples];
        private int at;

        public void Process(float[] x)
        {
            for (int i = 0; i < x.Length; i++)
            {
                (x[i], ring[at]) = (ring[at], x[i]);
                at = (at + 1) % ring.Length;
            }
        }
    }

    /// <summary>A device's sound as 10 ms frames: a mic's as one channel (<see cref="ChannelPick"/>), what's played as left
    /// and right, on its capture thread.</summary>
    private sealed class FrameSource : IDisposable
    {
        public const int Hz = 48000;
        private static readonly Guid FloatFormat = new("00000003-0000-0010-8000-00aa00389b71");
        private readonly WasapiCapture capture;
        private readonly Action<float[], float[]> onFrame;
        private readonly int channels, bytes;
        private readonly bool isFloat;
        private readonly float[] frame, second, samples;
        private readonly (float Left, float Right)[] sides;
        private readonly bool isMic;
        private readonly ChannelPick? pick;
        private int fill;
        private volatile bool closed;

        public int Rate { get; }
        public event Action<Exception?>? Stopped;

        public FrameSource(MMDevice device, bool loopback, bool isMic, Action<float[], float[]> onFrame)
        {
            this.isMic = isMic;
            this.onFrame = onFrame;
            capture = new Capture(device, loopback);
            var f = capture.WaveFormat;
            channels = f.Channels;
            Rate = f.SampleRate;
            bytes = f.BitsPerSample / 8;
            isFloat = f.Encoding == WaveFormatEncoding.IeeeFloat || (f is WaveFormatExtensible x && x.SubFormat == FloatFormat);
            if (isFloat ? bytes != 4 : bytes is not (2 or 3 or 4)) throw new NotSupportedException($"{device.FriendlyName}: {f}");
            if (Rate % 100 != 0) throw new NotSupportedException($"{device.FriendlyName}: {Rate} Hz");
            frame = new float[Rate / 100];
            second = new float[Rate / 100];
            samples = new float[channels];
            // (front left and right, centre, bass, then left and right pairs, as Windows orders them)
            sides = channels == 1 ? [(1, 1)] : Enumerable.Range(0, channels).Select(c =>
                channels <= 2 || c < 2 || channels == 4 ? (c % 2 == 0 ? 1f : 0f, c % 2 == 1 ? 1f : 0f)
                : c is 2 or 3 ? (0.7f, 0.7f) : (c % 2 == 0 ? 0.7f : 0f, c % 2 == 1 ? 0.7f : 0f)).ToArray();
            if (isMic && channels > 1) pick = new ChannelPick(channels, Rate);
            capture.DataAvailable += OnData;
            // (raised later on the UI thread, so one closed for a restart says nothing)
            capture.RecordingStopped += (_, e) => { if (!closed) Stopped?.Invoke(e.Exception); };
        }

        public void Start() => capture.StartRecording();

        private void OnData(object? sender, WaveInEventArgs e)
        {
            ProAudio();
            int step = bytes * channels, n = e.BytesRecorded / step;
            var b = e.Buffer;
            for (int i = 0; i < n; i++)
            {
                int o = i * step;
                float a = 0, z = 0;
                for (int c = 0; c < channels; c++, o += bytes)
                {
                    float x = isFloat ? BitConverter.ToSingle(b, o) : bytes switch
                    {
                        2 => BitConverter.ToInt16(b, o) / 32768f,
                        3 => (b[o] | (b[o + 1] << 8) | ((sbyte)b[o + 2] << 16)) / 8388608f,
                        _ => BitConverter.ToInt32(b, o) / 2147483648f,
                    };
                    samples[c] = x;
                    a += x * sides[c].Left;
                    z += x * sides[c].Right;
                }
                frame[fill] = isMic ? pick?.Mix(samples) ?? samples[0] : a;
                second[fill++] = z;
                if (fill == frame.Length)
                {
                    fill = 0;
                    try { onFrame(frame, second); }
                    catch (Exception ex) { Logging.Log.Here.Warn("Audio → Noise: " + ex.Message); }
                }
            }
        }

        public void Dispose()
        {
            closed = true;
            capture.DataAvailable -= OnData;
            try { capture.StopRecording(); } catch { }
            try { capture.Dispose(); } catch { }
        }
    }

    /// <summary>
    /// The cleaned mic waiting to be played, as stereo float. The mic and the output keep their own clocks, so it
    /// drifts: past 80 ms more than its cushion waiting, it drops back to it; run dry (a gap), it waits for the cushion
    /// again, 20 ms bigger each time (40 to 140 ms), before playing on.
    /// </summary>
    private sealed class OutBuffer : IWaveProvider
    {
        private readonly float[] ring;
        private readonly int rate;
        private int target;
        private int read, count;
        private bool primed;

        public WaveFormat WaveFormat { get; }

        /// <summary>Times it ran dry, and dropped back.</summary>
        public int Dry, Skipped;
        public int Cushion => target * 1000 / rate;

        public OutBuffer(int rate)
        {
            this.rate = rate;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(rate, 2);
            ring = new float[rate];
            target = rate * 40 / 1000;
        }

        /// <summary>(from one gain to the next over the frame: no click)</summary>
        public void Write(float[] mono, float from, float to, ref double peak)
        {
            float gain = from, step = (to - from) / mono.Length;
            lock (ring)
            {
                foreach (var x in mono)
                {
                    gain += step;
                    float y = Math.Clamp(x * gain, -1f, 1f);
                    float a = Math.Abs(y);
                    if (a > peak) peak = a;
                    if (count == ring.Length) { read = (read + 1) % ring.Length; count--; }
                    ring[(read + count) % ring.Length] = y;
                    count++;
                }
            }
        }

        public int Read(byte[] buffer, int offset, int bytes)
        {
            ProAudio();
            int frames = bytes / 8;
            var span = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(buffer.AsSpan(offset, frames * 8));
            lock (ring)
            {
                if (count > target + rate * 80 / 1000)
                {
                    Skipped++;
                    read = (read + count - target) % ring.Length;
                    count = target;
                }
                if (!primed && count >= target) primed = true;
                int i = 0;
                if (primed)
                    for (; i < frames && count > 0; i++)
                    {
                        float y = ring[read];
                        read = (read + 1) % ring.Length;
                        count--;
                        span[2 * i] = span[2 * i + 1] = y;
                    }
                if (i < frames && primed)
                {
                    primed = false;
                    Dry++;
                    target = Math.Min(target + rate * 20 / 1000, rate * 140 / 1000);
                }
                for (; i < frames; i++) span[2 * i] = span[2 * i + 1] = 0;
            }
            return frames * 8;
        }
    }
}
