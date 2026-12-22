using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using DaisysApp.Shell;
using Microsoft.ML.OnnxRuntime;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Splits a song into its instruments, in a second copy of the app (Core's ModuleTasks: the model takes a GB or two of
/// memory and the GPU's libraries load only there, and a failure can't take the app down). Arguments: the song, the
/// song's folder (written to), the model, "cpu" or "cuda", the GPU pack's folder. It writes progress.txt ("done total")
/// as it goes, a WAV per instrument (16-bit, 44.1 kHz stereo), peaks.bin (each one's loudness for the lanes) and last
/// result.json; a file "cancel" in the folder stops it.
/// </summary>
public sealed class SeparateTask : IModuleTask
{
    public const int Rate = 44100;
    private const int Segment = 343980; // the model's 7.8 s
    public const int PeakBlock = 1024;

    private static class Names
    {
        public static readonly string[] In = { "mix" }, Out = { "stems" };
    }

    public int Run(string[] args)
    {
        // (a split on the CPU takes every core for a minute or two: what the user's doing comes first)
        try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
        if (args is ["sax", var songFolder]) return Sax(songFolder);
        if (args is ["notes", var notesFolder, var stem]) return Notes(notesFolder, stem);
        if (args.Length < 5) return 2;
        string input = args[0], folder = args[1], model = args[2], engine = args[3], gpuFolder = args[4];
        var result = new SeparationResult();
        var started = DateTime.UtcNow;
        try
        {
            Directory.CreateDirectory(folder);
            Progress(folder, 0, 0);
            bool cuda = engine == "cuda" && GpuPack.IsInstalled(gpuFolder);
            FindRuntime(cuda ? gpuFolder : null);
            var (left, right) = Decode(input);
            result.Frames = left.Length;
            result.DecodeSeconds = (DateTime.UtcNow - started).TotalSeconds;
            using var session = Open(model, cuda, out string used, out string? fallback);
            result.LoadSeconds = (DateTime.UtcNow - started).TotalSeconds - result.DecodeSeconds;
            result.Engine = used;
            result.Note = fallback;
            Separate(session, left, right, folder);
            result.Seconds = (DateTime.UtcNow - started).TotalSeconds;
            result.Ok = !File.Exists(Path.Combine(folder, "cancel"));
            if (!result.Ok) result.Note = "cancelled";
        }
        catch (Exception ex)
        {
            result.Ok = false;
            result.Note = ex.GetType().Name + ": " + ex.Message;
            Logging.ErrorLog.Write("Music → Tracker: splitting " + Path.GetFileName(input), ex);
        }
        File.WriteAllText(Path.Combine(folder, "result.json"), JsonSerializer.Serialize(result));
        return result.Ok ? 0 : 1;
    }

    /// <summary>"sax" and a song's folder: the lead taken out of Other and Guitar (<see cref="LeadSplit"/>), progress.txt in thousandths, sax.json last.</summary>
    private static int Sax(string folder)
    {
        var result = new SeparationResult();
        var started = DateTime.UtcNow;
        try
        {
            var r = LeadSplit.Run(folder, f => Progress(folder, (int)(f * 1000), 1000));
            result.Ok = true;
            result.Note = $"a lead {r.VoicedShare:P0} of the time, {r.SaxShare:P0} of Other and Guitar";
        }
        catch (Exception ex)
        {
            result.Note = ex.GetType().Name + ": " + ex.Message;
            Logging.ErrorLog.Write("Music → Tracker: finding the sax in " + folder, ex);
        }
        result.Seconds = (DateTime.UtcNow - started).TotalSeconds;
        File.WriteAllText(Path.Combine(folder, "sax.json"), JsonSerializer.Serialize(result));
        return result.Ok ? 0 : 1;
    }

    /// <summary>"notes", a song's folder and a stem: its notes (<see cref="Transcriber"/>), progress.txt in thousandths, notes.json last.</summary>
    private static int Notes(string folder, string stem)
    {
        var result = new SeparationResult();
        var started = DateTime.UtcNow;
        try
        {
            FindRuntime(null);
            string cancel = Path.Combine(folder, "cancel");
            Transcriber.Run(folder, stem, f => Progress(folder, (int)(f * 1000), 1000), () => File.Exists(cancel));
            result.Ok = !File.Exists(cancel);
            if (!result.Ok) result.Note = "cancelled";
        }
        catch (Exception ex)
        {
            result.Note = ex.GetType().Name + ": " + ex.Message;
            Logging.ErrorLog.Write("Music → Tracker: the notes of " + stem + " in " + folder, ex);
        }
        result.Seconds = (DateTime.UtcNow - started).TotalSeconds;
        File.WriteAllText(Path.Combine(folder, "notes.json"), JsonSerializer.Serialize(result));
        return result.Ok ? 0 : 1;
    }

    // ---------------------------------------------------------------- ONNX Runtime

    /// <summary>
    /// Points ONNX Runtime at its native DLL: the GPU pack's (its CUDA build, with NVIDIA's libraries beside it) or the
    /// module's own (CPU), since a module's runtimes folder isn't looked in by name.
    /// </summary>
    internal static void FindRuntime(string? gpu)
    {
        string module = Path.GetDirectoryName(typeof(SeparateTask).Assembly.Location) ?? AppContext.BaseDirectory;
        string dll = gpu != null ? Path.Combine(gpu, "onnxruntime.dll") : Path.Combine(module, "runtimes", "win-x64", "native", "onnxruntime.dll");
        if (gpu != null)
        {
            // (cuDNN loads its parts by name: the pack's folder is searched first)
            SetDllDirectory(gpu);
            Environment.SetEnvironmentVariable("PATH", gpu + ";" + Environment.GetEnvironmentVariable("PATH"));
        }
        NativeLibrary.SetDllImportResolver(typeof(InferenceSession).Assembly, (name, _, _) =>
            name.StartsWith("onnxruntime", StringComparison.OrdinalIgnoreCase) && File.Exists(dll) ? NativeLibrary.Load(dll) : 0);
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDllDirectory(string path);

    private static InferenceSession Open(string model, bool cuda, out string used, out string? fallback)
    {
        fallback = null;
        if (cuda)
        {
            try
            {
                var o = new SessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
                o.AppendExecutionProvider_CUDA(0);
                var s = new InferenceSession(model, o);
                used = "cuda";
                return s;
            }
            catch (Exception ex)
            {
                fallback = "GPU: " + ex.Message;
                Logging.Log.Here.Warn("Music → Tracker: the GPU couldn't be used, so the CPU splits it: " + ex.Message);
            }
        }
        used = "cpu";
        return new InferenceSession(model, new SessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL });
    }

    // ---------------------------------------------------------------- the song

    /// <summary>Any file Windows plays (MP3, M4A, FLAC, WAV, WMA…), as 44.1 kHz stereo.</summary>
    private static (float[] Left, float[] Right) Decode(string path)
    {
        using var reader = new MediaFoundationReader(path);
        ISampleProvider p = reader.ToSampleProvider();
        if (p.WaveFormat.Channels == 1) p = new MonoToStereoSampleProvider(p);
        else if (p.WaveFormat.Channels > 2) p = new MultiplexingSampleProvider(new[] { p }, 2);
        if (p.WaveFormat.SampleRate != Rate) p = new WdlResamplingSampleProvider(p, Rate);
        var l = new List<float>(Rate * 300);
        var r = new List<float>(Rate * 300);
        var buf = new float[Rate * 2];
        int n;
        while ((n = p.Read(buf, 0, buf.Length)) > 0)
            for (int i = 0; i + 1 < n; i += 2) { l.Add(buf[i]); r.Add(buf[i + 1]); }
        if (l.Count == 0) throw new InvalidDataException("No sound in the file");
        return (l.ToArray(), r.ToArray());
    }

    /// <summary>
    /// The model on 7.8 s windows overlapping by a quarter, cross-faded (as its reference code), each instrument written as
    /// its windows finish, so memory stays a window's worth whatever the song's length.
    /// </summary>
    private static void Separate(InferenceSession session, float[] left, float[] right, string folder)
    {
        int total = left.Length, overlap = Segment / 4, stride = Segment - overlap;
        int chunks = Math.Max(1, (total + stride - 1) / stride);
        int stems = Stems.FromModel;
        var window = new float[Segment];
        for (int i = 0; i < Segment; i++) window[i] = 1;
        for (int i = 0; i < overlap; i++) { float f = overlap == 1 ? 1 : (float)i / (overlap - 1); window[i] = f; window[Segment - 1 - i] = f; }

        var format = new WaveFormat(Rate, 16, 2);
        var writers = Stems.All.Take(stems).Select(s => new WaveFileWriter(Path.Combine(folder, s.Id + ".wav"), format)).ToArray();
        var peaks = Stems.All.Take(stems).Select(_ => new List<float>(total / PeakBlock + 1)).ToArray();
        var peakNow = new float[stems];
        int peakCount = 0;
        // what's been added up but isn't finished yet, from 'pendingStart' on
        var acc = new float[stems * 2][];
        for (int i = 0; i < acc.Length; i++) acc[i] = new float[Segment];
        var weight = new float[Segment];
        var input = new float[2 * Segment];
        var outBuf = new float[Segment * 2];
        using var run = new RunOptions();
        try
        {
            for (int c = 0; c < chunks; c++)
            {
                if (File.Exists(Path.Combine(folder, "cancel"))) return;
                int start = c * stride, len = Math.Min(Segment, total - start);
                Array.Clear(input);
                Array.Copy(left, start, input, 0, len);
                Array.Copy(right, start, input, Segment, len);
                using (var mix = OrtValue.CreateTensorValueFromMemory(input, new long[] { 1, 2, Segment }))
                using (var outputs = session.Run(run, Names.In, new[] { mix }, Names.Out))
                {
                    var o = outputs[0].GetTensorDataAsSpan<float>(); // (1, stems, 2, Segment)
                    for (int s = 0; s < stems; s++)
                        for (int ch = 0; ch < 2; ch++)
                        {
                            var a = acc[s * 2 + ch];
                            var src = o.Slice((s * 2 + ch) * Segment, len);
                            for (int i = 0; i < len; i++) a[i] += src[i] * window[i];
                        }
                    for (int i = 0; i < len; i++) weight[i] += window[i];
                }
                // finished: up to where the next window starts (all of it, for the last)
                int done = c == chunks - 1 ? len : stride;
                for (int s = 0; s < stems; s++)
                {
                    float[] l = acc[s * 2], r = acc[s * 2 + 1];
                    for (int i = 0; i < done; i++)
                    {
                        float w = Math.Max(weight[i], 1e-8f);
                        float a = Math.Clamp(l[i] / w, -1f, 1f), bb = Math.Clamp(r[i] / w, -1f, 1f);
                        outBuf[2 * i] = a;
                        outBuf[2 * i + 1] = bb;
                    }
                    writers[s].WriteSamples(outBuf, 0, done * 2);
                }
                // the lanes' loudness, a value per PeakBlock frames
                for (int i = 0; i < done; i++)
                {
                    float w = Math.Max(weight[i], 1e-8f);
                    for (int s = 0; s < stems; s++)
                    {
                        float v = Math.Max(Math.Abs(acc[s * 2][i]), Math.Abs(acc[s * 2 + 1][i])) / w;
                        if (v > peakNow[s]) peakNow[s] = v;
                    }
                    if (++peakCount == PeakBlock)
                    {
                        for (int s = 0; s < stems; s++) { peaks[s].Add(peakNow[s]); peakNow[s] = 0; }
                        peakCount = 0;
                    }
                }
                // what's left moves down to the start
                int keep = Segment - done;
                foreach (var a in acc)
                {
                    Array.Copy(a, done, a, 0, keep);
                    Array.Clear(a, keep, Segment - keep);
                }
                Array.Copy(weight, done, weight, 0, keep);
                Array.Clear(weight, keep, Segment - keep);
                Progress(folder, c + 1, chunks);
            }
            if (peakCount > 0) for (int s = 0; s < stems; s++) peaks[s].Add(peakNow[s]);
            Peaks.Write(Path.Combine(folder, "peaks.bin"), peaks.Select(p => p.ToArray()).ToArray());
        }
        finally
        {
            foreach (var w in writers) w.Dispose();
        }
    }

    private static void Progress(string folder, int done, int total)
    {
        try { File.WriteAllText(Path.Combine(folder, "progress.txt"), $"{done} {total}"); } catch { }
    }
}

/// <summary>What the split wrote last (result.json).</summary>
public sealed class SeparationResult
{
    public bool Ok { get; set; }
    public string Engine { get; set; } = "";
    public double Seconds { get; set; }
    public long Frames { get; set; }
    /// <summary>How long reading the song and loading the model took, of <see cref="Seconds"/>.</summary>
    public double DecodeSeconds { get; set; }
    public double LoadSeconds { get; set; }
    public string? Note { get; set; }
}

/// <summary>Each instrument's loudness, a value per <see cref="SeparateTask.PeakBlock"/> frames: drawn in its lane.</summary>
public static class Peaks
{
    public static void Write(string path, float[][] lanes)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write(lanes.Length);
        foreach (var lane in lanes)
        {
            w.Write(lane.Length);
            foreach (var v in lane) w.Write(v);
        }
    }

    public static float[][]? Read(string path)
    {
        try
        {
            using var r = new BinaryReader(File.OpenRead(path));
            int n = r.ReadInt32();
            var lanes = new float[n][];
            for (int i = 0; i < n; i++)
            {
                int len = r.ReadInt32();
                lanes[i] = new float[len];
                for (int j = 0; j < len; j++) lanes[i][j] = r.ReadSingle();
            }
            return lanes;
        }
        catch { return null; }
    }
}
