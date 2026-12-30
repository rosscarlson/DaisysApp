using System.Globalization;
using System.IO;
using System.Speech.AudioFormat;
using System.Speech.Recognition;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Speaking to the AI (since 3.26.6; held since 3.36.12): the app's input (Settings → General → Audio) recorded while the
/// button or key is held, then turned into text on this PC by <see cref="SpeechModel"/> (nothing is uploaded), or, when
/// Windows isn't in English, by Windows' own recognizer (SAPI's desktop dictation, through System.Speech). Recorded first
/// and recognized after, so a slow start can't lose the first words.
/// </summary>
public sealed class Dictation : IDisposable
{
    private const int Rate = 16000, BytesPerSecond = Rate * 2;
    private Shared.Audio.AppAudio.Recording? recording;
    private Task<byte[]>? reading;
    private Feed? feed;

    public bool Running => recording != null;

    /// <summary>How loud it is now, 0–1 (for DI's flower).</summary>
    public double Level { get => level; private set => level = value; }
    private double level;

    /// <summary>The microphone being recorded, by name ("" until it's known).</summary>
    public string Device { get; private set; } = "";

    /// <summary>The last recording had next to no sound in it: the wrong microphone, or one that's muted.</summary>
    public bool Silent { get; private set; }

    /// <summary>Starts recording; throws if there's no microphone, or the speech model isn't here yet (its download starts).</summary>
    public void Start()
    {
        if (SpeechModel.Fits && !SpeechModel.Ready)
        {
            _ = SpeechModel.Get();
            throw new InvalidOperationException(F("getting the speech model (660 MB, once): {0}%", SpeechModel.Percent ?? 0));
        }
        SpeechModel.Warm();
        Task.Run(() => Device = Microphone());
        var r = Shared.Audio.AppAudio.Record(Rate, 1);
        recording = r;
        // (Noise sends silence on while you talk to the app, so what it heard comes straight from it)
        feed = Shared.Audio.AppAudio.MicrophoneOutput != null ? new Feed() : null;
        var direct = feed;
        Quiet.Begin();
        reading = Task.Run(() =>
        {
            var sound = new MemoryStream();
            var part = new byte[Rate / 10]; // 50 ms
            for (int n; (n = r.Read(part, 0, part.Length)) > 0;)
            {
                sound.Write(part, 0, n);
                double sum = 0;
                for (int i = 0; i + 1 < n; i += 2) { double v = BitConverter.ToInt16(part, i) / 32768.0; sum += v * v; }
                // (speech is about 0.02–0.2 RMS: the root spreads it over the range)
                Level = Math.Min(1, Math.Sqrt(Math.Max(Math.Sqrt(sum / Math.Max(1, n / 2)), direct?.Loudness ?? 0) * 4));
            }
            Level = 0;
            return sound.ToArray();
        });
    }

    /// <summary>Stops recording and gives the words heard ("" if none); throws if there's no recognizer.</summary>
    public async Task<string> FinishAsync()
    {
        if (recording is not { } r || reading is not { } reader) return "";
        await Task.Delay(250); // (the last syllable often comes as the button goes up)
        byte[] heard;
        try
        {
            r.Finish();
            heard = await reader;
        }
        finally
        {
            // (whatever happened, and once: Dispose may have come first)
            if (recording == r)
            {
                recording = null;
                r.Dispose();
                feed?.Dispose();
                await Quiet.End();
            }
        }
        // (the louder: Noise's, unless the microphone doesn't go through it just now)
        string from = Device;
        if (feed?.Sound() is { } clean && Loud(clean) > Loud(heard))
        {
            heard = clean;
            from = "Audio → Noise";
        }
        feed = null;
        // (what the microphone gave: the first thing to know when the words are wrong)
        int peak = 0;
        double sum = 0;
        for (int i = 0; i + 1 < heard.Length; i += 2) { int v = Math.Abs((int)BitConverter.ToInt16(heard, i)); peak = Math.Max(peak, v); sum += (double)v * v; }
        static double Db(double v) => v < 1 ? -96 : 20 * Math.Log10(v / 32768);
        string sound = $"{heard.Length / (double)BytesPerSecond:0.0} s from {from}, peak {Db(peak):0} dB, average {Db(Math.Sqrt(sum / Math.Max(1, heard.Length / 2))):0} dB";
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string words = heard.Length < BytesPerSecond / 4 || peak < 4 ? ""
            : SpeechModel.Fits ? await SpeechModel.Recognize(heard) : await Task.Run(() => Recognize(heard));
        Silent = words.Length == 0 && peak < 330; // (-40 dB)
        Logging.Log.Here.Info($"Dictation: {sound}: {words.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length} word(s) in {clock.ElapsedMilliseconds} ms");
        return words;
    }

    private static double Loud(byte[] sound)
    {
        double sum = 0;
        for (int i = 0; i + 1 < sound.Length; i += 2) { double v = BitConverter.ToInt16(sound, i); sum += v * v; }
        return sum / Math.Max(1, sound.Length / 2);
    }

    /// <summary>The microphone as Audio → Noise hears it, at 16 kHz, 16-bit.</summary>
    private sealed class Feed : IDisposable
    {
        private const int Taps = 48;
        private readonly MemoryStream sound = new();
        private readonly float[] last = new float[Taps], filter = new float[Taps];
        private int at, skip, rate;

        /// <summary>How loud it is now (RMS).</summary>
        public double Loudness { get; private set; }

        public Feed() => Shared.Audio.AppAudio.MicrophoneHeard += Hear;

        private void Hear(float[] samples, int hz)
        {
            if (hz % Rate != 0) return;
            lock (sound)
            {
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
                double energy = 0;
                foreach (float s in samples)
                {
                    energy += s * s;
                    last[at] = s;
                    at = (at + 1) % Taps;
                    if (++skip < hz / Rate) continue;
                    skip = 0;
                    float y = 0;
                    for (int i = 0; i < Taps; i++) y += last[(at + i) % Taps] * filter[i];
                    short v = (short)Math.Clamp(y * 32767, short.MinValue, short.MaxValue);
                    sound.WriteByte((byte)v);
                    sound.WriteByte((byte)(v >> 8));
                }
                Loudness = Math.Sqrt(energy / Math.Max(1, samples.Length));
            }
        }

        public byte[] Sound() { lock (sound) return sound.ToArray(); }
        public void Dispose() => Shared.Audio.AppAudio.MicrophoneHeard -= Hear;
    }

    /// <summary>The name of the app's input, or of Windows' default when that's what it is.</summary>
    private static string Microphone()
    {
        try
        {
            string? id = Shared.Audio.AppAudio.Input;
            if (id == null)
            {
                var e = Shared.Audio.CoreAudio.Enumerator();
                if (e.GetDefaultAudioEndpoint(1 /* eCapture */, 0 /* eConsole */, out var d) == 0 && d != null) d.GetId(out id);
            }
            return Shared.Audio.AppAudio.Devices(true).FirstOrDefault(d => d.Id == id)?.Name ?? T("Windows' default");
        }
        catch { return T("Windows' default"); }
    }

    /// <summary>Windows' recognizer: the words in 16 kHz mono 16-bit sound. Half a second of silence goes after it, for the last phrase to end.</summary>
    public static string Recognize(byte[] sound)
    {
        if (sound.Length < BytesPerSecond / 4) return "";
        var all = SpeechRecognitionEngine.InstalledRecognizers();
        if (all.Count == 0) throw new InvalidOperationException(T("Windows has no speech recognizer installed"));
        // (the one for Windows' language, else the first)
        var info = all.FirstOrDefault(r => r.Culture.Name == CultureInfo.CurrentUICulture.Name)
                   ?? all.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
                   ?? all[0];
        var words = new List<string>();
        Exception? error = null;
        using var done = new ManualResetEventSlim();
        using var engine = new SpeechRecognitionEngine(info);
        using var input = new MemoryStream();
        input.Write(sound);
        input.Write(new byte[BytesPerSecond / 2]);
        input.Position = 0;
        engine.LoadGrammar(new DictationGrammar());
        engine.SetInputToAudioStream(input, new SpeechAudioFormatInfo(Rate, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
        engine.SpeechRecognized += (_, a) => { if (a.Result.Text is { Length: > 0 } t) words.Add(t); };
        engine.RecognizeCompleted += (_, a) => { error = a.Error; done.Set(); };
        engine.RecognizeAsync(RecognizeMode.Multiple);
        // (it runs much faster than the sound lasts)
        if (!done.Wait(TimeSpan.FromSeconds(60 + sound.Length / BytesPerSecond))) engine.RecognizeAsyncCancel();
        if (error != null) throw error;
        return string.Join(" ", words);
    }

    public void Dispose()
    {
        if (recording == null) return;
        recording.Dispose();
        recording = null;
        feed?.Dispose();
        feed = null;
        // (waited for: the app may be closing)
        Quiet.End().Wait(2000);
    }
}
