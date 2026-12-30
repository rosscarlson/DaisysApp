using System.Diagnostics;
using DaisysApp.Shared.Audio;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// Audio → Noise's audio: the mic captured (WASAPI, shared, so Voicemeeter and Discord keep it too), what the game
/// plays captured as the reference (a playback device's loopback, or a recording device such as a Voicemeeter Out B),
/// both fed to WebRTC's echo canceller 10 ms at a time on their own capture threads, and the cleaned mic played to
/// the output picked (and to the app's output while Listen is on). No device's settings or Windows' defaults change.
/// </summary>
public sealed class NoiseEngine : IDisposable
{
    private readonly object gate = new();
    /// <summary>Held while the canceller works on a frame, so it isn't freed under one.</summary>
    private readonly object apmGate = new();
    private WebRtcApm? apm;
    private FrameSource? mic, reference;
    private OutBuffer? outBuffer, listenBuffer;
    private WasapiOut? output, listen;
    private float[] cleaned = Array.Empty<float>();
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
                mic = new FrameSource(micDevice, false, true, OnMic);
                reference = new FrameSource(refDevice, !refIsInput, false, OnReference);
                apm = new WebRtcApm(mic.Rate, reference.Rate, s.Noise, s.AutoGain, s.KeepVoice);
                cleaned = new float[apm.CaptureFrame];
                outBuffer = new OutBuffer(mic.Rate);
                output = new WasapiOut(outDevice, AudioClientShareMode.Shared, true, 20);
                output.Init(outBuffer);
                Gain = (float)s.Gain;
                procTicks = micFrames = 0;
            }
            mic.Stopped += Failed;
            reference.Stopped += Failed;
            var player = output;
            output.PlaybackStopped += (_, e) => { if (e.Exception != null && output == player) Failed(e.Exception); };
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
        FrameSource? m, r;
        WasapiOut? o, l;
        WebRtcApm? a;
        lock (gate)
        {
            (m, r, o, l, a) = (mic, reference, output, listen, apm);
            mic = reference = null;
            output = listen = null;
            apm = null;
            outBuffer = listenBuffer = null;
        }
        m?.Dispose();
        r?.Dispose();
        try { o?.Dispose(); } catch { }
        try { l?.Dispose(); } catch { }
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

    private void OnReference(float[] frame)
    {
        long t = Stopwatch.GetTimestamp();
        lock (apmGate)
        {
            if (apm == null) return;
            apm.ProcessRender(frame);
        }
        t = Stopwatch.GetTimestamp() - t;
        double peak = Peak(frame);
        lock (gate)
        {
            procTicks += t;
            if (peak > refPeak) refPeak = peak;
        }
    }

    private bool referenceActive;

    private void OnMic(float[] frame)
    {
        long t = Stopwatch.GetTimestamp();
        lock (apmGate)
        {
            if (apm == null || cleaned.Length != frame.Length) return;
            apm.ProcessCapture(frame, cleaned);
        }
        t = Stopwatch.GetTimestamp() - t;
        var result = Bypass ? frame : cleaned;
        float g = Gain;
        double inE = 0, outE = 0, inPeak = Peak(frame);
        for (int i = 0; i < frame.Length; i++)
        {
            inE += frame[i] * frame[i];
            outE += cleaned[i] * cleaned[i];
        }
        double outPk = 0;
        lock (gate)
        {
            outBuffer?.Write(result, g, ref outPk);
            listenBuffer?.Write(result, g, ref outPk);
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

    /// <summary>A device's sound as mono 10 ms frames at its own rate (a mic's by <see cref="ChannelPick"/>, what's
    /// played averaged), on its capture thread.</summary>
    private sealed class FrameSource : IDisposable
    {
        private static readonly Guid FloatFormat = new("00000003-0000-0010-8000-00aa00389b71");
        private readonly WasapiCapture capture;
        private readonly Action<float[]> onFrame;
        private readonly int channels, bytes;
        private readonly bool isFloat;
        private readonly float[] frame, samples;
        private readonly ChannelPick? pick;
        private int fill;
        private volatile bool closed;

        public int Rate { get; }
        public event Action<Exception?>? Stopped;

        public FrameSource(MMDevice device, bool loopback, bool isMic, Action<float[]> onFrame)
        {
            this.onFrame = onFrame;
            capture = loopback ? new WasapiLoopbackCapture(device) : new WasapiCapture(device, true, 10);
            var f = capture.WaveFormat;
            channels = f.Channels;
            Rate = f.SampleRate;
            bytes = f.BitsPerSample / 8;
            isFloat = f.Encoding == WaveFormatEncoding.IeeeFloat || (f is WaveFormatExtensible x && x.SubFormat == FloatFormat);
            if (isFloat ? bytes != 4 : bytes is not (2 or 3 or 4)) throw new NotSupportedException($"{device.FriendlyName}: {f}");
            if (Rate % 100 != 0) throw new NotSupportedException($"{device.FriendlyName}: {Rate} Hz");
            frame = new float[Rate / 100];
            samples = new float[channels];
            if (isMic && channels > 1) pick = new ChannelPick(channels, Rate);
            capture.DataAvailable += OnData;
            // (raised later on the UI thread, so one closed for a restart says nothing)
            capture.RecordingStopped += (_, e) => { if (!closed) Stopped?.Invoke(e.Exception); };
        }

        public void Start() => capture.StartRecording();

        private void OnData(object? sender, WaveInEventArgs e)
        {
            int step = bytes * channels, n = e.BytesRecorded / step;
            var b = e.Buffer;
            float scale = 1f / channels;
            for (int i = 0; i < n; i++)
            {
                int o = i * step;
                float sum = 0;
                for (int c = 0; c < channels; c++, o += bytes)
                {
                    float x = isFloat ? BitConverter.ToSingle(b, o) : bytes switch
                    {
                        2 => BitConverter.ToInt16(b, o) / 32768f,
                        3 => (b[o] | (b[o + 1] << 8) | ((sbyte)b[o + 2] << 16)) / 8388608f,
                        _ => BitConverter.ToInt32(b, o) / 2147483648f,
                    };
                    samples[c] = x;
                    sum += x;
                }
                frame[fill++] = pick?.Mix(samples) ?? sum * scale;
                if (fill == frame.Length)
                {
                    fill = 0;
                    try { onFrame(frame); }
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
    /// drifts: past 120 ms waiting it drops back to 40 ms; run dry, it waits for 40 ms again before playing on.
    /// </summary>
    private sealed class OutBuffer : IWaveProvider
    {
        private readonly float[] ring;
        private readonly int target, high;
        private int read, count;
        private bool primed;

        public WaveFormat WaveFormat { get; }

        public OutBuffer(int rate)
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(rate, 2);
            ring = new float[rate];
            target = rate * 40 / 1000;
            high = rate * 120 / 1000;
        }

        public void Write(float[] mono, float gain, ref double peak)
        {
            lock (ring)
            {
                foreach (var x in mono)
                {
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
            int frames = bytes / 8;
            var span = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(buffer.AsSpan(offset, frames * 8));
            lock (ring)
            {
                if (count > high)
                {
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
                if (i < frames) primed = false;
                for (; i < frames; i++) span[2 * i] = span[2 * i + 1] = 0;
            }
            return frames * 8;
        }
    }
}
