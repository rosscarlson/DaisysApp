using System.IO;
using DaisysApp.Shared.Audio;

namespace DaisysApp.Applets.AI;

/// <summary>
/// The microphone at 16 kHz, 16-bit, mono, from two places at once: the app's input (Settings → General → Audio) and the
/// cleaned microphone straight from Audio → Noise, which sends silence on while you talk to the app. The louder of them is
/// used. It keeps the last seconds, or everything once <see cref="Keep"/> is called, and hands the sound on as it comes
/// (<see cref="Heard"/>, on a sound thread). Safe from any thread.
/// </summary>
internal sealed class Ear : IDisposable
{
    public const int Rate = 16000, BytesPerSecond = Rate * 2;
    /// <summary>What's remembered while nothing is kept.</summary>
    private const int Before = 4 * BytesPerSecond;

    private readonly AppAudio.Recording recording;
    private readonly Task reading;
    private readonly Source device = new(), noise = new();
    private readonly object sync = new();
    private Source from;
    private bool keeping;
    private volatile bool disposed;

    /// <summary>The app's input as it was picked when this started ("" = Windows' default).</summary>
    public string Input { get; } = AppAudio.Settings.Input;

    /// <summary>50 ms or so of sound, from the source in use.</summary>
    public event Action<byte[]>? Heard;

    /// <summary>Your voice is coming from Audio → Noise (on a sound thread, once each time the sound is kept): the device itself isn't needed.</summary>
    public event Action? Direct;
    private bool told;

    public bool IsDirect { get { lock (sync) return Clearly; } }

    /// <summary>(Loud enough to be you, not a quiet moment in which the two can't be told apart.)</summary>
    private bool Clearly => from == noise && noise.Lately > 0.003 && Environment.TickCount64 - noise.Last < 500;

    /// <summary>How loud it is now, 0–1.</summary>
    public double Level => disposed ? 0 : Math.Min(1, Math.Sqrt(Math.Max(device.Now, noise.Now) * 4)); // (speech is about 0.02–0.2 RMS: the root spreads it over the range)

    /// <summary>The microphone went away (nothing for 3 s, not even silence).</summary>
    public bool Stalled => Environment.TickCount64 - Math.Max(device.Last, noise.Last) > 3000;

    /// <summary>Opens the microphone; throws if there's none.</summary>
    public Ear()
    {
        from = device;
        recording = AppAudio.Record(Rate, 1);
        AppAudio.MicrophoneHeard += FromNoise;
        reading = Task.Run(() =>
        {
            var part = new byte[Rate / 10]; // 50 ms
            for (int n; (n = recording.Read(part, 0, part.Length)) > 0;) Add(device, part[..n]);
        });
    }

    /// <summary>From here on, and this long before it, all of the sound is kept until <see cref="Take"/>.</summary>
    public void Keep(double secondsBefore)
    {
        lock (sync)
        {
            int before = (int)(secondsBefore * Rate) * 2;
            device.Trim(before);
            noise.Trim(before);
            keeping = true;
            told = false;
        }
    }

    /// <summary>What's kept so far, from the louder source.</summary>
    public (byte[] Sound, bool Clean) SoFar()
    {
        lock (sync)
        {
            byte[] d = device.Sound.ToArray(), n = noise.Sound.ToArray();
            return Loud(n) > Loud(d) ? (n, true) : (d, false);
        }
    }

    /// <summary>The last <paramref name="seconds"/>, kept or not (up to 4).</summary>
    public byte[] Last(double seconds)
    {
        byte[] all = SoFar().Sound;
        return all[^Math.Min(all.Length, (int)(seconds * Rate) * 2)..];
    }

    /// <summary>What was kept; nothing more is.</summary>
    public (byte[] Sound, bool Clean) Take()
    {
        lock (sync)
        {
            var all = SoFar();
            keeping = false;
            return all;
        }
    }

    /// <summary>Stops recording and waits for what the microphone still has.</summary>
    public async Task FinishAsync()
    {
        recording.Finish();
        await reading;
    }

    private void Add(Source s, byte[] part)
    {
        if (part.Length == 0) return;
        bool use, direct;
        lock (sync)
        {
            s.Last = Environment.TickCount64;
            s.Now = Math.Sqrt(Loud(part)) / 32768;
            s.Lately = Math.Max(s.Now, s.Lately * Math.Pow(0.5, part.Length / (double)BytesPerSecond));
            s.Sound.Write(part);
            if (!keeping && s.Sound.Length > 2 * Before) s.Trim(Before);
            // (Noise's, unless it has stopped or the microphone doesn't go through it: then the device is clearly louder)
            var other = from == device ? noise : device;
            if (s == other && (s == noise ? s.Lately * 2 >= device.Lately : s.Last - noise.Last > 500 || s.Lately > 0.001 && s.Lately > noise.Lately * 4)) from = s;
            use = s == from;
            direct = keeping && !told && Clearly;
            told |= direct;
        }
        if (direct) Direct?.Invoke();
        if (use && !disposed) Heard?.Invoke(part);
    }

    private static double Loud(byte[] sound)
    {
        double sum = 0;
        for (int i = 0; i + 1 < sound.Length; i += 2) { double v = BitConverter.ToInt16(sound, i); sum += v * v; }
        return sum / Math.Max(1, sound.Length / 2);
    }

    // ---------------------------------------------------------------- Audio → Noise's, to 16 kHz

    private const int Taps = 48;
    private readonly float[] last = new float[Taps], filter = new float[Taps];
    private readonly MemoryStream block = new();
    private int at, skip, rate;

    /// <summary>On Noise's sound thread.</summary>
    private void FromNoise(float[] samples, int hz)
    {
        if (disposed || hz % Rate != 0) return;
        if (rate != hz)
        {
            // (nothing above 7 kHz, which would fold back)
            rate = hz;
            double sum = 0;
            for (int i = 0; i < Taps; i++)
            {
                double x = i - (Taps - 1) / 2.0, c = 2 * 7000.0 / hz;
                filter[i] = (float)(Math.Sin(Math.PI * c * x) / (Math.PI * x) * (0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (Taps - 1))));
                sum += filter[i];
            }
            for (int i = 0; i < Taps; i++) filter[i] /= (float)sum;
        }
        foreach (float s in samples)
        {
            last[at] = s;
            at = (at + 1) % Taps;
            if (++skip < hz / Rate) continue;
            skip = 0;
            float y = 0;
            for (int i = 0; i < Taps; i++) y += last[(at + i) % Taps] * filter[i];
            short v = (short)Math.Clamp(y * 32767, short.MinValue, short.MaxValue);
            block.WriteByte((byte)v);
            block.WriteByte((byte)(v >> 8));
        }
        if (block.Length < BytesPerSecond / 20) return;
        Add(noise, block.ToArray());
        block.SetLength(0);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        AppAudio.MicrophoneHeard -= FromNoise;
        recording.Dispose();
    }

    private sealed class Source
    {
        public readonly MemoryStream Sound = new();
        /// <summary>When it last gave sound, and how loud it is now and has been lately (RMS).</summary>
        public long Last = Environment.TickCount64;
        public double Now, Lately;

        public void Trim(int bytes)
        {
            if (Sound.Length <= bytes) return;
            byte[] end = Sound.GetBuffer().AsSpan((int)Sound.Length - bytes, bytes).ToArray();
            Sound.SetLength(0);
            Sound.Write(end);
        }
    }
}
