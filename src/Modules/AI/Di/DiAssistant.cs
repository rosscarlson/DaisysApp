using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace DaisysApp.Applets.AI;

/// <summary>
/// DI's side of the talk: a session as a tab's is, spoken to. What you say (Dictation) is a command of its own ("new
/// session", "compact", "stop", yes or no to a question) or is asked of the AI; the answer's first part is read out and
/// all of it shown on the whiteboard: "a sentence to say &lt;board&gt;Markdown&lt;/board&gt;", which any AI can write. The
/// session carries on until a new one is asked for, also when DI is closed and opened again. It uses the AI, account and
/// model of the session that was showing when DI was opened, with that AI's usual tools; it always asks before using one
/// that isn't the web, whatever Allow everything says (a word can be misheard). All on the UI thread.
/// </summary>
internal sealed class DiAssistant : IDisposable
{
    /// <summary>Listening stops by itself after this (a click that wasn't meant), and what was heard isn't sent.</summary>
    private static readonly TimeSpan LongestListen = TimeSpan.FromMinutes(2);
    private const int MostSpoken = 220, MostHistory = 60;

    private const string Prompt =
        "You are DI, an assistant the user talks to aloud, in a session that goes on until they start a new one. It can be about anything: work, code, the house, a game, a trip. " +
        "What they've said they are doing is the context for everything after it, until they say they're on to something else. If they haven't said, don't assume a subject, and never bring up one yourself. " +
        "Every reply has up to two parts. First, what is read aloud: the bare answer in as few words as possible, usually one to five, as you'd call it across a room; not a full sentence unless it takes one, and never more than one short one. " +
        "Never repeat or rephrase their question, and add no introduction, explanation, caveat or offer. \"How many kilograms is a hundred pounds?\": \"45.4 kilograms.\" \"Who wrote Dune?\": \"Frank Herbert.\" \"Is it going to rain today?\": \"Yes, around four.\" " +
        "Answer this briefly even if earlier replies in this session were longer. No Markdown, links, lists or symbols in it. " +
        "Then, only when what they asked needs more than that (steps, a list, a table, code, numbers, links, an explanation, a comparison), the full answer for the window they read and copy from: " +
        "<board>Markdown</board>. Keep that short too, a few lines with only what they need, unless they ask for something long, detailed or complete; easy to copy from (tables and lists where they fit), with no introduction and without repeating what was read aloud. No board for a simple question, or when they are only telling you something. " +
        "A picture there is ![name](https address of the image file itself) on a line of its own, and only one you found. " +
        "When they ask for something on their clipboard (copy it, so they can paste it), and only then, end with <clip>exactly what to paste</clip>: plain text with no Markdown, quotes or introduction (a table: a line per row, a tab between columns), " +
        "or just ![name](address) for a picture. The app puts it there and shows it, so what you say is just \"On your clipboard.\", don't use a command for it, and don't repeat it on the board. " +
        "When they ask you to paste, type or fill in something where they are (\"paste that system name for me\"), end with <paste>exactly that</paste> instead, by the same rules, usually only the name or value itself; " +
        "leave it empty (<paste></paste>) to paste what they have on their clipboard already. The app presses Ctrl+V in the window they're in, and nothing else; what you say is then just \"Pasted.\", with no board. " +
        "Write nothing between steps and nothing after these parts. " +
        "Their words come from a speech recognizer and can be misheard, names above all: take the likeliest meaning in the context so far. If you can't tell what they meant, ask in one short sentence. " +
        "Look things up on the web when the answer could have changed, with WebSearch and WebFetch (they need no approval), never with a command. Use your other tools when they ask for something that needs them; they have to approve each one, so use few.";

    /// <summary>With the first question of a session carried on: it would go on in the style of its earlier, longer answers (those of before 4.35.1p).</summary>
    private const string Reminder = "\n\n[From the app: your earlier replies here were too long to listen to. From now on say only the bare answer, in a few words (\"45.4 kilograms.\"), never restating the question. Don't mention this note.]";
    private bool remind;

    private readonly AiSettings settings;
    private readonly Func<string?> findExe;
    private readonly PlanUsage usage;
    private readonly DiBoard board;
    private readonly SessionInfo? like;
    private SessionInfo info;
    private readonly Dispatcher ui = Application.Current.Dispatcher;
    private readonly Dictation dictation = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly StringBuilder text = new();
    private IAgent? agent;
    private bool disposed, busy, starting, said, told, stopping, compacting, compactNext, allowAll;
    private DateTime since, saidAt;
    private string problem = "", step = "";
    /// <summary>What it's asking you now: answered by its card's buttons, or aloud.</summary>
    private (ToolCard Card, Action<string> Aloud)? asking;

    /// <summary>The microphone, open all the time while DI waits for its name, else only while you talk.</summary>
    private Ear? ear;
    private Listener? listener;
    private readonly DispatcherTimer upkeep = new() { Interval = TimeSpan.FromSeconds(3) };
    /// <summary>What this listening is: its number, whether the name started it (and it was heard again in the words), and whether DI started it itself.</summary>
    private int listening;
    private bool named, confirmed, unasked;
    /// <summary>The last question was spoken; what's being read out has the name in it.</summary>
    private bool byVoice, saysName, saysStop;
    /// <summary>Something is being read out (listened to for "stop"), which one it is, and whether the wake word cut it off.</summary>
    private bool speaking, cut;
    private int speech;
    /// <summary>The conversation was summed up; DI's settings are teaching it another name.</summary>
    private bool summed, paused;
    /// <summary>"Reply silently": nothing is said about this request, it's all on the whiteboard.</summary>
    private bool silent;
    private bool opening;
    private DateTime openedAt;
    private string deaf = "";
    /// <summary>The window you were in when you asked aloud, and whether you asked for something to be pasted.</summary>
    private nint window, into;
    private bool pasteAsked;
    /// <summary>Who else could hear you, as it was last said on the whiteboard.</summary>
    private string heardBy = "";
    /// <summary>How big the session is: the tokens the AI last read, its model, and its account's usage if it isn't Claude Code's own.</summary>
    private long context;
    private string model = "";
    private PlanUsage.Elsewhere? elsewhere;
    /// <summary>The last tool allowed, until it's done.</summary>
    private ToolCard? running;

    /// <summary>What it's doing changed (its state or time).</summary>
    public event Action? Changed;

    public DiState State { get; private set; }

    /// <summary>What it's doing, in words, with how long it's been at it.</summary>
    public string Status
    {
        get
        {
            string doing = State switch
            {
                DiState.Listening => dictation.Device.Length > 0 ? F("Listening: {0}", dictation.Device) : T("Listening"),
                DiState.Hearing => T("Working out what you said"),
                DiState.Thinking => compacting ? T("Compacting the conversation") : step.Length > 0 ? step : T("Thinking"),
                DiState.Searching => T("Searching the web"),
                DiState.Answering => T("Writing"),
                DiState.Speaking => T("Speaking"),
                DiState.Asking => T("Waiting for your answer"),
                DiState.Error => problem,
                _ => SpeechModel.Percent is { } p ? F("Getting the speech model: {0}%", p) : problem.Length > 0 ? problem
                    : !settings.Di.Wake ? T("Ready") : deaf.Length > 0 ? F("Can't listen: {0}", deaf) : F("Ready: say “{0}”", settings.Di.WakeWord),
            };
            return State is DiState.Ready or DiState.Error or DiState.Speaking or DiState.Asking ? doing : doing + "  " + Palette.Time((DateTime.UtcNow - since).TotalSeconds);
        }
    }

    public double Loudness => dictation.Level;

    /// <param name="like">The session showing in the AI tab: DI uses its AI, account and model (one on another PC, or none: Claude Code as new sessions do).</param>
    public DiAssistant(AiSettings settings, Func<string?> findExe, PlanUsage usage, SessionInfo? like, DiBoard board)
    {
        this.settings = settings;
        this.findExe = findExe;
        this.usage = usage;
        this.like = like;
        this.board = board;
        Directory.CreateDirectory(Folder);
        info = Fresh();
        // the last session carried on, if it's this AI's and still there (on the account and model showing now)
        if (settings.Di.Session is { Started: true } last && last.Provider == info.Provider && ChatSearch.OneFile(last).FirstOrDefault() is { } file)
        {
            (last.Account, last.Model, last.Mode, last.Folder) = (info.Account, info.Model, info.Mode, Folder);
            info = last;
            told = remind = true;
            ShowHistory(file);
        }
        else Remember();
        board.Written += (words, images) => { byVoice = pasteAsked = false; into = 0; words = Silently(words, out silent); if (words.Length > 0 || images.Count > 0) Ask(words, images); };
        board.NewSession += () => NewSession("");
        board.Compact += Compact;
        usage.Changed += ShowSize;
        timer.Tick += (_, _) => Tick();
        upkeep.Tick += (_, _) => Upkeep();
        // (started now, so the first question doesn't wait for them)
        Ensure();
        SpeechModel.Changed += ModelChanged;
        if (SpeechModel.Fits) GetModel();
        SetListening();
        board.Status = Status;
        context = settings.Di.Context;
        ShowSize();
        ShowCompact();
    }

    private SessionInfo Fresh()
    {
        bool here = like is { Remote: not { Length: > 0 } };
        string provider = here && settings.Providers.Any(p => p.Id == like!.Provider) ? like!.Provider : "";
        return new SessionInfo
        {
            Name = "DI", Folder = Folder, Provider = provider, Mode = "manual",
            Model = here && like!.Provider == provider ? like.Model : provider.Length == 0 ? settings.Model : "",
            Account = provider.Length > 0 ? null : here && like!.Provider.Length == 0 ? like.Account ?? settings.ActiveAccount : settings.ActiveAccount,
        };
    }

    private void Remember()
    {
        settings.Di.Session = info;
        settings.Di.Touched = settings.Di.Compacted = false;
        settings.Di.Context = context = 0;
        settings.Save();
    }

    /// <summary>What was said in the session so far, on the whiteboard.</summary>
    private void ShowHistory(string file)
    {
        try
        {
            var turns = new List<(ChatSearch.Hit Mine, ChatSearch.Hit? Reply)>();
            foreach (var h in ChatSearch.Read(file))
                if (h.Mine) turns.Add((h, null));
                else if (turns.Count > 0 && h.Text.Trim() != "No response requested.") turns[^1] = (turns[^1].Mine, h);
            foreach (var (mine, reply) in turns.TakeLast(MostHistory))
            {
                board.Mine(mine.Text.Replace(Reminder, "").Trim());
                if (reply != null) board.Reply(Split(reply.Text).Shown, more: false, pictures: false, reply.When, history: true);
            }
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: reading its session: {ex.Message}"); }
    }

    /// <summary>The speech model fetched if it isn't here (once), and loaded.</summary>
    private async void GetModel()
    {
        try
        {
            await SpeechModel.Get();
            if (!disposed) SpeechModel.Warm();
        }
        catch (Exception ex) { if (!disposed) Fail(F("Couldn't get the speech model: {0}", ex.Message)); }
    }

    private void ModelChanged() => ui.BeginInvoke(() => { if (!disposed) Tell(); });

    /// <summary>Its working folder: empty, so no project's CLAUDE.md is read with each question.</summary>
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "DI");

    // ---------------------------------------------------------------- listening

    /// <summary>A click: starts listening, or stops and answers.</summary>
    public void Toggle()
    {
        if (dictation.Running) Mute(); else Talk();
    }

    /// <summary>Starts listening (what's being said stops).</summary>
    public void Talk() => Talk(false, false);

    /// <param name="named">The wake word started it: it's in the sound already.</param>
    /// <param name="unasked">DI started it, for an answer to what it said: if you don't, nothing happens.</param>
    private void Talk(bool named, bool unasked)
    {
        if (disposed || paused || dictation.Running || State == DiState.Hearing) return;
        // (still being fetched: the whiteboard says how far; one that failed starts again)
        if (SpeechModel.Fits && !SpeechModel.Ready)
        {
            board.Open(activate: false);
            if (SpeechModel.Percent != null) return;
            Rest();
            GetModel();
            return;
        }
        cut = named && speaking;
        Quieten();
        (this.named, this.unasked, confirmed) = (named, unasked, false);
        window = DiPaste.Here;
        int number = ++listening;
        double pause = settings.Di.Pause;
        try
        {
            // (from the name on: it takes a second or so to be recognized, and you may have gone straight on)
            var hears = dictation.Start(ear, named ? 2.2 : 0);
            if (listener != null)
            {
                if (hears != ear) hears.Heard += listener.Sound;
                if (pause <= 0 && (named || unasked)) pause = DiSettings.UsualPause;
                if (pause > 0) listener.Listen(number, pause, start: named || unasked ? 5 : 15, skip: named ? 0.5 : 0);
                else listener.Off();
            }
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"DI: listening: {ex.Message}");
            Fail(F("Can't listen: {0}", ex.Message));
            return;
        }
        Set(DiState.Listening);
        if (named) Check(number);
    }

    /// <summary>Stops listening: what was said is asked.</summary>
    public async void Mute() => await FinishAsync(send: true);

    /// <param name="note">Why it isn't sent.</param>
    /// <param name="ended">You've stopped talking already.</param>
    private async Task FinishAsync(bool send, string note = "", bool ended = false)
    {
        if (!dictation.Running || State == DiState.Hearing) return;
        Set(DiState.Hearing);
        string heard = "";
        try
        {
            if (send) heard = await dictation.FinishAsync(ended);
            else dictation.Cancel();
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"DI: dictation: {ex}");
            dictation.Dispose();
            if (!disposed) Fail(F("Can't listen: {0}", ex.Message));
            return;
        }
        finally { if (!disposed) Wait(); }
        if (disposed) return;
        TellWhoHears();
        heard = heard.Trim();
        if (named && heard.Length > 0)
        {
            if (WakeWord.After(heard, settings.Di) is { } rest) heard = rest;
            // (another language than the speech model's: Windows' recognizer may not know the name)
            else if (!confirmed && SpeechModel.Fits) { NotNamed(); return; }
            // only the name: now what you want
            if (heard.Length == 0) { State = DiState.Ready; if (ended) Talk(named: false, unasked: true); else Rest(); return; }
        }
        if (heard.Length > 0)
        {
            byVoice = true;
            into = window;
            // (a yes to "shall I paste it?" is one too)
            pasteAsked = DiPaste.Asked(heard) || pasteAsked && YesNo(heard) == true;
            Heard(heard);
            return;
        }
        if (send && dictation.Silent) { Fail(F("No sound from {0}", dictation.Device)); return; }
        Rest(send ? F("No words heard from {0}", dictation.Device) : note);
    }

    /// <summary>A program that could still hear you, named on the whiteboard (once, until it's another).</summary>
    private void TellWhoHears()
    {
        string by = string.Join(", ", Quiet.StillHear.Select(h => F("{0} ({1})", h.Program, h.Device)).Distinct());
        if (by == heardBy) return;
        heardBy = by;
        if (by.Length > 0) board.Note(F("Still heard you: {0}. DI hears you by that device, so it can't be muted. Turn on Audio → Noise, and record its output there.", by), icon: "⚠");
    }

    // ---------------------------------------------------------------- by itself: its name, and when you've stopped talking

    /// <summary>What it listens for by itself, as it's set (at the start, and when that changes).</summary>
    public void SetListening()
    {
        if (disposed) return;
        var d = settings.Di;
        if ((d.Wake || d.Pause > 0 || d.FollowUp) && listener == null)
        {
            var l = listener = new Listener();
            l.Woke += kind => ui.BeginInvoke(() => { if (listener == l) { if (kind == WakeWord.Name) Named(); else ToldToStop(sure: kind == WakeWord.NameStop); } });
            l.Done += (number, said) => ui.BeginInvoke(() => { if (listener == l) Ended(number, said); });
            l.Failed += why => ui.BeginInvoke(() => { if (listener == l) { deaf = why; Tell(); } });
        }
        deaf = "";
        openedAt = default;
        if (d.Wake) upkeep.Start(); else upkeep.Stop();
        Upkeep();
        if (!dictation.Running) Wait();
        Tell();
    }

    /// <summary>Nothing being said: it listens for its name, or for nothing.</summary>
    private void Wait()
    {
        if (!settings.Di.Wake || paused) { listener?.Off(); return; }
        try { listener?.WaitForName(WakeWord.Keywords(settings.Di, speaking), fresh: speaking); }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: its wake word: {ex.Message}"); deaf = ex.Message; }
    }

    /// <summary>Nothing listened for while its settings learn how you say its name.</summary>
    public void Pause(bool on)
    {
        if (disposed) return;
        paused = on;
        if (on && dictation.Running) _ = FinishAsync(send: false);
        if (on) Quieten();
        if (!dictation.Running) Wait();
        if (on && State == DiState.Speaking) Rest();
    }

    /// <summary>The microphone open while it waits for its name: again if it went away or another was picked, and let go of when it doesn't.</summary>
    private async void Upkeep()
    {
        if (disposed || opening || dictation.Running) return;
        if (ear is { } old && (!settings.Di.Wake || old.Stalled || old.Input != Shared.Audio.AppAudio.Settings.Input))
        {
            ear = null;
            old.Dispose();
            openedAt = default;
        }
        // (one that can't be opened: every half a minute)
        if (ear != null || !settings.Di.Wake || DateTime.UtcNow - openedAt < TimeSpan.FromSeconds(30)) return;
        opening = true;
        openedAt = DateTime.UtcNow;
        string was = deaf;
        try
        {
            // (opening one can take a second)
            var e = await Task.Run(() => new Ear());
            if (disposed || !settings.Di.Wake) { e.Dispose(); return; }
            e.Heard += part => listener?.Sound(part);
            ear = e;
            deaf = "";
        }
        catch (Exception ex)
        {
            if (deaf != ex.Message) Logging.Log.Here.Warn($"DI: listening for its name: {ex.Message}");
            deaf = ex.Message;
        }
        finally { opening = false; }
        if (deaf != was) Tell();
    }

    private void Named()
    {
        if (disposed || paused || !settings.Di.Wake || dictation.Running || State == DiState.Hearing) return;
        // (its own voice)
        if (speaking && saysName) return;
        Logging.Log.Here.Info("DI: its name was heard");
        Talk(named: true, unasked: false);
    }

    /// <summary>"Daisy, stop", or only "stop", while it speaks: it's silent at once, and nothing else changes.</summary>
    /// <param name="sure">The name was in it; else the good speech model is asked whether that was all you said.</param>
    private async void ToldToStop(bool sure)
    {
        bool Could() => !disposed && !paused && speaking && !dictation.Running && State != DiState.Hearing && !(saysStop && (!sure || saysName));
        if (!Could()) return;
        if (!sure && SpeechModel.Fits)
        {
            if (ear is not { } e || !SpeechModel.Ready) return;
            int now = speech;
            string heard;
            try { heard = await SpeechModel.Recognize(e.Last(1.6)); }
            catch (Exception ex) { Logging.Log.Here.Warn($"DI: checking \"stop\": {ex.Message}"); return; }
            if (now != speech || !Could() || !IsStop(heard)) return;
        }
        Logging.Log.Here.Info("DI: told to stop talking");
        Quieten();
        Wait();
        Rest();
    }

    /// <summary>"Stop" on its own, or with a name (however it was written down) before it.</summary>
    private bool IsStop(string heard) => OrderIn(WakeWord.After(heard, settings.Di, start: true) ?? heard, out _) == Order.Stop
        || Regex.IsMatch(heard, @"^\W*(?!.*(?:n['’]t|\bnot|\bto|\bthe)\b)(?:[\w'’]+\W+){1,2}stop(?:ped|s)?\W*$", RegexOptions.IgnoreCase);

    /// <summary>The voice off, now.</summary>
    private void Quieten()
    {
        Voice.Hush();
        speech++;
        speaking = false;
    }

    /// <summary>Reads it out, listening for "stop" meanwhile.</summary>
    private async void Speak(string words)
    {
        if (silent) return;
        Voice.Speak(settings, words, settings.Di.VoiceOn);
        if (settings.VoiceMuted || settings.Voice == Voice.Off) return;
        int now = ++speech;
        speaking = true;
        saysName = WakeWord.Among(words, settings.Di);
        saysStop = Regex.IsMatch(words, @"\bstop", RegexOptions.IgnoreCase);
        if (!dictation.Running) Wait();
        // (it takes a moment to start)
        for (int i = 0; now == speech && !disposed && (i < 15 || Voice.Talking); i++) await Task.Delay(100);
        if (now != speech || disposed) return;
        speaking = false;
        if (!dictation.Running) Wait();
    }

    /// <summary>The good speech model asked whether the name was really said; if not, it stops listening at once.</summary>
    private async void Check(int number)
    {
        if (!SpeechModel.Fits) return;
        try
        {
            await Task.Delay(250); // (the end of the name)
            if (number != listening) return;
            string? after = WakeWord.After(await dictation.SoFarAsync(), settings.Di);
            if (disposed || number != listening) return;
            // (an unusual name is clearer to it with more of what comes after)
            if (after == null && !WakeWord.IsUsual(settings.Di))
            {
                await Task.Delay(700);
                if (disposed || number != listening || !dictation.Running) return;
                after = WakeWord.After(await dictation.SoFarAsync(), settings.Di);
                if (disposed || number != listening) return;
            }
            bool said = after != null;
            // (a short question said in one go with the name may be over already: it would wait for you to start)
            if (after?.Length > 0 && dictation.Running && State == DiState.Listening) listener?.Listen(number, settings.Di.Pause > 0 ? settings.Di.Pause : DiSettings.UsualPause, start: 5, skip: -1);
            confirmed = said;
            if (!said && dictation.Running && State == DiState.Listening) { dictation.Cancel(); Wait(); NotNamed(); }
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: checking its name: {ex.Message}"); } // (checked again in all that's said)
    }

    private void NotNamed()
    {
        Logging.Log.Here.Info("DI: that wasn't its name");
        Rest();
    }

    /// <summary>You've stopped talking, or didn't start.</summary>
    private void Ended(int number, bool said)
    {
        if (disposed || number != listening || !dictation.Running || State != DiState.Listening) return;
        _ = FinishAsync(send: said || !named && !unasked, ended: true);
    }

    /// <summary>Once what it said has been read out, it listens for what you say to it, if that's on and you're talking to it.</summary>
    private void FollowUp()
    {
        if (settings.Di.FollowUp && byVoice && !busy | asking != null && !dictation.Running && State is DiState.Ready or DiState.Asking) Talk(named: false, unasked: true);
    }

    /// <summary>The same for a question it asks (which shows as such, not as speaking).</summary>
    private async void FollowQuestion(ToolCard card)
    {
        if (silent || !settings.Di.FollowUp || !byVoice || settings.VoiceMuted || settings.Voice == Voice.Off) return;
        await Task.Delay(1500);
        while (Voice.Talking && !disposed) await Task.Delay(100);
        if (!disposed && asking?.Card == card) FollowUp();
    }

    // ---------------------------------------------------------------- what's said to DI itself

    internal enum Order { None, New, Compact, Stop }

    private const string Polite = @"^(?:(?:ok|okay|hey|please|now|let's|lets|can you|could you|di)[\s,]+)*";

    /// <summary>
    /// What you said, if it's for DI itself: all of it has to be the order ("compact the conversation"), so a question that
    /// has the words in it isn't one; only "new session" can have what it's about after it (<paramref name="rest"/>).
    /// </summary>
    internal static Order OrderIn(string heard, out string rest)
    {
        rest = "";
        const RegexOptions any = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var fresh = Regex.Match(heard, Polite + @"(?:(?:start|begin|open|create|make|give me)\s+(?:up\s+)?)?(?:a\s+|the\s+)?(?:brand\s+)?new\s+(?:session|chat|conversation)(?:\s+(?:please|now))?(?<end>\s*$|\s*[.,!?;:]\s*|\s+(?=and\s))", any);
        if (fresh.Success)
        {
            rest = Regex.Replace(heard[(fresh.Index + fresh.Length)..], @"^(?:and|then|please|now)\b[\s,]*", "", any).Trim(' ', '.', ',');
            if (rest.Length > 0) rest = char.ToUpper(rest[0]) + rest[1..];
            return Order.New;
        }
        const string end = @"[\s.,!?]*$";
        if (Regex.IsMatch(heard, Polite + @"compact(?:\s+(?:it|this|that|the|our|my|session|conversation|chat|context|now|please))*" + end, any)) return Order.Compact;
        if (Regex.IsMatch(heard, Polite + @"(?:stop|cancel|never\s?mind)(?:\s+(?:it|that|this|now|please|talking))*" + end, any)) return Order.Stop;
        return Order.None;
    }

    /// <summary>Yes or no to a question; null: neither.</summary>
    internal static bool? YesNo(string heard)
    {
        string s = Regex.Replace(heard.ToLowerInvariant(), @"[^\p{L}' ]+", " ").Trim();
        s = Regex.Replace(s, @"\s+", " ");
        if (Regex.IsMatch(s, @"^(?:(?:yes|yeah|yep|yup|sure|ok|okay|allow|allow it|go ahead|do it|please|please do|that's fine)\s?)+$")) return true;
        if (Regex.IsMatch(s, @"^(?:(?:no|nope|deny|don't|do not|no thanks|don't do it|don't do that|thanks|cancel|stop)\s?)+$")) return false;
        return null;
    }

    /// <summary>What was said without the "reply silently" it ended (or began) with.</summary>
    internal static string Silently(string words, out bool silent)
    {
        const RegexOptions any = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        // (the speech model often writes "replies silently")
        const string way = @"(?:(?:repl(?:y|ied|ies)|respond|answer)(?:\s+(?:to\s+)?(?:me|this|that|it))?\s+(?:silent(?:ly|\s+lee)?|in\s+silence|without\s+(?:speaking|talking))|silent(?:ly)?\s+(?:reply|response|answer)|(?:do not|don['’]t)\s+(?:speak|talk|say\s+anything))";
        const string lead = @"(?:(?:and|but|then|just|please|also)[\s,]+)*";
        // (not "how do I install it silently?": on its own only as a sentence of its own)
        string rest = Regex.Replace(words, @"(?:(?:^|[\s,;:-]+)" + lead + way + @"|(?<=[.!?])\s+" + lead + @"silently)(?:[\s,]+please)?[\s.,!?]*$", "", any);
        if (rest == words) rest = Regex.Replace(words, @"^\W*" + lead + way + @"[\s]*[,.:;!]\s*(?:and\s+)?", "", any);
        silent = rest != words;
        return silent ? rest.Trim(' ', ',') : words;
    }

    private void Heard(string words)
    {
        State = DiState.Thinking;
        words = Silently(words, out bool quiet);
        // (the answer to a question of its own belongs to what you asked before)
        silent = quiet || silent && asking != null;
        if (words.Length == 0)
        {
            // (only that: about the answer it's working on)
            silent = busy;
            if (asking != null) Quieten();
            Rest();
            return;
        }
        // ("Daisy, compact" after a click)
        if (OrderIn(words, out _) == Order.None && WakeWord.After(words, settings.Di, start: true) is { Length: > 0 } told && OrderIn(told, out _) != Order.None) words = told;
        // (it was speaking: that's what stops, and it has)
        if (cut && OrderIn(words, out _) == Order.Stop) { Rest(); return; }
        if (asking is { } a)
        {
            board.Mine(words);
            a.Aloud(words);
            return;
        }
        switch (OrderIn(words, out string rest))
        {
            case Order.New: NewSession(rest); break;
            case Order.Compact: Compact(); break;
            case Order.Stop: Stop(); break;
            default: Ask(words); break;
        }
    }

    /// <summary>The session left (it stays among the AI's own) and another started; <paramref name="first"/> is asked in it.</summary>
    private void NewSession(string first)
    {
        if (disposed) return;
        Quieten();
        if (agent is { } old) Task.Run(old.Dispose);
        agent = null;
        asking?.Card.Denied(T("New session"));
        asking = null;
        running = null;
        busy = told = remind = said = stopping = compacting = compactNext = allowAll = false;
        step = "";
        text.Clear();
        info = Fresh();
        Remember();
        ShowSize();
        ShowCompact();
        Logging.Log.Here.Info("DI: new session");
        board.Note(T("New session"), icon: "\u2726");
        if (!Ensure()) return;
        if (first.Length > 0) Ask(first); else Say(T("New session."), keep: false);
    }

    /// <summary>The conversation summarised (/compact), once it's done with what it's on. Not a word is said about it: it's on the whiteboard.</summary>
    private void Compact()
    {
        if (compacting) return;
        if (!info.Started) { board.Note(T("There's nothing to compact yet.")); Rest(); return; }
        if (settings.Di.Compacted) { Rest(); return; }
        if (busy) { compactNext = true; ShowCompact(); Rest(); return; }
        if (!Ensure()) return;
        busy = compacting = settings.Di.Compacted = true;
        summed = false;
        ShowCompact();
        text.Clear();
        agent!.Send("/compact");
        Logging.Log.Here.Info("DI: compacting");
        Set(DiState.Thinking);
    }

    /// <summary>The whiteboard's button: gray from when it's clicked until there's something new to summarise.</summary>
    private void ShowCompact() => board.CanCompact = info.Started && !compacting && !compactNext && !settings.Di.Compacted;

    private void Stop()
    {
        Quieten();
        if (busy) { stopping = true; agent?.Interrupt(); }
        Rest();
    }

    // ---------------------------------------------------------------- asking

    /// <summary>Asks it (one asked while it's busy is read after the step it's on).</summary>
    public void Ask(string question, IReadOnlyList<ImageData>? images = null)
    {
        if (disposed) return;
        board.Mine(question, images);
        if (!Ensure()) return;
        text.Clear();
        said = stopping = false;
        busy = true;
        step = "";
        // (Antigravity takes no instructions of its own: they go ahead of the first question)
        string sent = !told && info.Provider.Length > 0 && Provider?.IsAntigravity == true ? Prompt + "\n\nThe first question:\n" + question : question;
        if (remind) sent += Reminder;
        told = true;
        remind = false;
        agent!.Send(sent, images);
        if (!info.Started || settings.Di.Compacted) { info.Started = true; settings.Di.Compacted = false; settings.Save(); }
        ShowCompact();
        Logging.Log.Here.Info($"DI: asked ({question.Length} characters)");
        Set(DiState.Thinking);
    }

    private Provider? Provider => settings.Providers.FirstOrDefault(p => p.Id == info.Provider);

    /// <summary>The AI running and ready to be asked; false (saying why) if it can't be.</summary>
    private bool Ensure()
    {
        if (agent is { Running: true }) return true;
        starting = true;
        try
        {
            IAgent a;
            if (info.Provider.Length > 0)
            {
                if (Provider is not { } p) throw new InvalidOperationException(T("That AI isn't set up any more."));
                // (as it's set up, with DI's instructions; what it would ask about is refused, whatever Allow everything says)
                var mine = JsonSerializer.Deserialize<Provider>(JsonSerializer.Serialize(p))!;
                mine.Instructions = Prompt + "\n" + p.Instructions;
                if (!p.IsAntigravity) a = ApiAgent.Start(mine, info, ui, () => false);
                else a = AntigravityAgent.Start(AntigravityAgent.FindExe() ?? throw new InvalidOperationException(T("Google's Antigravity CLI isn't installed.")), mine, info, ui, () => false);
            }
            else
            {
                string exe = findExe() ?? throw new InvalidOperationException(T("Claude Code isn't installed."));
                // (a light effort and no agents of its own: a quick answer; with agents it hands them each web page, at a minute a question)
                a = ClaudeProcess.Start(exe, info, ui, false, ClaudeAccounts.FolderFor(settings, info.Account), Prompt, ["--effort", "low", "--disallowedTools", "Agent"]);
            }
            agent = a;
            a.Message += e => { if (agent == a && !disposed) OnMessage(e); };
            a.Exited += why => { if (agent == a) OnExited(why); };
            return true;
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"DI: starting its AI: {ex.Message}");
            Fail(ex.Message);
            return false;
        }
        finally { starting = false; }
    }

    private void OnExited(string why)
    {
        agent = null;
        if (disposed || !busy) return;
        asking?.Card.Denied("");
        asking = null;
        if (compacting) settings.Di.Compacted = false;
        busy = compacting = compactNext = false;
        ShowCompact();
        Fail(why.Split('\n').LastOrDefault(l => l.Trim().Length > 0)?.Trim() ?? T("Claude Code stopped"));
    }

    // ---------------------------------------------------------------- the answer

    private static string? Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static JsonElement Obj(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

    private void OnMessage(JsonElement e)
    {
        try
        {
            // (what its own agents say isn't the answer, but what they use counts, and they may ask)
            if (Str(e, "type") == "assistant" && Obj(Obj(e, "message"), "content") is { ValueKind: JsonValueKind.Array } parts)
                foreach (var b in parts.EnumerateArray()) if (Str(b, "type") == "tool_use") Touch(Str(b, "name") ?? "", Obj(b, "input"));
            if (Str(e, "parent_tool_use_id") != null && Str(e, "type") != "control_request") return;
            switch (Str(e, "type"))
            {
                case "stream_event": Stream(Obj(e, "event")); break;
                // (a message that wasn't streamed: Claude Code's own, such as your plan's limit)
                case "assistant" when text.Length == 0 && Obj(Obj(e, "message"), "content") is { ValueKind: JsonValueKind.Array } blocks:
                    foreach (var b in blocks.EnumerateArray()) if (Str(b, "type") == "text") text.Append(Str(b, "text"));
                    break;
                case "system" when Str(e, "subtype") == "compact_boundary": Compacted(Obj(e, "compact_metadata")); break;
                case "control_request" when Str(Obj(e, "request"), "subtype") == "can_use_tool": Permission(Str(e, "request_id") ?? "", Obj(e, "request")); break;
                case "rate_limit_event" when info.Provider.Length == 0 && (ClaudeAccounts.Of(settings, info.Account) is not { } on || ClaudeAccounts.IsClaudeCodes(on)):
                    usage.FromRateLimit(Obj(e, "rate_limit_info"));
                    break;
                case "rate_limit_event" when info.Provider.Length == 0:
                    elsewhere = PlanUsage.Merge(elsewhere, Obj(e, "rate_limit_info"), info.Account);
                    ShowSize();
                    break;
                case "system" when Str(e, "subtype") == "init": model = Str(e, "model") ?? model; break;
                case "user" when running != null && Obj(Obj(e, "message"), "content") is { ValueKind: JsonValueKind.Array } results:
                    foreach (var b in results.EnumerateArray())
                        if (Str(b, "type") == "tool_result" && Str(b, "tool_use_id") == running?.Id) Ran(Str(b, "content") ?? "", Obj(b, "is_error").ValueKind == JsonValueKind.True);
                    break;
                case "result": Ran("", false); Result(e); break;
            }
        }
        catch (Exception ex) { Logging.ErrorLog.Write("DI message", ex); }
    }

    private void Stream(JsonElement ev)
    {
        switch (Str(ev, "type"))
        {
            case "message_start":
                Size(Obj(Obj(ev, "message"), "usage"));
                text.Clear();
                // (a question asked just as the last answer ended is a turn of its own)
                if (!busy) { busy = true; said = false; }
                step = "";
                Working(DiState.Thinking);
                break;
            case "message_delta": Size(Obj(ev, "usage")); break;
            case "content_block_start" when Str(Obj(ev, "content_block"), "type") == "tool_use":
                string tool = Str(Obj(ev, "content_block"), "name") ?? "";
                if (tool is "WebSearch" or "WebFetch") { Working(DiState.Searching); break; }
                step = tool == "ToolSearch" ? "" : F("Using {0}", tool);
                Working(DiState.Thinking);
                break;
            case "content_block_start" when Str(Obj(ev, "content_block"), "type") == "text":
                Working(DiState.Answering);
                break;
            case "content_block_delta" when Str(Obj(ev, "delta"), "type") == "text_delta" && !compacting:
                text.Append(Str(Obj(ev, "delta"), "text"));
                // (the sentence to say is whole once the board, or what to copy, starts: said while that's still being written)
                if (!said && text.ToString() is var so && Regex.Match(so, "<(board|clip)>", RegexOptions.IgnoreCase) is { Success: true, Index: > 0 and var at }) Say(so[..at]);
                break;
        }
    }

    // ---------------------------------------------------------------- how big the session is

    private static long Num(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;

    private void Size(JsonElement used)
    {
        long n = Num(used, "input_tokens") + Num(used, "cache_read_input_tokens") + Num(used, "cache_creation_input_tokens");
        // (the summing up of a long conversation reads all of it: what's left is said when that's done)
        if (n <= 0 || compacting) return;
        context = n;
        ShowSize();
    }

    /// <summary>On the whiteboard: how full the AI's context is, and how much of your plan is used.</summary>
    private void ShowSize()
    {
        if (disposed) return;
        settings.Di.Context = context;
        long limit = agent?.ContextWindow is int known ? known : model.Contains("1m", StringComparison.OrdinalIgnoreCase) || context > 200_000 ? 1_000_000 : 200_000;
        string size = F("{0} of {1} tokens ({2:P0})", Palette.Tokens(context), Palette.Tokens(limit), (double)context / limit);
        bool main = ClaudeAccounts.Of(settings, info.Account) is not { } on || ClaudeAccounts.IsClaudeCodes(on);
        var (session, week) = info.Provider.Length > 0 ? (null, null) : main ? (usage.Session, usage.Week) : (elsewhere?.Session, elsewhere?.Week);
        var plan = new List<string>();
        var tip = new List<string>
        {
            F("The conversation: {0:N0} of the {1:N0} tokens the AI can hold. Compact or New Session makes room.", context, limit),
            F("Answers: {0} · read {1} · written {2}", info.Turns, Palette.Tokens(info.InputTokens + info.CacheReadTokens + info.CacheWriteTokens), Palette.Tokens(info.OutputTokens)),
        };
        foreach (var (name, w) in new[] { (T("5 h"), session), (T("Week"), week) })
            if (w != null)
            {
                plan.Add(F("{0} {1:P0}", name, w.Used));
                if (w.Resets is { } at) tip.Add(F("{0}: {1:P0} of your plan, resets {2:ddd} {2:t}", name, w.Used, at));
            }
        board.Size(size, string.Join(" · ", plan), string.Join("\n", tip), (double)context / limit);
    }

    /// <summary>A tool that isn't the web's was used: the session may hold things of yours from here on.</summary>
    private void Touch(string tool, JsonElement input)
    {
        // (a long page or result Claude Code put in a file of this session's, read back: still the web's)
        if (tool is "Read" or "Grep" && (Str(input, "file_path") ?? Str(input, "path")) is { } path && Path.IsPathFullyQualified(path)
            && Path.GetFullPath(path).Contains($@"\{info.Id}\tool-results\", StringComparison.OrdinalIgnoreCase)) return;
        if (settings.Di.Touched || tool is "WebSearch" or "WebFetch" or "AskUserQuestion" or "TodoWrite" or "ToolSearch" or "Agent" or "Task") return;
        settings.Di.Touched = true;
        settings.Save();
    }

    /// <summary>What it's doing, unless you're talking again already.</summary>
    private void Working(DiState s)
    {
        if (!busy || asking != null || State is DiState.Listening or DiState.Hearing or DiState.Speaking) return;
        Set(s);
    }

    // ---------------------------------------------------------------- what it asks you

    /// <summary>
    /// It wants to use a tool. The web is let through while the session has used nothing else (a page it's told to open
    /// could carry what it knows away in its address); anything else is asked on the whiteboard and aloud.
    /// </summary>
    private void Permission(string id, JsonElement r)
    {
        string tool = Str(r, "tool_name") ?? "Tool";
        var input = Obj(r, "input").Clone();
        var me = agent;
        if (tool == "WebSearch" || allowAll && tool != "AskUserQuestion" || tool == "WebFetch" && !settings.Di.Touched) { me?.Answer(id, true, input); return; }
        // (one at a time: it's told to ask again)
        if (asking != null) { me?.Answer(id, false, input, "The user is still answering another question: wait for that, then ask for this again."); return; }
        var card = new ToolCard(Str(r, "tool_use_id") ?? id, tool) { Root = info.Folder };
        card.SetInput(input);
        if (tool == "AskUserQuestion")
        {
            var first = Obj(input, "questions") is { ValueKind: JsonValueKind.Array } qs && qs.GetArrayLength() > 0 ? Str(qs[0], "question") : null;
            card.AskQuestions(input, answers =>
            {
                if (answers == null) me?.Answer(id, false, input, "The user skipped the question without answering. Carry on with your best judgement.");
                else
                {
                    var updated = JsonNode.Parse(input.GetRawText())!.AsObject();
                    updated["answers"] = answers;
                    using var doc = JsonDocument.Parse(updated.ToJsonString());
                    me?.Answer(id, true, doc.RootElement.Clone());
                }
                Answered();
            });
            asking = (card, words =>
            {
                card.Denied("");
                me?.Answer(id, false, input, "The user answered aloud instead: \"" + words + "\"");
                Answered();
            });
            Speak(first is { Length: > 0 and < MostSpoken } ? first : T("I have a question for you."));
        }
        else
        {
            string what = ToolCard.Summary(tool, input, info.Folder);
            card.Ask(F("Let DI use {0}? {1}", tool, what), (allow, all) =>
            {
                if (all) allowAll = true;
                if (allow) { Touch(tool, input); running = card; }
                me?.Answer(id, allow, input, allow ? null : "The user said no to this. Ask them what they'd like instead.");
                Answered();
            });
            asking = (card, words =>
            {
                if (YesNo(words) is { } yes) { card.AnswerNow(yes); return; }
                card.Denied("");
                me?.Answer(id, false, input, "The user didn't approve this: they said something else, which is their next message. Say nothing about this one: just answer that.");
                Answered();
                me?.Send(words);
            });
            Speak(F("May I use {0}?", tool));
        }
        Logging.Log.Here.Info($"DI: asks to use {tool}");
        board.Ask(card);
        FollowQuestion(card);
        if (State is not (DiState.Listening or DiState.Hearing)) Set(DiState.Asking);
    }

    private void Ran(string result, bool error)
    {
        running?.SetResult(result, error);
        running = null;
    }

    private void Answered()
    {
        asking = null;
        Quieten();
        Rest();
    }

    // ---------------------------------------------------------------- the answer

    private void Compacted(JsonElement meta)
    {
        long N(string name) => Num(meta, name);
        if (N("post_tokens") > 0) { context = N("post_tokens"); ShowSize(); }
        board.Note(N("post_tokens") > 0 ? F("The conversation was compacted (summarised): {0} → {1} tokens of context.", Palette.Tokens(N("pre_tokens")), Palette.Tokens(N("post_tokens")))
            : T("The conversation was compacted (summarised) to make room."), icon: "✂");
        // (by itself, in the middle of an answer: nothing to say)
        if (compacting) summed = true;
    }

    private void Result(JsonElement e)
    {
        if (!busy) return;
        busy = false;
        step = "";
        var used = Obj(e, "usage");
        info.InputTokens += Num(used, "input_tokens");
        info.OutputTokens += Num(used, "output_tokens");
        info.CacheReadTokens += Num(used, "cache_read_input_tokens");
        info.CacheWriteTokens += Num(used, "cache_creation_input_tokens");
        info.Turns++;
        ShowSize();
        settings.Save();
        string answer = text.Length > 0 ? text.ToString() : Str(e, "result") ?? "";
        text.Clear();
        bool error = Obj(e, "is_error").ValueKind == JsonValueKind.True || (Str(e, "subtype") ?? "success") != "success";
        if (stopping) { if (compacting && !summed) settings.Di.Compacted = false; stopping = compacting = compactNext = false; ShowCompact(); board.Note(T("Stopped")); Rest(); return; }
        if (compacting)
        {
            compacting = false;
            if (summed) Rest();
            else { settings.Di.Compacted = false; string why = Str(e, "result") is { Length: > 0 } w ? w : T("Compacting the conversation didn't work."); Fail(why); }
            said = false;
            ShowCompact();
            return;
        }
        if (error)
        {
            string why = Str(e, "result") is { Length: > 0 } r ? r : answer.Length > 0 ? answer : T("Something went wrong");
            Logging.Log.Here.Warn($"DI: {why}");
            compactNext = false;
            ShowCompact();
            Fail(why);
            return;
        }
        string? clip = ClipIn(answer);
        var (spoken, shown, more) = Split(answer);
        // (silent: the whiteboard is the only answer, unless it's pasted where you are)
        board.Reply(shown, more || silent && PasteIn(answer) == null, pictures: !settings.Di.Touched);
        if (PasteIn(answer) is { } paste) { said = true; _ = PasteAsync(paste, spoken); }
        else if (clip != null) _ = CopyAsync(clip);
        if (!said) Say(spoken.Length > 0 ? spoken : shown.Length > 0 ? T("It's on the whiteboard.") : "");
        if (State is not (DiState.Listening or DiState.Hearing or DiState.Speaking)) Rest();
        if (compactNext) { compactNext = false; Compact(); }
    }

    /// <summary>What an answer puts on the clipboard (a code block's marks round it left out), or null.</summary>
    internal static string? ClipIn(string answer) => Tagged(answer, "clip") is { Length: > 0 } clip ? clip : null;

    /// <summary>What an answer pastes where you are ("": what's on the clipboard already), or null.</summary>
    internal static string? PasteIn(string answer) => Tagged(answer, "paste");

    private static string? Tagged(string answer, string tag)
    {
        // (only a whole one: not what an answer that was cut off had of it)
        var m = Regex.Match(answer, $@"<{tag}>[ \t]*\r?\n?(.*?)\s*</{tag}>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        string clip = m.Groups[1].Value.Replace("\r\n", "\n");
        if (Regex.Match(clip, @"^\s*```[^\n]*\n(.*?)\n?```\s*$", RegexOptions.Singleline) is { Success: true } code) clip = code.Groups[1].Value;
        return clip.Trim().Length > 0 ? clip : "";
    }

    /// <summary>Copies it (unless it's there already) and pastes it into the window you asked from; said once it's known.</summary>
    private async Task PasteAsync(string what, string spoken)
    {
        nint there = into;
        bool may = pasteAsked, pasted = false;
        if (what.Length > 0 && !await CopyAsync(DiPaste.Clean(what))) return;
        try { pasted = may && await DiPaste.PasteAsync(there); }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: pasting: {ex.Message}"); }
        Logging.Log.Here.Info($"DI: {(pasted ? "pasted" : may ? "not pasted: another window, or a key held" : "not pasted: it wasn't asked for")}");
        if (disposed) return;
        string how = pasted ? spoken.Length > 0 ? spoken : T("Pasted.") : may ? T("I couldn't paste it there. It's on your clipboard.") : T("It's on your clipboard.");
        if (!pasted) { board.Note(how); if (silent) board.Open(activate: false); }
        if (!busy) Say(how);
    }

    private async Task<bool> CopyAsync(string clip)
    {
        bool done = false;
        try
        {
            var picture = Regex.Match(clip.Trim(), @"^!\[[^\]]*\]\((https://[^)\s]+)\)$");
            done = picture.Success ? await board.CopyPictureAsync(picture.Groups[1].Value, fetch: !settings.Di.Touched) : Ui.Copy(clip.Replace("\n", "\r\n"));
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: to the clipboard: {ex.Message}"); }
        Logging.Log.Here.Info($"DI: {(done ? "on" : "couldn't be put on")} the clipboard ({clip.Length} characters)");
        if (!done && !disposed) Fail(T("It couldn't be put on the clipboard."));
        return done;
    }

    /// <summary>What went on the clipboard, as the whiteboard shows it (so you see what you'll paste).</summary>
    private static string ClipShown(string clip)
    {
        if (clip.Trim().StartsWith("![")) return "📋 " + T("On the clipboard") + ":\n\n" + clip.Trim();
        var lines = clip.Replace("```", "\u2032\u2032\u2032").Split('\n');
        const int most = 30;
        return "📋 " + T("On the clipboard") + ":\n\n```\n" + string.Join("\n", lines.Take(most)) + (lines.Length > most ? "\n" + F("… ({0} lines)", lines.Length) : "") + "\n```";
    }

    /// <summary>
    /// An answer's parts: what's said, short however it was written (two sentences or 220 characters at most, no list), all of it as it's shown, and
    /// whether that's more than was said.
    /// </summary>
    internal static (string Spoken, string Shown, bool More) Split(string answer)
    {
        string? clip = PasteIn(answer) is { Length: > 0 } paste ? paste : ClipIn(answer);
        answer = Regex.Replace(answer, @"<(clip|paste)>.*?(</\1>|\z)", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var m = Regex.Match(answer, @"<board>(.*?)(</board>|\z)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string board = m.Success ? m.Groups[1].Value.Trim() : "";
        string rest = (m.Success ? answer.Remove(m.Index, m.Length) : answer).Replace("</board>", "", StringComparison.OrdinalIgnoreCase).Trim();
        // (a list left outside the board isn't read out, only what's before it)
        var list = Regex.Match(rest, @"(?m)^\s*([-*|]|\d+[.)])\s");
        string brief = Brief(list.Success ? rest[..list.Index] : rest);
        bool cut = list.Success || brief.Length < Regex.Replace(Voice.Plain(rest), @"\s+", " ").Trim().Length;
        return (brief, (rest + "\n\n" + board + "\n\n" + (clip != null ? ClipShown(clip) : "")).Trim(), board.Length > 0 || cut);
    }

    /// <summary>The first sentence or two, as they're read out.</summary>
    private static string Brief(string rest)
    {
        string plain = Regex.Replace(Voice.Plain(rest), @"\s+", " ").Trim();
        if (plain.Length == 0) return "";
        var sentences = Regex.Split(plain, @"(?<=[.!?])\s+(?=[\p{Lu}\d“""'])");
        string brief = sentences[0];
        if (sentences.Length > 1 && brief.Length + sentences[1].Length < 80) brief += " " + sentences[1];
        return brief.Length <= MostSpoken ? brief : brief[..brief.LastIndexOf(' ', MostSpoken)] + "…";
    }

    /// <param name="keep">It's the answer being worked on (else DI's own words: the state after is at rest).</param>
    private void Say(string words, bool keep = true)
    {
        if (keep) said = true;
        words = Brief(words);
        // (you're talking again: what's on the whiteboard is enough)
        if (State is DiState.Listening or DiState.Hearing) return;
        if (words.Length == 0) { Rest(); return; }
        Speak(words);
        saidAt = DateTime.UtcNow;
        if (silent || settings.VoiceMuted || settings.Voice == Voice.Off) Rest(); else Set(DiState.Speaking);
    }

    // ---------------------------------------------------------------- what shows

    private void Fail(string why)
    {
        problem = why;
        board.Note(why, error: true);
        board.Open(activate: false);
        Set(asking != null ? DiState.Asking : busy ? DiState.Thinking : DiState.Error);
    }

    /// <summary>Back to what it's at: its question, the answer it's working on, or nothing (<paramref name="note"/>: why, in the status).</summary>
    private void Rest(string note = "")
    {
        problem = note;
        Set(asking != null ? DiState.Asking : busy ? said ? DiState.Answering : DiState.Thinking : DiState.Ready);
    }

    private void Set(DiState s)
    {
        // (you're talking: what the AI does meanwhile doesn't show until you're done)
        if (dictation.Running && s is not (DiState.Listening or DiState.Hearing)) return;
        // (the clock counts from your question, and from when it started listening)
        if (s is DiState.Listening or DiState.Hearing || State is DiState.Ready or DiState.Error) since = DateTime.UtcNow;
        State = s;
        if (s is DiState.Ready or DiState.Error or DiState.Asking) timer.Stop(); else timer.Start();
        if (!starting || s == DiState.Error) Tell();
    }

    private void Tell()
    {
        board.Status = Status;
        Changed?.Invoke();
    }

    private void Tick()
    {
        if (State == DiState.Listening && DateTime.UtcNow - since > LongestListen) { _ = FinishAsync(send: false, T("Stopped listening: 2 minutes")); return; }
        // (said: once the voice has started and stopped, or never started)
        if (State == DiState.Speaking && !Voice.Talking && DateTime.UtcNow - saidAt > TimeSpan.FromSeconds(1.5)) { Rest(); FollowUp(); return; }
        Tell();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        timer.Stop();
        upkeep.Stop();
        SpeechModel.Changed -= ModelChanged;
        usage.Changed -= ShowSize;
        dictation.Dispose();
        ear?.Dispose();
        ear = null;
        listener?.Dispose();
        listener = null;
        if (speaking) Voice.Hush();
        // (ending claude.exe can wait up to 1.5 s: not on the UI thread)
        if (agent is { } a) Task.Run(a.Dispose);
        agent = null;
    }
}
