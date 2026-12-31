using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DaisysApp.Applets.AI;

/// <summary>
/// The words that wake DI (since 4.35.1o any you like, "Hey Daisy" to start with): written for the model that listens for them
/// (<see cref="Listener"/>) and found in what the speech model wrote down. Ordinary words work as they are; a name that isn't said as
/// it's written is learned from you saying it (<see cref="WakeTraining"/>): what each model hears in it (DiSettings.WakePieces, WakeHeard).
/// </summary>
internal static class WakeWord
{
    public const string Usual = "Hey Daisy";
    /// <summary>What the listener heard: the words, the name with "stop" after it, or only "stop" (while DI speaks).</summary>
    public const int Name = 0, NameStop = 1, Stop = 2;
    private static readonly string[] Kinds = { "NAME", "NAME_STOP", "STOP" };
    private const string StopPieces = " ▁ST O P";

    /// <summary>"Hey Daisy" in the model's word pieces, and what it can sound like to it (measured: keep).</summary>
    private static readonly string[] UsualPieces =
    {
        "▁HE Y ▁DA IS Y", "▁HA Y ▁DA IS Y", "▁HE Y ▁DA IS E Y", "▁HE Y ▁DA Z Y", "▁A ▁DA IS Y", "▁HE ▁DA IS Y", "▁HE Y ▁DA IS I E",
        "▁HE Y ▁DAY ▁ Z", "▁HE Y ▁DA IS E", "▁HE Y ▁DA Z E", "▁HE Y ▁DA IS IES",
    };

    private static readonly string[] Digits = { "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE" };
    private static readonly HashSet<string> Greetings = new() { "HEY", "HAY", "HI", "HELLO", "OK", "OKAY", "YO" };

    /// <summary>What was typed, as it's kept: null if it's too short to be told from other talk, or can't be said.</summary>
    public static string? Clean(string typed)
    {
        string s = Regex.Replace(Regex.Replace(typed, @"[^\p{L}\p{N}' -]", ""), @"\s+", " ").Trim(' ', '-', '\'');
        return s.Length <= 40 && Spell(s).Count(char.IsLetter) >= 4 ? s : null;
    }

    /// <summary>As the model knows words: A–Z and ', numbers said digit by digit.</summary>
    internal static string Spell(string text)
    {
        var b = new StringBuilder();
        foreach (char c in text.Replace('\u2019', '\'').Normalize(NormalizationForm.FormD))
            if (char.ToUpperInvariant(c) is >= 'A' and <= 'Z' or '\'') b.Append(char.ToUpperInvariant(c));
            else if (c is >= '0' and <= '9') b.Append(' ').Append(Digits[c - '0']).Append(' ');
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(' ');
        return Regex.Replace(b.ToString(), " +", " ").Trim();
    }

    internal static bool IsUsual(DiSettings d) => Spell(d.WakeWord) == Spell(Usual);

    /// <summary>The name in it: "Daisy" of "Hey Daisy", or all of it.</summary>
    internal static string NameOf(string phrase)
    {
        var words = Spell(phrase).Split(' ');
        return string.Join(' ', words.Length > 1 && Greetings.Contains(words[0]) ? words[1..] : words);
    }

    // ---------------------------------------------------------------- for the model that listens

    /// <summary>What to listen for, as the model takes it.</summary>
    /// <param name="speaking">DI is saying something: "stop" is listened for too.</param>
    public static string Keywords(DiSettings d, bool speaking)
    {
        bool usual = IsUsual(d), sure = d.Sensitivity == 0, greeted = NameOf(d.WakeWord) != Spell(d.WakeWord);
        var all = (usual ? sure ? UsualPieces[..1] : UsualPieces : new[] { Pieces(Spell(d.WakeWord)) }).Concat(d.WakePieces).Distinct().ToList();
        string Line(string pieces, int kind) => FormattableString.Invariant($"{pieces} :1.0 #{(sure && kind == Name ? 0.25 : 0.03)} @{Kinds[kind]}");
        // ("Daisy, stop" isn't to be taken for the start of a question)
        var lines = all.Where(p => !(speaking && usual && Regex.IsMatch(p, "^▁(A|HE) ▁"))).Select(p => Line(p, Name)).ToList();
        if (speaking)
        {
            var names = all.Select(p => greeted ? Regex.Match(p, "^▁.*? (▁.*)$").Groups[1].Value : p).Append(Pieces(NameOf(d.WakeWord)));
            lines.AddRange(names.Where(p => p.Count(char.IsLetter) >= 3).Distinct().Select(p => Line(p + StopPieces, NameStop)));
            lines.Add(Line(StopPieces.Trim(), Stop));
        }
        return string.Join("/", lines);
    }

    /// <summary>The kind of what the model found (its line's @); -1: none of these.</summary>
    public static int Kind(string found) => Array.IndexOf(Kinds, found);

    private static Dictionary<string, double>? scores;

    /// <summary>Words in the model's pieces: the likeliest way to cut them up (Listen/pieces.txt: each with its log probability).</summary>
    internal static string Pieces(string spelled)
    {
        scores ??= File.ReadLines(Path.Combine(ListenTask.Folder, "pieces.txt")).Select(l => l.Split(' '))
            .ToDictionary(p => p[0], p => double.Parse(p[1], CultureInfo.InvariantCulture));
        string s = "▁" + spelled.Replace(' ', '▁');
        var best = new (double Score, int From)[s.Length + 1];
        for (int end = 1; end <= s.Length; end++)
        {
            best[end] = (double.NegativeInfinity, end - 1);
            for (int from = Math.Max(0, end - 16); from < end; from++)
                if (scores.TryGetValue(s[from..end], out double p) && best[from].Score + p > best[end].Score) best[end] = (best[from].Score + p, from);
        }
        var pieces = new List<string>();
        for (int at = s.Length; at > 0; at = best[at].From) pieces.Insert(0, s[best[at].From..at]);
        return string.Join(' ', pieces);
    }

    // ---------------------------------------------------------------- in what the speech model wrote down

    /// <summary>What was said after it (what came before isn't for DI); null if it isn't in it.</summary>
    /// <param name="start">Only what begins with it.</param>
    public static string? After(string heard, DiSettings d, bool start = false)
    {
        if (IsUsual(d) && AfterUsual(heard, start) is { } found) return found;
        var words = Regex.Matches(heard, @"[\p{L}\p{N}'\u2019]+");
        string name = Fold(NameOf(d.WakeWord)), all = Fold(d.WakeWord);
        var learned = d.WakeHeard.Select(Fold).ToList();
        // (a name that had to be learned is written down differently each time)
        double more = IsUsual(d) || start ? 0 : 0.15;
        bool greeted = name != all;
        for (int i = 0; i < words.Count && (i == 0 || !start); i++)
        {
            var (most, last) = (0.0, 0);
            var said = new StringBuilder();
            for (int j = i; j < words.Count && j < i + 6; j++)
            {
                said.Append(words[j].Value).Append(' ');
                string f = Fold(said.ToString());
                // (the name alone only as the first thing said, or after any greeting; one without a greeting has to be closer; "Hey Daisy" has its own way)
                double like = learned.Select(l => Like(f, l) + more).Append(IsUsual(d) ? 0 : Like(f, all) - (greeted ? 0 : 0.15))
                    .Append(!IsUsual(d) && greeted && i == 0 ? Like(f, name) - 0.05 : 0)
                    .Append(!IsUsual(d) && greeted && j > i && Greetings.Contains(Spell(words[i].Value)) ? Like(Fold(heard[words[i + 1].Index..(words[j].Index + words[j].Length)]), name) - 0.05 : 0).Max();
                if (like > most) (most, last) = (like, j);
            }
            if (most >= 0.75) return Rest(heard, words[last].Index + words[last].Length);
        }
        return null;
    }

    private static string? AfterUsual(string heard, bool start)
    {
        const RegexOptions any = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var m = Regex.Match(heard, (start ? @"^\W*" : @"\b") + @"(?:hey|hay|hi|okay|ok|a|he)[\s,.!]+(?:dais(?:y|ey|ie|ies|e)|daz[ey]y?|days[iy]e?)\b", any);
        if (!m.Success) m = Regex.Match(heard, @"^\W*dais(?:y|ey|ie)\b", any);
        return m.Success ? Rest(heard, m.Index + m.Length) : null;
    }

    private static string Rest(string heard, int from)
    {
        string rest = Regex.Replace(heard[from..], @"^[\s,.!?;:\u2026-]+", "").Trim();
        return rest.Length > 0 ? char.ToUpper(rest[0]) + rest[1..] : "";
    }

    /// <summary>The name is among these words (DI is about to say them).</summary>
    public static bool Among(string words, DiSettings d)
    {
        string name = Fold(NameOf(d.WakeWord));
        int length = NameOf(d.WakeWord).Split(' ').Length;
        var said = words.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Enumerable.Range(0, said.Length).Any(i => Like(Fold(string.Join(' ', said.Skip(i).Take(length))), name) >= 0.75);
    }

    /// <summary>Letters that sound alike as one, so two spellings of a name are the same.</summary>
    internal static string Fold(string text)
    {
        string s = Spell(text).Replace(" ", "").Replace("'", "");
        s = s.Replace("PH", "F").Replace("TH", "T").Replace("CK", "K").Replace("QU", "KW").Replace("EE", "I").Replace("EY", "I").Replace("IE", "I");
        s = Regex.Replace(Regex.Replace(Regex.Replace(s, "^X", "S"), "C(?=[EIY])", "S"), "[EY]$", "I");
        s = s.Replace('C', 'K').Replace('Z', 'S').Replace('Y', 'I');
        return Regex.Replace(s, @"(.)\1+", "$1");
    }

    /// <summary>How alike two are: 1 the same, 0 nothing in common.</summary>
    internal static double Like(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int corner = row[0];
            row[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int up = row[j];
                row[j] = Math.Min(Math.Min(up, row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1));
                corner = up;
            }
        }
        return 1 - row[b.Length] / (double)Math.Max(a.Length, b.Length);
    }
}
