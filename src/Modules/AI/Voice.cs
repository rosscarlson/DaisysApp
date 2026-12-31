using System.Collections.Concurrent;

namespace DaisysApp.Applets.AI;

/// <summary>
/// The AI's voice (since 3.25.2): Windows' voices through SAPI's COM objects (no package): its desktop voices and the
/// OneCore ones (Speech_OneCore, the larger set Windows 10/11 install), spoken one after another on a thread of its own.
/// Narrator's natural voices (since 3.36.9) aren't open to other programs: SAPI lists them once NaturalVoiceSAPIAdapter
/// is registered on the PC (not shipped: <see cref="VoiceAdapter"/>), and "" then means Narrator's own voice. The adapter's cloud voices aren't offered.
/// A session speaks with "DaisysApp.exe --say text" (Core's Speech), as its system prompt says when a voice is picked.
/// </summary>
public static class Voice
{
    public const string Off = "Off";
    private const string Desktop = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices";
    private const string OneCore = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices";
    private const string NarratorKey = @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Narrator\NoRoam";
    private static readonly BlockingCollection<(string Text, string Voice, string On, int Hush)> queue = new();
    private static volatile int hush;
    private static Thread? worker;

    /// <summary>Nothing is spoken (the voice button, since 3.35.3): what's being said stops, and what's waiting is dropped.</summary>
    public static volatile bool Muted;

    /// <summary>Something is being said now.</summary>
    public static volatile bool Talking;

    /// <summary>Stops what's being said and drops what's waiting (you're talking).</summary>
    public static void Hush() => hush++;

    /// <summary>A reply as it should be read out: no code, and no Markdown marks.</summary>
    public static string Plain(string text)
    {
        text = System.Text.RegularExpressions.Regex.Replace(text, @"```.*?(```|$)", " ", System.Text.RegularExpressions.RegexOptions.Singleline);
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]*)\]\([^)]*\)", "$1");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"(?m)^\s*(#+|[-*]|>)\s+", "");
        return text.Replace("**", "").Replace("`", "").Trim();
    }

    /// <summary>What a Claude Code session is told (--append-system-prompt): short, as it's sent on every call.</summary>
    public static string Prompt => $"You can speak aloud to the user: run \"{Environment.ProcessPath}\" {Shell.Speech.Argument} \"text\". Say as little as possible every time: a few plain words, never more than one short sentence, no details, lists, numbers or summaries (those go in your written reply). Speak when they ask you to, and also right before you need to take over the PC they're at (its mouse, keyboard, focus or screen; a few words that vary, like: Need the computer a moment), and when they can have it back (like: All done). Not otherwise.";

    /// <summary>The voices installed (names, each once).</summary>
    public static List<string> Names()
    {
        var names = new List<string>();
        RunSta(() =>
        {
            foreach (string cat in new[] { Desktop, OneCore })
                try
                {
                    dynamic c = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory")!)!;
                    c.SetId(cat, false);
                    foreach (dynamic t in c.EnumerateTokens())
                        if (t.GetDescription() is string n && !n.Contains(" Online ") && !names.Contains(n)) names.Add(n);
                }
                catch (Exception ex) { Logging.Log.Here.Debug($"Voices in {cat}: {ex.Message}"); }
        });
        return names;
    }

    private static string NarratorName => Microsoft.Win32.Registry.GetValue(NarratorKey, "SpeechVoice", null) as string ?? "";

    /// <summary>The voice Narrator is set to, if it's one SAPI can speak with here; else null.</summary>
    public static string? Narrator() => Names().Contains(NarratorName) ? NarratorName : null;

    /// <summary>Speaks the text with the voice named ("" = Narrator's if SAPI has it, else Windows' default), after anything still being said.</summary>
    /// <param name="on">Where: "" the app's output (Settings → General → Audio), <see cref="Calls"/>, or a device's id.</param>
    public static void Say(string text, string voice, string on = "")
    {
        if (Muted || voice == Off || text.Trim().Length == 0) return;
        lock (queue)
            if (worker == null)
            {
                worker = new Thread(Work) { IsBackground = true, Name = "AI voice" };
                worker.SetApartmentState(ApartmentState.STA);
                worker.Start();
            }
        queue.Add((text, voice, on, hush));
    }

    private static void Work()
    {
        foreach (var (text, voice, on, said) in queue.GetConsumingEnumerable())
            try
            {
                if (Muted || said != hush) continue;
                // (a new one each time: Windows' default voice is the one it starts with)
                dynamic sp = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice")!)!;
                if (Token(voice) is { } token) sp.Voice = token;
                // (-1: Windows' default)
                if (Device(on) is int device and >= 0)
                {
                    dynamic output = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpMMAudioOut")!)!;
                    output.DeviceId = device;
                    sp.AudioOutputStream = output;
                }
                // (asynchronously, so the mute can cut it off: 1 is SVSFlagsAsync, 2 SVSFPurgeBeforeSpeak, 16 SVSFIsNotXML)
                Talking = true;
                sp.Speak(text, 1 | 16);
                while (!sp.WaitUntilDone(100))
                    if (Muted || said != hush) { sp.Speak("", 2); break; }
            }
            catch (Exception ex) { Logging.Log.Here.Warn($"Speaking: {ex.Message}"); }
            finally { Talking = false; }
    }

    /// <summary>Windows' default device for calls.</summary>
    public const string Calls = "calls";

    private static int Device(string on)
    {
        if (on == Calls) on = Shared.Audio.AppAudio.Default(input: false, communications: true) ?? "";
        // (one that isn't there now: the app's)
        return on.Length > 0 && Shared.Audio.AppAudio.WaveOutOf(on) is int d and >= 0 ? d : Shared.Audio.AppAudio.WaveOut;
    }

    /// <summary>Reads it out with the voice picked in Settings → AI (Narrator's, the first time there is one).</summary>
    internal static void Speak(AiSettings settings, string text, string on = "")
    {
        Logging.Log.Here.Info($"{(Muted ? "Muted" : "Saying")}: {text}");
        if (!settings.NarratorVoiceTaken && settings.Voice != Off && Narrator() != null)
        {
            settings.NarratorVoiceTaken = true;
            settings.Voice = "";
            settings.Save();
        }
        Say(text, settings.Voice, on);
    }

    private static dynamic? Token(string name)
    {
        if (name.Length == 0) name = NarratorName;
        if (name.Length == 0) return null;
        foreach (string cat in new[] { Desktop, OneCore })
            try
            {
                dynamic c = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory")!)!;
                c.SetId(cat, false);
                foreach (dynamic t in c.EnumerateTokens())
                    if (t.GetDescription() == name) return t;
            }
            catch { }
        return null;
    }

    private static void RunSta(Action a)
    {
        var t = new Thread(() => a()) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
    }
}
