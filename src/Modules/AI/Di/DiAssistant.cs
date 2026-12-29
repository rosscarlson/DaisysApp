using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace DaisysApp.Applets.AI;

/// <summary>
/// DI's side of the talk: your question recorded and recognized (Dictation), asked of an AI in a conversation of its own
/// (the AI, account and model of the session that was showing when DI was opened), its answer read out and, what's worth
/// seeing, handed on for the whiteboard. An answer is "a sentence to say &lt;board&gt;Markdown&lt;/board&gt;": any AI can write
/// that, so it needs no tools of the app's. It can only look things up on the web: nothing it's told, or finds, can touch
/// this PC. All on the UI thread.
/// </summary>
internal sealed class DiAssistant : IDisposable
{
    /// <summary>Listening stops by itself after this (a click that wasn't meant), and what was heard isn't sent.</summary>
    private static readonly TimeSpan LongestListen = TimeSpan.FromMinutes(2);
    private const int MostSpoken = 220;

    private const string Prompt =
        "You are DI, the user's desktop assistant. They talk to you while they play a game or do something else, so every reply is VERY brief. " +
        "A reply is, first, what is read aloud to them: one short plain sentence that answers the question, with no Markdown, links, lists or symbols. " +
        "Then, only if something is worth seeing or copying (names, places, steps, numbers, a list, a link, a picture), a whiteboard they can copy from: " +
        "<board>short Markdown, about 12 lines at most, no introduction</board>. A picture there is ![name](https address of the image file itself), and only one you found. " +
        "The board replaces the one before it: to change or add to that one, write all of it again. Write nothing between steps and nothing after the board. " +
        "Their words come from a speech recognizer and can be misheard, names above all: take the likeliest meaning, given the program they are in. " +
        "If you can't tell what they meant, ask in one short sentence. Look things up on the web when the answer could have changed (games get patched); one or two searches, then answer. Don't use other tools.";

    private readonly AiSettings settings;
    private readonly Func<string?> findExe;
    private readonly PlanUsage usage;
    private readonly SessionInfo info;
    private readonly Dispatcher ui = Application.Current.Dispatcher;
    private readonly Dictation dictation = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly StringBuilder text = new();
    private IAgent? agent;
    private bool disposed, busy, starting, said, told;
    private DateTime since, saidAt;
    private string asked = "";

    /// <summary>What it's doing changed (its state, words or time).</summary>
    public event Action? Changed;

    /// <summary>Something for the whiteboard: what was asked, and the Markdown.</summary>
    public event Action<string, string>? Board;

    /// <summary>What you changed on the whiteboard since it was last written, as Markdown (sent with the next question).</summary>
    public Func<string?>? BoardEdits { get; set; }

    public DiState State { get; private set; }

    /// <summary>The microphone (while it listens), what was heard (while it works on it), what it said, or what went wrong.</summary>
    public string Caption { get => State == DiState.Listening ? dictation.Device : caption; private set => caption = value; }
    private string caption = "";

    public string Doing => State switch
    {
        DiState.Listening => T("Listening"),
        DiState.Hearing => T("Working out what you said"),
        DiState.Thinking => T("Thinking"),
        DiState.Searching => T("Searching the web"),
        DiState.Answering => T("Writing"),
        DiState.Speaking => T("Speaking"),
        DiState.Error => T("Something went wrong"),
        _ => SpeechModel.Percent is { } p ? F("Getting the speech model: {0}%", p) : T("Ready"),
    };

    /// <summary>How long it's been at it ("" at rest).</summary>
    public string Clock => State is DiState.Ready or DiState.Error or DiState.Speaking ? "" : Palette.Time((DateTime.UtcNow - since).TotalSeconds);

    public double Loudness => dictation.Level;

    /// <param name="like">The session showing in the AI tab: DI uses its AI, account and model (one on another PC, or none: Claude Code as new sessions do).</param>
    public DiAssistant(AiSettings settings, Func<string?> findExe, PlanUsage usage, SessionInfo? like)
    {
        this.settings = settings;
        this.findExe = findExe;
        this.usage = usage;
        bool here = like is { Remote: not { Length: > 0 } };
        string provider = here && settings.Providers.Any(p => p.Id == like!.Provider) ? like!.Provider : "";
        info = new SessionInfo
        {
            Name = "DI", Folder = Folder, Provider = provider, Mode = "manual",
            Model = here && like!.Provider == provider ? like.Model : provider.Length == 0 ? settings.Model : "",
            Account = provider.Length > 0 ? null : here && like!.Provider.Length == 0 ? like.Account ?? settings.ActiveAccount : settings.ActiveAccount,
        };
        Directory.CreateDirectory(Folder);
        timer.Tick += (_, _) => Tick();
        // (started now, so the first question doesn't wait for them)
        Ensure();
        SpeechModel.Changed += ModelChanged;
        if (SpeechModel.Fits) GetModel();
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

    private void ModelChanged() => ui.BeginInvoke(() => { if (!disposed) Changed?.Invoke(); });

    /// <summary>Its working folder: empty, so no project's CLAUDE.md is read with each question.</summary>
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "DI");

    // ---------------------------------------------------------------- listening

    /// <summary>A click: starts listening, or stops and answers.</summary>
    public void Toggle()
    {
        if (dictation.Running) Mute(); else Talk();
    }

    /// <summary>Starts listening (what's being said stops).</summary>
    public void Talk()
    {
        if (disposed || dictation.Running || State == DiState.Hearing) return;
        // (still being fetched: the widget says how far; one that failed starts again)
        if (SpeechModel.Fits && !SpeechModel.Ready)
        {
            if (SpeechModel.Percent != null) return;
            Caption = "";
            Set(DiState.Ready);
            GetModel();
            return;
        }
        Voice.Hush();
        try { dictation.Start(); }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"DI: listening: {ex.Message}");
            Fail(F("Can't listen: {0}", ex.Message));
            return;
        }
        Caption = "";
        Set(DiState.Listening);
    }

    /// <summary>Stops listening: what was said is asked.</summary>
    public async void Mute() => await FinishAsync(send: true);

    private async Task FinishAsync(bool send)
    {
        if (!dictation.Running || State == DiState.Hearing) return;
        Set(DiState.Hearing);
        string heard = "";
        try { heard = send ? await dictation.FinishAsync() : ""; }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"DI: dictation: {ex}");
            if (!disposed) Fail(F("Can't listen: {0}", ex.Message));
            return;
        }
        finally { if (!send) dictation.Dispose(); }
        if (disposed) return;
        if (heard.Trim().Length > 0) { Ask(heard.Trim()); return; }
        Caption = send ? dictation.Silent ? F("No sound from {0}", dictation.Device) : F("No words heard from {0}", dictation.Device) : T("Stopped listening: 2 minutes");
        // (one asked before this is still being worked on)
        if (busy) Set(DiState.Thinking); else Set(DiState.Ready);
    }

    // ---------------------------------------------------------------- asking

    /// <summary>Asks it (one asked while it's busy is read after the step it's on).</summary>
    public void Ask(string question)
    {
        asked = question;
        Caption = "“" + question + "”";
        if (!Ensure()) return;
        text.Clear();
        said = false;
        busy = true;
        var sent = new StringBuilder(question);
        // (what they're in says what "this ship" is; its name only)
        if (Shared.RunningPrograms.Foreground() is { } front && !front.Equals(Path.GetFileName(Environment.ProcessPath), StringComparison.OrdinalIgnoreCase))
            sent.Append("\n\n(The program in front: ").Append(front).Append(')');
        if (BoardEdits?.Invoke() is { Length: > 0 } edited) sent.Append("\n\n(The whiteboard now, as I changed it:)\n").Append(edited);
        // (Antigravity takes no instructions of its own: they go ahead of the first question)
        if (!told && info.Provider.Length > 0 && Provider?.IsAntigravity == true) sent.Insert(0, Prompt + "\n\nThe first question:\n");
        told = true;
        agent!.Send(sent.ToString());
        info.Started = true;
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
                a = ClaudeProcess.Start(exe, info, ui, false, ClaudeAccounts.FolderFor(settings, info.Account), Prompt,
                    // (only the web, none of your MCP servers and a light effort: a quick answer, and nothing on this PC in reach)
                    ["--tools", "WebSearch,WebFetch", "--allowedTools", "WebSearch,WebFetch", "--strict-mcp-config", "--disable-slash-commands", "--effort", "low"]);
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
        busy = false;
        Fail(why.Split('\n').LastOrDefault(l => l.Trim().Length > 0)?.Trim() ?? T("Claude Code stopped"));
    }

    // ---------------------------------------------------------------- the answer

    private static string? Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static JsonElement Obj(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

    private void OnMessage(JsonElement e)
    {
        try
        {
            switch (Str(e, "type"))
            {
                case "stream_event": Stream(Obj(e, "event")); break;
                // (a message that wasn't streamed: Claude Code's own, such as your plan's limit)
                case "assistant" when text.Length == 0 && Obj(Obj(e, "message"), "content") is { ValueKind: JsonValueKind.Array } blocks:
                    foreach (var b in blocks.EnumerateArray()) if (Str(b, "type") == "text") text.Append(Str(b, "text"));
                    break;
                case "control_request" when Str(Obj(e, "request"), "subtype") == "can_use_tool":
                    var r = Obj(e, "request");
                    agent?.Answer(Str(e, "request_id") ?? "", Str(r, "tool_name") is "WebSearch" or "WebFetch", Obj(r, "input").Clone(),
                        "DI can't do that here: answer from what you know, or ask in your reply.");
                    break;
                case "rate_limit_event" when info.Provider.Length == 0 && (ClaudeAccounts.Of(settings, info.Account) is not { } on || ClaudeAccounts.IsClaudeCodes(on)):
                    usage.FromRateLimit(Obj(e, "rate_limit_info"));
                    break;
                case "result": Result(e); break;
            }
        }
        catch (Exception ex) { Logging.ErrorLog.Write("DI message", ex); }
    }

    private void Stream(JsonElement ev)
    {
        switch (Str(ev, "type"))
        {
            case "message_start":
                text.Clear();
                // (a question asked just as the last answer ended is a turn of its own)
                if (!busy) { busy = true; said = false; }
                Working(DiState.Thinking);
                break;
            case "content_block_start" when Str(Obj(ev, "content_block"), "type") == "tool_use":
                Working(DiState.Searching);
                break;
            case "content_block_start" when Str(Obj(ev, "content_block"), "type") == "text":
                Working(DiState.Answering);
                break;
            case "content_block_delta" when Str(Obj(ev, "delta"), "type") == "text_delta":
                text.Append(Str(Obj(ev, "delta"), "text"));
                // (the sentence to say is whole once the board starts: said while the board's still being written)
                if (!said && text.ToString() is var so && so.IndexOf("<board>", StringComparison.OrdinalIgnoreCase) is > 0 and var at) Say(so[..at]);
                break;
        }
    }

    /// <summary>What it's doing, unless you're talking again already.</summary>
    private void Working(DiState s)
    {
        if (!busy || State is DiState.Listening or DiState.Hearing or DiState.Speaking) return;
        Set(s);
    }

    private void Result(JsonElement e)
    {
        if (!busy) return;
        busy = false;
        string answer = text.Length > 0 ? text.ToString() : Str(e, "result") ?? "";
        text.Clear();
        if (Obj(e, "is_error").ValueKind == JsonValueKind.True)
        {
            string why = Str(e, "result") is { Length: > 0 } r ? r : answer.Length > 0 ? answer : T("Something went wrong");
            Logging.Log.Here.Warn($"DI: {why}");
            if (State is not (DiState.Listening or DiState.Hearing)) Fail(why);
            return;
        }
        var (spoken, board) = Split(answer);
        if (board.Length > 0) Board?.Invoke(asked, board);
        if (!said) Say(spoken.Length > 0 ? spoken : board.Length > 0 ? T("It's on the whiteboard.") : "");
        if (State is not (DiState.Listening or DiState.Hearing or DiState.Speaking)) Set(DiState.Ready);
    }

    /// <summary>
    /// An answer's two parts. However it was written, what's said is short: past two sentences (or 220 characters) the
    /// whole of it goes on the board instead, and so does any list or table outside it.
    /// </summary>
    internal static (string Spoken, string Board) Split(string answer)
    {
        var m = Regex.Match(answer, @"<board>(.*?)(</board>|\z)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string board = m.Success ? m.Groups[1].Value.Trim() : "";
        string rest = (m.Success ? answer.Remove(m.Index, m.Length) : answer).Replace("</board>", "", StringComparison.OrdinalIgnoreCase).Trim();
        // (a list left outside the board isn't read out, only what's before it)
        var list = Regex.Match(rest, @"(?m)^\s*([-*|]|\d+[.)])\s");
        string brief = Brief(list.Success ? rest[..list.Index] : rest);
        bool cut = list.Success || brief.Length < Regex.Replace(Voice.Plain(rest), @"\s+", " ").Trim().Length;
        if (cut && rest.Length > 0) board = board.Length > 0 ? rest + "\n\n" + board : rest;
        return (brief, board);
    }

    /// <summary>The first sentence or two, as they're read out.</summary>
    private static string Brief(string rest)
    {
        string plain = Regex.Replace(Voice.Plain(rest), @"\s+", " ").Trim();
        if (plain.Length == 0) return "";
        var sentences = Regex.Split(plain, @"(?<=[.!?])\s+(?=[\p{Lu}\d“""'])");
        string brief = sentences[0];
        if (sentences.Length > 1 && brief.Length + sentences[1].Length < MostSpoken) brief += " " + sentences[1];
        return brief.Length <= MostSpoken ? brief : brief[..brief.LastIndexOf(' ', MostSpoken)] + "…";
    }

    private void Say(string words)
    {
        said = true;
        words = Brief(words);
        if (words.Length == 0) return;
        Caption = words;
        // (you're talking again: what's on the board is enough)
        if (State is DiState.Listening or DiState.Hearing) return;
        Shell.Speech.Say?.Invoke(words);
        saidAt = DateTime.UtcNow;
        Set(settings.VoiceMuted || settings.Voice == Voice.Off ? busy ? DiState.Answering : DiState.Ready : DiState.Speaking);
    }

    // ---------------------------------------------------------------- what shows

    private void Fail(string why)
    {
        Caption = why;
        Set(DiState.Error);
    }

    private void Set(DiState s)
    {
        // (the clock counts from your question, and from when it started listening)
        if (s is DiState.Listening or DiState.Hearing || State is DiState.Ready or DiState.Error) since = DateTime.UtcNow;
        State = s;
        if (s is DiState.Ready or DiState.Error) timer.Stop(); else timer.Start();
        if (!starting || s == DiState.Error) Changed?.Invoke();
    }

    private void Tick()
    {
        if (State == DiState.Listening && DateTime.UtcNow - since > LongestListen) { _ = FinishAsync(send: false); return; }
        // (said: once the voice has started and stopped, or never started)
        if (State == DiState.Speaking && !Voice.Talking && DateTime.UtcNow - saidAt > TimeSpan.FromSeconds(1.5)) { Set(busy ? DiState.Answering : DiState.Ready); return; }
        Changed?.Invoke();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        timer.Stop();
        SpeechModel.Changed -= ModelChanged;
        dictation.Dispose();
        if (State == DiState.Speaking) Voice.Hush();
        // (ending claude.exe can wait up to 1.5 s: not on the UI thread)
        if (agent is { } a) Task.Run(a.Dispose);
        agent = null;
    }
}
