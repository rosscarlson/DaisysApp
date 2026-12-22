using System.IO;
using System.Text.Json;
using Microsoft.ML.OnnxRuntime;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// What an instrument plays, for its sheet: Spotify's Basic Pitch (Apache-2.0, `BasicPitch\LICENSE`, 230 KB, with the
/// module) on its WAV gives each of the 88 piano keys' "sounding" and "starting" chances 86 times a second; they're kept
/// in "&lt;stem&gt;.notes" (bytes) and turned into notes in the app (<see cref="NoteFinder"/>: instant, so a part can be
/// tried again other ways). Runs in the split's second copy (<see cref="SeparateTask"/>: "notes", folder, stem), on one
/// core: ~2 s a minute of song. The song's beats (<see cref="BeatFinder"/>) are found the first time, into beats.json.
/// </summary>
public static class Transcriber
{
    public const int Version = 1;
    public const int Rate = 22050, Hop = 256, Keys = 88, LowestKey = 21;
    private const int Window = 43844, Overlap = 30, Frames = 172, Kept = Frames - Overlap, Stride = Window - Overlap * Hop;

    private static class Names
    {
        public static readonly string[] In = { "serving_default_input_2:0" }, Out = { "StatefulPartitionedCall:1", "StatefulPartitionedCall:2" };
    }

    /// <summary>Frame n's time in the song (s): each window's kept frames span its stride.</summary>
    public static double Time(int frame) => frame * (double)Stride / (Kept * (double)Rate);

    public static int FrameAt(double seconds) => (int)Math.Round(seconds * Kept * (double)Rate / Stride);

    public static string NotesFile(string folder, string stem) => Path.Combine(folder, stem + ".notes");
    public static string BeatsFile(string folder) => Path.Combine(folder, "beats.json");

    private static string ModelPath => Path.Combine(Path.GetDirectoryName(typeof(Transcriber).Assembly.Location) ?? AppContext.BaseDirectory, "BasicPitch", "nmp.onnx");

    /// <summary>The song's beats if not found yet, then the stem's notes; progress 0–1.</summary>
    public static void Run(string folder, string stem, Action<double>? progress, Func<bool> cancelled)
    {
        if (BeatInfo.Load(folder) is not { Version: BeatFinder.Version })
        {
            var (mix, pitched) = ReadMix(folder);
            var beats = BeatFinder.Find(mix, pitched);
            File.WriteAllText(BeatsFile(folder), JsonSerializer.Serialize(beats));
        }
        progress?.Invoke(0.15);
        if (cancelled()) return;

        var audio = Mono22(LeadSplit.Read(Path.Combine(folder, stem + ".wav")));
        int length = audio.Length;
        // half an overlap of silence first (as Basic Pitch does), then windows a stride apart
        var padded = new float[length + Overlap * Hop / 2];
        Array.Copy(audio, 0, padded, Overlap * Hop / 2, length);
        int windows = Math.Max(1, (padded.Length + Stride - 1) / Stride);
        int total = (int)(length / (double)Stride * Kept);
        var note = new byte[total * Keys];
        var onset = new byte[total * Keys];

        using var options = new SessionOptions { IntraOpNumThreads = 1, InterOpNumThreads = 1, GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
        using var session = new InferenceSession(ModelPath, options);
        using var run = new RunOptions();
        var input = new float[Window];
        int at = 0;
        for (int w = 0; w < windows && at < total; w++)
        {
            if (cancelled()) return;
            Array.Clear(input);
            int start = w * Stride, n = Math.Min(Window, padded.Length - start);
            if (n > 0) Array.Copy(padded, start, input, 0, n);
            using var x = OrtValue.CreateTensorValueFromMemory(input, new long[] { 1, Window, 1 });
            using var outputs = session.Run(run, Names.In, new[] { x }, Names.Out);
            var nOut = outputs[0].GetTensorDataAsSpan<float>();   // (1, 172, 88)
            var oOut = outputs[1].GetTensorDataAsSpan<float>();
            for (int f = Overlap / 2; f < Frames - Overlap / 2 && at < total; f++, at++)
                for (int k = 0; k < Keys; k++)
                {
                    note[at * Keys + k] = ToByte(nOut[f * Keys + k]);
                    onset[at * Keys + k] = ToByte(oOut[f * Keys + k]);
                }
            progress?.Invoke(0.15 + 0.85 * (w + 1) / windows);
        }
        new Posteriors(total, note, onset).Save(NotesFile(folder, stem));
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)Math.Round(v * 255), 0, 255);

    /// <summary>The model's stems added up (the song) and without the drums (its harmony), mono at 22.05 kHz.</summary>
    private static (float[] Mix, float[] Pitched) ReadMix(string folder)
    {
        float[]? mix = null, pitched = null;
        foreach (var stem in Stems.All.Take(Stems.FromModel))
        {
            string path = Path.Combine(folder, stem.Id + ".wav");
            if (!File.Exists(path)) continue;
            var m = Mono22(LeadSplit.Read(path));
            mix ??= new float[m.Length];
            pitched ??= new float[m.Length];
            int n = Math.Min(m.Length, mix.Length);
            for (int i = 0; i < n; i++) mix[i] += m[i];
            if (stem.Id != "drums") for (int i = 0; i < n; i++) pitched[i] += m[i];
        }
        if (mix == null || pitched == null) throw new FileNotFoundException("No stems in " + folder);
        return (mix, pitched);
    }

    /// <summary>44.1 kHz stereo to 22.05 kHz mono: a windowed-sinc low-pass at 10 kHz, every other sample.</summary>
    public static float[] Mono22((float[] L, float[] R) s)
    {
        const int Taps = 64;
        var h = new float[2 * Taps + 1];
        double sum = 0;
        for (int i = -Taps; i <= Taps; i++)
        {
            double x = i * 2 * 10000.0 / 44100;
            double sinc = i == 0 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
            double win = 0.42 + 0.5 * Math.Cos(Math.PI * i / Taps) + 0.08 * Math.Cos(2 * Math.PI * i / Taps);
            h[i + Taps] = (float)(sinc * win);
            sum += sinc * win;
        }
        for (int i = 0; i < h.Length; i++) h[i] = (float)(h[i] / sum);
        int n = s.L.Length, outN = n / 2;
        var mono = new float[n];
        for (int i = 0; i < n; i++) mono[i] = 0.5f * (s.L[i] + s.R[i]);
        var y = new float[outN];
        for (int o = 0; o < outN; o++)
        {
            int c = 2 * o;
            float acc = 0;
            int lo = Math.Max(-Taps, -c), hi = Math.Min(Taps, n - 1 - c);
            for (int k = lo; k <= hi; k++) acc += h[k + Taps] * mono[c + k];
            y[o] = acc;
        }
        return y;
    }
}

/// <summary>Basic Pitch's output for a stem: per frame, 88 keys' sounding (Note) and starting (Onset) chances, 0–255.</summary>
public sealed class Posteriors
{
    private const int Magic = 0x314E5042; // "BPN1"
    public int Count { get; }
    public byte[] Note { get; }
    public byte[] Onset { get; }

    public Posteriors(int count, byte[] note, byte[] onset) { Count = count; Note = note; Onset = onset; }

    public void Save(string path)
    {
        string part = path + ".part";
        using (var w = new BinaryWriter(File.Create(part)))
        {
            w.Write(Magic);
            w.Write(Transcriber.Version);
            w.Write(Count);
            w.Write(Note);
            w.Write(Onset);
        }
        File.Move(part, path, true);
    }

    public static Posteriors? Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var r = new BinaryReader(File.OpenRead(path));
            if (r.ReadInt32() != Magic || r.ReadInt32() != Transcriber.Version) return null;
            int count = r.ReadInt32();
            var note = r.ReadBytes(count * Transcriber.Keys);
            var onset = r.ReadBytes(count * Transcriber.Keys);
            return note.Length == count * Transcriber.Keys && onset.Length == note.Length ? new Posteriors(count, note, onset) : null;
        }
        catch { return null; }
    }
}
