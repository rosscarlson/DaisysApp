using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using DaisysApp.Shared.Network;
using DaisysApp.Shell;
using SherpaOnnx;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Speech to text on this PC (since 4.35.1e): NVIDIA's Parakeet TDT 0.6B v2 (English, CC-BY-4.0) in sherpa-onnx's 8-bit
/// export, downloaded the first time it's needed (660 MB). It runs in a second copy of the app (<see cref="SpeechTask"/>):
/// its memory goes when it isn't used, a crash in it can't take the sessions down, and its ONNX Runtime can't clash with
/// another module's. Safe from any thread.
/// </summary>
internal static class SpeechModel
{
    // (one revision, so the checksums always fit)
    private const string Source = "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8/resolve/c71fb9dd741f3f98f5149db796c59affd29341f3/";
    private static readonly (string Name, long Size, string Sha256)[] Files =
    {
        ("tokens.txt", 9384, "ec182b70dd42113aff6c5372c75cac58c952443eb22322f57bbd7f53977d497d"),
        ("joiner.int8.onnx", 1739080, "77a29f3e5ac7d37074e0af465391b80f314015d5b97f0f90c6c7767f1d56f428"),
        ("decoder.int8.onnx", 7257753, "4d097bae3bac5c96018d5293ba39f1b657296102b142affda40378f38b020f41"),
        ("encoder.int8.onnx", 652282309, "928beda4b0aeebed5f577a60d7047a798228073fc3d32782ed3e7526f5760353"),
    };

    /// <summary>Unloaded after this long unused (it holds most of a GB; loading again takes a few seconds, while you talk).</summary>
    private static readonly TimeSpan Kept = TimeSpan.FromMinutes(10);

    private static readonly object sync = new();
    private static readonly SemaphoreSlim gate = new(1, 1);
    private static readonly Timer unload = new(_ => Unload());
    private static Task? getting;
    private static NamedPipeServerStream? engine;

    public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "Speech", "parakeet-tdt-0.6b-v2-int8");

    /// <summary>It knows only English: in another Windows language, Windows' own recognizer is used.</summary>
    public static bool Fits => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public static bool Ready => Files.All(Have);

    /// <summary>How much of it is downloaded, 0–100, while it is.</summary>
    public static int? Percent { get; private set; }

    /// <summary>The download moved on, ended or failed (on any thread).</summary>
    public static event Action? Changed;

    private static bool Have((string Name, long Size, string Sha256) f) => new FileInfo(Path.Combine(Folder, f.Name)) is { Exists: true } i && i.Length == f.Size;

    /// <summary>Downloads what's missing of it (one download, however many ask).</summary>
    public static Task Get()
    {
        lock (sync)
        {
            if (getting is { IsCompleted: false }) return getting;
            if (Ready) return Task.CompletedTask;
            Percent = 0;
            return getting = Task.Run(Fetch);
        }
    }

    private static async Task Fetch()
    {
        try
        {
            var clock = Stopwatch.StartNew();
            long total = Files.Sum(f => f.Size), before = 0;
            foreach (var f in Files)
            {
                long start = before;
                if (!Have(f)) await Download.File(Source + f.Name, Path.Combine(Folder, f.Name), f.Sha256, (done, _) => Report((int)((start + done) * 100 / total)), CancellationToken.None);
                before += f.Size;
            }
            Logging.Log.Here.Info($"Speech model downloaded in {clock.Elapsed.TotalSeconds:0} s");
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"Speech model download: {ex.Message}");
            throw;
        }
        finally
        {
            Percent = null;
            Changed?.Invoke();
        }
    }

    private static void Report(int percent)
    {
        if (percent == Percent) return;
        Percent = percent;
        Changed?.Invoke();
    }

    /// <summary>Loads it ahead of its use (it takes a few seconds, while you're still talking).</summary>
    public static void Warm() => Task.Run(async () =>
    {
        if (!Fits || !Ready) return;
        await gate.WaitAsync();
        try { await Load(); }
        catch (Exception ex) { Logging.Log.Here.Warn($"Loading the speech model: {ex.Message}"); Drop(); }
        finally { gate.Release(); }
    });

    /// <summary>The words in 16 kHz mono 16-bit sound ("" if none).</summary>
    public static async Task<string> Recognize(byte[] sound)
    {
        await gate.WaitAsync();
        try
        {
            for (int tries = 1; ; tries++)
                try
                {
                    var pipe = await Load();
                    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30 + sound.Length / 32000));
                    byte[] length = new byte[4];
                    BinaryPrimitives.WriteInt32LittleEndian(length, sound.Length);
                    await pipe.WriteAsync(length, limit.Token);
                    await pipe.WriteAsync(sound, limit.Token);
                    return await Reply(pipe, limit.Token);
                }
                // (it ended or hangs: once more with a new one)
                catch (Exception ex) when (tries == 1)
                {
                    Logging.Log.Here.Warn($"Speech model: {ex.Message}; starting it again");
                    Drop();
                }
                catch { Drop(); throw; }
        }
        finally { gate.Release(); }
    }

    /// <summary>The second copy running with the model loaded (inside the gate).</summary>
    private static async Task<NamedPipeServerStream> Load()
    {
        unload.Change(Kept, Timeout.InfiniteTimeSpan);
        if (engine is { IsConnected: true }) return engine;
        Drop();
        var clock = Stopwatch.StartNew();
        string name = $"{AppPaths.ShortName}.Speech.{Guid.NewGuid():N}";
        var pipe = engine = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var run = Task.Run(() => ModuleTasks.RunAsync<SpeechTask>([name, Folder], elevated: false));
        var connected = pipe.WaitForConnectionAsync(limit.Token);
        if (await Task.WhenAny(connected, run) == run) throw new InvalidOperationException($"the speech model's process ended ({await run})");
        await connected;
        await Reply(pipe, limit.Token);
        Logging.Log.Here.Info($"Speech model loaded in {clock.ElapsedMilliseconds} ms");
        return pipe;
    }

    private static async Task<string> Reply(Stream pipe, CancellationToken cancel)
    {
        byte[] head = new byte[5];
        await pipe.ReadExactlyAsync(head, cancel);
        byte[] text = new byte[BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(1))];
        await pipe.ReadExactlyAsync(text, cancel);
        string s = Encoding.UTF8.GetString(text);
        return head[0] == 0 ? s : throw new InvalidOperationException(s);
    }

    private static async void Unload()
    {
        await gate.WaitAsync();
        try
        {
            if (engine != null) Logging.Log.Here.Info("Speech model unloaded (not used for a while)");
            Drop();
        }
        finally { gate.Release(); }
    }

    /// <summary>Its pipe closed is what ends the second copy, so it also goes with the app.</summary>
    private static void Drop()
    {
        try { engine?.Dispose(); } catch { }
        engine = null;
    }
}

/// <summary>
/// The speech model's process (Core's ModuleTasks). Arguments: the pipe, the model's folder. It says when it's loaded,
/// then for each recording (its length, then 16 kHz mono 16-bit sound) answers with the words, until the pipe closes. An
/// answer is a byte (0: right, 1: an error's message), a length and UTF-8 text.
/// </summary>
public sealed class SpeechTask : IModuleTask
{
    private const int Rate = 16000;

    public int Run(string[] args)
    {
        if (args.Length < 2) return 2;
        using var pipe = new NamedPipeClientStream(".", args[0], PipeDirection.InOut, PipeOptions.CurrentUserOnly);
        pipe.Connect(15000);
        OfflineRecognizer model;
        try { model = Open(args[1]); }
        catch (Exception ex) { Say(pipe, 1, ex.Message); return 1; }
        using (model)
            try
            {
                Say(pipe, 0, "");
                byte[] length = new byte[4];
                while (pipe.ReadAtLeast(length, 4, throwOnEndOfStream: false) == 4)
                {
                    byte[] sound = new byte[BinaryPrimitives.ReadInt32LittleEndian(length)];
                    pipe.ReadExactly(sound);
                    try { Say(pipe, 0, Words(model, sound)); }
                    catch (Exception ex) when (ex is not IOException) { Say(pipe, 1, ex.Message); }
                }
            }
            catch (IOException) { } // (the app closed it, or has gone)
        return 0;
    }

    /// <summary>The module's own ONNX Runtime, loaded first: Windows has an older one in System32 that would be found by its name.</summary>
    internal static void LoadNative()
    {
        string native = Path.Combine(Path.GetDirectoryName(typeof(SpeechTask).Assembly.Location)!, "runtimes", "win-x64", "native");
        NativeLibrary.Load(Path.Combine(native, "onnxruntime.dll"));
        nint api = NativeLibrary.Load(Path.Combine(native, "sherpa-onnx-c-api.dll"));
        NativeLibrary.SetDllImportResolver(typeof(OfflineRecognizer).Assembly, (name, _, _) => name.StartsWith("sherpa-onnx-c-api") ? api : 0);
    }

    private static OfflineRecognizer Open(string folder)
    {
        LoadNative();
        var c = new OfflineRecognizerConfig();
        c.FeatConfig.SampleRate = Rate;
        c.FeatConfig.FeatureDim = 80;
        c.ModelConfig.Transducer.Encoder = Path.Combine(folder, "encoder.int8.onnx");
        c.ModelConfig.Transducer.Decoder = Path.Combine(folder, "decoder.int8.onnx");
        c.ModelConfig.Transducer.Joiner = Path.Combine(folder, "joiner.int8.onnx");
        c.ModelConfig.Tokens = Path.Combine(folder, "tokens.txt");
        c.ModelConfig.ModelType = "nemo_transducer";
        // (half the cores, up to four: a game is likely running)
        c.ModelConfig.NumThreads = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        c.ModelConfig.Debug = 0;
        c.DecodingMethod = "greedy_search";
        var model = new OfflineRecognizer(c);
        // (the first run is slow: done now, not on your first words)
        Words(model, new byte[Rate * 2]);
        return model;
    }

    private static string Words(OfflineRecognizer model, byte[] sound)
    {
        var samples = new float[sound.Length / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(sound, i * 2) / 32768f;
        var words = new List<string>();
        for (int at = 0; at < samples.Length;)
        {
            int end = Cut(samples, at);
            using var stream = model.CreateStream();
            stream.AcceptWaveform(Rate, samples[at..end]);
            model.Decode(stream);
            if (stream.Result.Text.Trim() is { Length: > 0 } t) words.Add(t);
            at = end;
        }
        return string.Join(" ", words);
    }

    /// <summary>Where a part that starts here ends: a long recording is cut at the quietest moment 40–60 s on (its memory grows with length).</summary>
    private static int Cut(float[] s, int at)
    {
        if (s.Length - at <= Rate * 60) return s.Length;
        const int part = Rate / 5;
        int best = at + Rate * 60;
        double least = double.MaxValue;
        for (int i = at + Rate * 40; i + part <= at + Rate * 60; i += part / 2)
        {
            double sum = 0;
            for (int j = i; j < i + part; j++) sum += s[j] * s[j];
            if (sum < least) (least, best) = (sum, i + part / 2);
        }
        return best;
    }

    private static void Say(Stream pipe, byte kind, string text)
    {
        byte[] utf = Encoding.UTF8.GetBytes(text), all = new byte[5 + utf.Length];
        all[0] = kind;
        BinaryPrimitives.WriteInt32LittleEndian(all.AsSpan(1), utf.Length);
        utf.CopyTo(all, 5);
        pipe.Write(all);
        pipe.Flush();
    }
}
