using System.Globalization;
using System.IO;
using System.Speech.AudioFormat;
using System.Speech.Recognition;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Speaking to the AI (since 3.26.6; held since 3.36.12): the app's input (Settings → General → Audio) recorded while the
/// button or key is held, then turned into text on this PC by <see cref="SpeechModel"/> (nothing is uploaded), or, when
/// Windows isn't in English, by Windows' own recognizer (SAPI's desktop dictation, through System.Speech). Recorded first
/// and recognized after, so a slow start can't lose the first words. The sound itself is <see cref="Ear"/>'s.
/// </summary>
public sealed class Dictation : IDisposable
{
    private const int Rate = Ear.Rate, BytesPerSecond = Ear.BytesPerSecond;
    private Ear? ear;
    private bool shared;

    public bool Running => ear != null;

    /// <summary>How loud it is now, 0–1 (for DI's flower).</summary>
    public double Level => ear?.Level ?? 0;

    /// <summary>The microphone being recorded, by name ("" until it's known).</summary>
    public string Device { get; private set; } = "";

    /// <summary>The last recording had next to no sound in it: the wrong microphone, or one that's muted.</summary>
    public bool Silent { get; private set; }

    /// <summary>Starts recording; throws if there's no microphone, or the speech model isn't here yet (its download starts).</summary>
    /// <param name="listening">A microphone that's open already (it stays open after), or null to open it.</param>
    /// <param name="secondsBefore">What it heard just before is wanted too (you started talking to it already).</param>
    internal Ear Start(Ear? listening = null, double secondsBefore = 0)
    {
        if (SpeechModel.Fits && !SpeechModel.Ready)
        {
            _ = SpeechModel.Get();
            throw new InvalidOperationException(F("getting the speech model (660 MB, once): {0}%", SpeechModel.Percent ?? 0));
        }
        SpeechModel.Warm();
        Task.Run(() => Device = Microphone());
        var e = listening ?? new Ear();
        shared = listening != null;
        e.Keep(secondsBefore);
        ear = e;
        e.Direct -= Quiet.InputToo;
        e.Direct += Quiet.InputToo;
        Quiet.Begin(e.IsDirect);
        return e;
    }

    /// <summary>The words so far, while it goes on.</summary>
    public async Task<string> SoFarAsync() => ear is { } e ? await Words(e.SoFar().Sound) : "";

    /// <summary>Stops recording and gives the words heard ("" if none); throws if there's no recognizer.</summary>
    /// <param name="ended">You've stopped talking already (else the last syllable is waited for: it often comes as the button goes up).</param>
    public async Task<string> FinishAsync(bool ended = false)
    {
        if (ear is not { } e) return "";
        if (!ended) await Task.Delay(250);
        byte[] heard;
        bool clean;
        try
        {
            if (!shared) await e.FinishAsync();
            (heard, clean) = e.Take();
        }
        finally
        {
            // (whatever happened, and once: Dispose may have come first)
            if (ear == e) await Close();
        }
        // (what the microphone gave: the first thing to know when the words are wrong)
        int peak = 0;
        double sum = 0;
        for (int i = 0; i + 1 < heard.Length; i += 2) { int v = Math.Abs((int)BitConverter.ToInt16(heard, i)); peak = Math.Max(peak, v); sum += (double)v * v; }
        static double Db(double v) => v < 1 ? -96 : 20 * Math.Log10(v / 32768);
        string sound = $"{heard.Length / (double)BytesPerSecond:0.0} s from {(clean ? "Audio → Noise" : Device)}, peak {Db(peak):0} dB, average {Db(Math.Sqrt(sum / Math.Max(1, heard.Length / 2))):0} dB";
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string words = peak < 4 ? "" : await Words(heard);
        Silent = words.Length == 0 && peak < 330; // (-40 dB)
        Logging.Log.Here.Info($"Dictation: {sound}: {words.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length} word(s) in {clock.ElapsedMilliseconds} ms");
        return words;
    }

    /// <summary>Stops recording: what was heard is forgotten.</summary>
    public void Cancel() => _ = Close();

    /// <summary>The microphone let go of (one that was open stays so), and the sound given back.</summary>
    private Task Close()
    {
        if (ear is not { } e) return Task.CompletedTask;
        ear = null;
        if (shared) e.Take(); else e.Dispose();
        return Quiet.End();
    }

    private static async Task<string> Words(byte[] heard) => heard.Length < BytesPerSecond / 4 ? ""
        : SpeechModel.Fits ? await SpeechModel.Recognize(heard) : await Task.Run(() => Recognize(heard));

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

    /// <summary>(Waited for: the app may be closing.)</summary>
    public void Dispose() => Close().Wait(2000);
}
