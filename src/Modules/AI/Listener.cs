using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading.Channels;
using DaisysApp.Shell;
using SherpaOnnx;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Listens along with the microphone (since 4.35.1m): for DI's wake word (<see cref="WakeWord"/>) while nothing is being said to it, and, while
/// something is, for you to stop talking. Small models on this PC (<see cref="ListenTask"/>, in a second copy of the app as
/// the speech model is); no sound is kept or sent anywhere. The process ends with <see cref="Dispose"/> or with the app.
/// Safe from any thread; its events come on a background one.
/// </summary>
internal sealed class Listener : IDisposable
{
    /// <summary>Sound not taken yet beyond this (50 ms each) is dropped: the process hangs or is still starting.</summary>
    private const int MostWaiting = 100;

    private readonly Channel<byte[]> queue = Channel.CreateUnbounded<byte[]>(new() { SingleReader = true });
    private readonly CancellationTokenSource ended = new();
    private readonly object sync = new();
    /// <summary>What it was last told to do, for one that had to be started again.</summary>
    private byte[] order = ListenTask.Message('O');
    private int sound;

    /// <summary>The wake word was heard, or "stop" while DI speaks (<see cref="WakeWord.Name"/>…).</summary>
    public event Action<int>? Woke;

    /// <summary>What <see cref="Listen"/> waited for: you stopped talking (true), or never started (false). The number is its own.</summary>
    public event Action<int, bool>? Done;

    /// <summary>It can't be started: nothing will be heard.</summary>
    public event Action<string>? Failed;

    public Listener() => _ = Task.Run(RunAsync);

    /// <param name="words">What for (<see cref="WakeWord.Keywords"/>).</param>
    /// <param name="fresh">From now on, whatever is being said (else what's being said is heard out as before).</param>
    public void WaitForName(string words, bool fresh) => Tell(ListenTask.Message('W', (byte[])[(byte)(fresh ? 1 : 0), .. Encoding.UTF8.GetBytes(words)]));

    /// <summary>What the model hears in a recording, in its pieces: one or two ways.</summary>
    public async Task<string[]> Pieces(byte[] sound) => (await Ask(ListenTask.Message('D', sound))).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Whether it finds the words in a recording.</summary>
    public async Task<bool> Finds(string words, byte[] sound)
    {
        byte[] w = Encoding.UTF8.GetBytes(words);
        return await Ask(ListenTask.Message('T', (byte[])[.. BitConverter.GetBytes(w.Length), .. w, .. sound])) == "1";
    }

    // (one at a time)
    private TaskCompletionSource<string>? asked;

    private Task<string> Ask(byte[] what)
    {
        var a = asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Writer.TryWrite(what);
        return a.Task.WaitAsync(TimeSpan.FromSeconds(30), ended.Token);
    }

    /// <summary>Waits for you to stop talking for <paramref name="pause"/> seconds, or not to start within <paramref name="start"/>.</summary>
    /// <param name="skip">What's said in the first seconds isn't counted: the end of the wake word. Below 0: you've started already.</param>
    public void Listen(int number, double pause, double start, double skip) =>
        Tell(ListenTask.Message('L', number, (int)(pause * 1000), (int)(start * 1000), (int)(skip * 1000)));

    /// <summary>Nothing to listen for.</summary>
    public void Off() => Tell(ListenTask.Message('O'));

    private void Tell(byte[] what)
    {
        lock (sync)
        {
            order = what;
            queue.Writer.TryWrite(what);
        }
    }

    /// <summary>What the microphone hears (16 kHz, 16-bit), as it comes.</summary>
    public void Sound(byte[] part)
    {
        if (Volatile.Read(ref sound) > MostWaiting) return;
        Interlocked.Increment(ref sound);
        queue.Writer.TryWrite(ListenTask.Message('A', part));
    }

    private async Task RunAsync()
    {
        for (int failures = 0; !ended.IsCancellationRequested;)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string why = "";
            try { await OnceAsync(); }
            catch (Exception ex) { why = ex.Message; }
            if (ended.IsCancellationRequested) return;
            failures = clock.Elapsed > TimeSpan.FromMinutes(1) ? 1 : failures + 1;
            Logging.Log.Here.Warn($"Listening for a pause or the name: its process ended ({why}){(failures < 3 ? "; starting it again" : "")}");
            if (failures >= 3) { Failed?.Invoke(why); return; }
            try { await Task.Delay(2000, ended.Token); } catch (OperationCanceledException) { return; }
        }
    }

    private async Task OnceAsync()
    {
        var cancel = ended.Token;
        string name = $"{AppPaths.ShortName}.Listen.{Guid.NewGuid():N}";
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var run = Task.Run(() => ModuleTasks.RunAsync<ListenTask>([name], elevated: false));
        using (var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel))
        {
            limit.CancelAfter(TimeSpan.FromSeconds(30));
            var connected = pipe.WaitForConnectionAsync(limit.Token);
            if (await Task.WhenAny(connected, run) == run) throw new InvalidOperationException($"exit code {await run}");
            await connected;
        }
        using var over = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var sending = SendAsync(pipe, over.Token);
        try
        {
            byte[] head = new byte[5];
            while (true)
            {
                await pipe.ReadExactlyAsync(head, cancel);
                int n = BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(1));
                switch ((char)head[0])
                {
                    case 'r': Logging.Log.Here.Info($"Listening for a pause or the name: ready in {clock.ElapsedMilliseconds} ms"); break;
                    case 'w': Woke?.Invoke(n); break;
                    case 'd':
                        byte[] reply = new byte[n];
                        await pipe.ReadExactlyAsync(reply, cancel);
                        asked?.TrySetResult(Encoding.UTF8.GetString(reply));
                        break;
                    case 'e': Done?.Invoke(n, true); break;
                    case 'n': Done?.Invoke(n, false); break;
                    case 'x':
                        byte[] text = new byte[n];
                        await pipe.ReadExactlyAsync(text, cancel);
                        throw new InvalidOperationException(Encoding.UTF8.GetString(text));
                }
            }
        }
        finally
        {
            over.Cancel();
            try { await sending; } catch { } // (its error is the reader's too)
        }
    }

    /// <summary>(Beside the reading, never before it: a pipe holds nothing, so both sides writing would wait for each other.)</summary>
    private async Task SendAsync(Stream pipe, CancellationToken cancel)
    {
        byte[] now;
        lock (sync) now = order;
        await pipe.WriteAsync(now, cancel);
        await foreach (byte[] m in queue.Reader.ReadAllAsync(cancel))
        {
            if (m[0] == 'A') Interlocked.Decrement(ref sound);
            await pipe.WriteAsync(m, cancel);
        }
    }

    public void Dispose() => ended.Cancel();
}

/// <summary>
/// The process that listens along (Core's ModuleTasks). Argument: the pipe. Messages to it are a letter, a length and that
/// many bytes: A sound (16 kHz mono 16-bit), W wait for the wake word (a byte: from now on; then the words, as the model takes them), D what's heard in
/// a recording, T whether words (their length first) are in one (both answered by d and text), L wait for the end of what's said (a
/// number of its own, then milliseconds: the pause that ends it, how long to wait for a start, how much of the start not to count),
/// O nothing. From it, a letter and a number: r ready, w the wake word was heard (which kind), e what was said has ended, n nothing was said, x an
/// error (the number: its text's length). Time is counted in sound, not on a clock. It ends when the pipe closes.
/// The name: a 3.3M Zipformer that finds given words (k2-fsa/icefall, trained on GigaSpeech; Apache-2.0). Speech or not: Silero VAD (MIT).
/// </summary>
public sealed class ListenTask : IModuleTask
{
    private const int Rate = 16000;

    /// <summary>The models, beside the module.</summary>
    internal static string Folder => Path.Combine(Path.GetDirectoryName(typeof(ListenTask).Assembly.Location)!, "Listen");

    internal static byte[] Message(char kind, params int[] numbers)
    {
        byte[] b = new byte[numbers.Length * 4];
        for (int i = 0; i < numbers.Length; i++) BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(i * 4), numbers[i]);
        return Message(kind, b);
    }

    internal static byte[] Message(char kind, byte[] body)
    {
        byte[] m = new byte[5 + body.Length];
        m[0] = (byte)kind;
        BinaryPrimitives.WriteInt32LittleEndian(m.AsSpan(1), body.Length);
        body.CopyTo(m, 5);
        return m;
    }

    private NamedPipeClientStream pipe = null!;
    private KeywordSpotter spotter = null!;
    private VoiceActivityDetector voice = null!;
    private OnlineStream? stream;
    private char doing = 'O';
    private string words = "";
    private double peak, loud;
    /// <summary>This long without speech, it's over (the model needs some of it to be sure of the name).</summary>
    private const double Over = 1;
    // (waiting for the name: how long nobody has spoken, the last of that, and how long since the name)
    private double quiet, since;
    private readonly Queue<float[]> held = new();
    // (waiting for the end)
    private int number;
    private double pause, start, skip, time, said, still;

    public int Run(string[] args)
    {
        if (args.Length < 1) return 2;
        using (pipe = new NamedPipeClientStream(".", args[0], PipeDirection.InOut, PipeOptions.CurrentUserOnly))
        {
            pipe.Connect(15000);
            try { Open(Folder); }
            catch (Exception ex)
            {
                byte[] text = Encoding.UTF8.GetBytes(ex.Message);
                Say('x', text.Length);
                pipe.Write(text);
                pipe.Flush();
                return 1;
            }
            try
            {
                Say('r', 0);
                byte[] head = new byte[5];
                while (pipe.ReadAtLeast(head, 5, throwOnEndOfStream: false) == 5)
                {
                    byte[] body = new byte[BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(1))];
                    pipe.ReadExactly(body);
                    if (head[0] == 'A') Hear(body); else Do((char)head[0], body);
                }
            }
            catch (IOException) { } // (the app closed it, or has gone)
        }
        return 0;
    }

    private void Open(string folder)
    {
        SpeechTask.LoadNative();
        var k = new KeywordSpotterConfig();
        k.FeatConfig.SampleRate = Rate;
        k.FeatConfig.FeatureDim = 80;
        k.ModelConfig.Transducer.Encoder = Path.Combine(folder, "encoder.int8.onnx");
        k.ModelConfig.Transducer.Decoder = Path.Combine(folder, "decoder.int8.onnx");
        k.ModelConfig.Transducer.Joiner = Path.Combine(folder, "joiner.int8.onnx");
        k.ModelConfig.Tokens = Path.Combine(folder, "tokens.txt");
        k.ModelConfig.NumThreads = 1;
        k.ModelConfig.Debug = 0;
        k.MaxActivePaths = 10;
        k.NumTrailingBlanks = 1;
        // (it wants some to start with, and listens for them beside each stream's own: something nobody says)
        k.KeywordsFile = Path.Combine(folder, "keywords.txt");
        spotter = new KeywordSpotter(k);
        var v = new VadModelConfig { SampleRate = Rate, NumThreads = 1, Debug = 0 };
        v.SileroVad.Model = Path.Combine(folder, "silero_vad.onnx");
        v.SileroVad.Threshold = 0.5f;
        v.SileroVad.MinSilenceDuration = 0.1f;
        v.SileroVad.MinSpeechDuration = 0.1f;
        v.SileroVad.WindowSize = 512;
        v.SileroVad.MaxSpeechDuration = 150;
        voice = new VoiceActivityDetector(v, 180);
    }

    private void Do(char what, byte[] body)
    {
        int N(int i) => BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(i * 4));
        if (what is 'D' or 'T')
        {
            byte[] text = Encoding.UTF8.GetBytes(what == 'D' ? string.Join('\n', HeardIn(body)) : Found(Encoding.UTF8.GetString(body.AsSpan(4, N(0))), body[(4 + N(0))..]) ? "1" : "0");
            Say('d', text.Length);
            pipe.Write(text);
            pipe.Flush();
            return;
        }
        char was = doing;
        doing = what;
        if (what == 'W')
        {
            words = Encoding.UTF8.GetString(body.AsSpan(1));
            if (was == 'W' && body[0] == 0) return;
            (quiet, since) = (Over, 1);
            held.Clear();
            voice.Reset();
            voice.Clear();
        }
        else if (what == 'L')
        {
            number = N(0);
            (pause, start, skip) = (N(1) / 1000.0, N(2) / 1000.0, N(3) / 1000.0);
            (time, said, still) = (0, skip < 0 ? 1 : 0, 0);
            voice.Reset();
            voice.Clear();
        }
    }

    private readonly List<OnlineRecognizer> recognizers = new();

    /// <summary>The same model writing down what it hears (for a wake word being learned): the likeliest piece each time, and the likeliest whole.</summary>
    private IEnumerable<string> HeardIn(byte[] sound)
    {
        if (recognizers.Count == 0)
            foreach (string method in new[] { "greedy_search", "modified_beam_search" })
            {
                var c = new OnlineRecognizerConfig();
                c.FeatConfig.SampleRate = Rate;
                c.FeatConfig.FeatureDim = 80;
                c.ModelConfig.Transducer.Encoder = Path.Combine(Folder, "encoder.int8.onnx");
                c.ModelConfig.Transducer.Decoder = Path.Combine(Folder, "decoder.int8.onnx");
                c.ModelConfig.Transducer.Joiner = Path.Combine(Folder, "joiner.int8.onnx");
                c.ModelConfig.Tokens = Path.Combine(Folder, "tokens.txt");
                c.ModelConfig.NumThreads = 1;
                c.ModelConfig.Debug = 0;
                c.DecodingMethod = method;
                c.MaxActivePaths = 4;
                recognizers.Add(new OnlineRecognizer(c));
            }
        var s = Whole(sound);
        foreach (var r in recognizers)
        {
            using var one = r.CreateStream();
            one.AcceptWaveform(Rate, s);
            one.InputFinished();
            while (r.IsReady(one)) r.Decode(one);
            // (it writes the mark of a word's start as a space)
            yield return string.Join(' ', r.GetResult(one).Tokens.Select(t => t.Replace(' ', '▁')));
        }
    }

    private bool Found(string words, byte[] sound)
    {
        using var one = spotter.CreateStream(words);
        one.AcceptWaveform(Rate, Whole(sound));
        while (spotter.IsReady(one))
        {
            spotter.Decode(one);
            if (WakeWord.Kind(spotter.GetResult(one).Keyword) == WakeWord.Name) return true;
        }
        return false;
    }

    /// <summary>A recording as the model wants it: loud enough, and a second of silence for its last word to come out.</summary>
    private static float[] Whole(byte[] sound)
    {
        var s = new float[sound.Length / 2 + Rate];
        double top = 0;
        for (int i = 0; i < sound.Length / 2; i++) top = Math.Max(top, Math.Abs(s[i] = BitConverter.ToInt16(sound, i * 2) / 32768f));
        float gain = (float)Math.Clamp(0.3 / Math.Max(top, 1e-6), 1, 16);
        for (int i = 0; i < s.Length; i++) s[i] *= gain;
        return s;
    }

    private void Hear(byte[] sound)
    {
        if (doing == 'O' || sound.Length < 2) return;
        var s = new float[sound.Length / 2];
        double top = 0;
        for (int i = 0; i < s.Length; i++)
        {
            s[i] = BitConverter.ToInt16(sound, i * 2) / 32768f;
            top = Math.Max(top, Math.Abs(s[i]));
        }
        double length = s.Length / (double)Rate;
        // (a quiet microphone is turned up, by 24 dB at most: the model misses faint words)
        peak = Math.Max(top, peak * Math.Pow(0.5, length / 7));
        float gain = (float)Math.Clamp(0.3 / Math.Max(peak, 1e-6), 1, 16);
        for (int i = 0; i < s.Length; i++) s[i] *= gain;
        voice.AcceptWaveform(s);
        while (!voice.IsEmpty()) voice.Pop();
        // (someone or something far off doesn't count as you still talking: 20 dB under the loudest lately)
        loud = Math.Max(top, loud * Math.Pow(0.5, length / 0.1));
        if (doing == 'W') Name(s, length); else End(length);
    }

    /// <summary>
    /// The model hears only speech, from half a second before it (it takes a moment to be known as such), each time from a
    /// fresh start: after a second or more of silence it misses a quarter of the names, and silence costs nothing this way.
    /// </summary>
    private void Name(float[] s, double length)
    {
        since += length;
        bool was = quiet < Over;
        quiet = voice.IsSpeechDetected() ? 0 : quiet + length;
        if (quiet >= Over)
        {
            held.Enqueue(s);
            if (held.Count > 10) held.Dequeue();
            return;
        }
        if (!was)
        {
            stream?.Dispose();
            stream = spotter.CreateStream(words);
            while (held.TryDequeue(out var before)) stream.AcceptWaveform(Rate, before);
        }
        stream!.AcceptWaveform(Rate, s);
        while (spotter.IsReady(stream))
        {
            spotter.Decode(stream);
            string found = spotter.GetResult(stream).Keyword;
            if (found.Length == 0) continue;
            spotter.Reset(stream);
            int kind = WakeWord.Kind(found);
            if (kind < 0) continue;
            if (kind != WakeWord.Stop)
            {
                if (since < 1) continue;
                since = 0;
            }
            Say('w', kind);
        }
    }

    private void End(double length)
    {
        time += length;
        if (voice.IsSpeechDetected() && loud > peak * 0.1)
        {
            still = 0;
            if (time > skip) said += length;
            return;
        }
        still += length;
        bool began = said >= 0.2;
        if (began ? still < pause : time < start + skip) return;
        doing = 'O';
        Say(began ? 'e' : 'n', number);
    }

    private void Say(char what, int n)
    {
        byte[] m = new byte[5];
        m[0] = (byte)what;
        BinaryPrimitives.WriteInt32LittleEndian(m.AsSpan(1), n);
        pipe.Write(m);
        pipe.Flush();
    }
}
