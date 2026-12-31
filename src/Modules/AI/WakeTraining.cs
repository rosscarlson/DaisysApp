using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace DaisysApp.Applets.AI;

/// <summary>
/// Teaches DI how you say its wake word (since 4.35.1o): said five times, each kept as what the two models hear in it (the one that listens
/// in its word pieces, the speech model in words), so a name that isn't said as it's written is known by its sound. A time that's like neither
/// the wake word nor another time doesn't count (a cough, someone else talking). The sound itself isn't kept. While it's open the speakers
/// and your microphone for other programs are muted, as while you talk to DI.
/// </summary>
internal sealed class WakeTraining
{
    private const int Times = 5;

    /// <summary>One time it was said: its sound, and what each model heard.</summary>
    internal sealed record Sample(byte[] Sound, string[] Pieces, string Words);

    private readonly AiSettings settings;
    private readonly string word;
    private readonly Window window;
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MinHeight = 38, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Ellipse[] dots = Enumerable.Range(0, Times).Select(_ => new Ellipse { Width = 16, Height = 16, StrokeThickness = 2, Margin = new Thickness(6, 0, 6, 0) }).ToArray();
    private readonly ProgressBar level = Ui.Bar(4);
    private readonly Button button = new() { MinWidth = 90, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
    private readonly CancellationTokenSource closed = new();
    private bool saved;

    public WakeTraining(AiSettings settings, FrameworkElement owner)
    {
        this.settings = settings;
        word = settings.Di.WakeWord;
        window = Ui.Dialog(T("Train the Wake Word"), owner, 400);
        window.ResizeMode = ResizeMode.NoResize;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 14) };
        foreach (var d in dots)
        {
            d.SetResourceReference(Shape.StrokeProperty, "AccentBrush");
            row.Children.Add(d);
        }
        level.Maximum = 1;
        level.Width = 200;
        button.Content = T("Cancel");
        status.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        window.Content = new StackPanel
        {
            Margin = new Thickness(22, 18, 22, 18),
            Children = { new TextBlock { Text = F("Say “{0}”", word), FontSize = 20, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }, row, level, status, button },
        };
        AutomationProperties.SetName(window, window.Title);
        window.Loaded += async (_, _) => await LearnAsync();
        window.Closed += (_, _) => closed.Cancel();
    }

    /// <summary>Opens it; true once it was learned (and saved).</summary>
    public bool Run()
    {
        window.ShowDialog();
        return saved;
    }

    private async Task LearnAsync()
    {
        Ear? ear = null;
        bool quiet = false;
        using var listener = new Listener();
        try
        {
            if (SpeechModel.Fits && !SpeechModel.Ready)
            {
                status.Text = T("Getting the speech model…");
                await SpeechModel.Get().WaitAsync(closed.Token);
            }
            // (all of it running first: what's said before that would be lost)
            status.Text = T("One moment…");
            if (SpeechModel.Fits) await SpeechModel.Recognize(new byte[Ear.BytesPerSecond]);
            await listener.Pieces(new byte[Ear.BytesPerSecond]);
            ear = await Task.Run(() => new Ear());
            if (closed.IsCancellationRequested) return;
            ear.Heard += listener.Sound;
            ear.Direct += Quiet.InputToo;
            Quiet.Begin(ear.IsDirect);
            quiet = true;
            status.Text = "";
            var good = new List<Sample>();
            var odd = new List<Sample>();
            for (int number = 1; good.Count < Times; number++)
            {
                Show(good.Count);
                ear.Keep(0.3);
                if (!await SaidAsync(listener, number, ear)) { ear.Take(); status.Text = T("Nothing heard"); continue; }
                level.Value = 0;
                byte[] sound = Trim(ear.Take().Sound);
                var sample = new Sample(sound, await listener.Pieces(sound), SpeechModel.Fits ? await SpeechModel.Recognize(sound) : "");
                if (closed.IsCancellationRequested) return;
                if (Fits(sample, word, good)) good.Add(sample);
                else if (odd.FirstOrDefault(o => Alike(o, sample)) is { } same) { odd.Remove(same); good.Add(same); good.Add(sample); }
                else { odd.Add(sample); status.Text = T("Once more"); Logging.Log.Here.Info($"Wake word: one time didn't count ({sound.Length / 32000.0:0.0} s)"); continue; }
                status.Text = "";
            }
            Show(Times);
            good = good.TakeLast(Times).ToList();
            var (pieces, heard) = Learned(word, good);
            var d = settings.Di;
            var (was, before) = (d.WakePieces, d.WakeHeard);
            (d.WakePieces, d.WakeHeard) = (pieces, heard);
            string keywords = WakeWord.Keywords(d, speaking: false);
            int found = 0;
            foreach (var s in good)
                if (await listener.Finds(keywords, s.Sound) && (!SpeechModel.Fits || WakeWord.After(s.Words, d) != null)) found++;
            if (closed.IsCancellationRequested) { (d.WakePieces, d.WakeHeard) = (was, before); return; }
            settings.Save();
            saved = true;
            Logging.Log.Here.Info($"Wake word learned: {pieces.Count} and {heard.Count} way(s) of hearing it, {found} of {good.Count} recognized");
            status.Text = F("Done: it hears {0} of {1}", found, good.Count);
            button.Content = T("Done");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Logging.Log.Here.Warn($"Learning the wake word: {ex.Message}");
            status.Text = F("Can't listen: {0}", ex.Message);
        }
        finally
        {
            level.Value = 0;
            ear?.Dispose();
            if (quiet) _ = Quiet.End();
        }
    }

    private void Show(int done)
    {
        for (int i = 0; i < Times; i++)
            if (i < done) dots[i].SetResourceReference(Shape.FillProperty, "AccentBrush"); else dots[i].Fill = null;
        AutomationProperties.SetName(status, F("{0} of {1}", done, Times));
    }

    /// <summary>Until something was said and has ended; false if nothing was for 15 seconds.</summary>
    private async Task<bool> SaidAsync(Listener listener, int number, Ear ear)
    {
        var ended = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Done(int n, bool said) { if (n == number) ended.TrySetResult(said); }
        string? failed = null;
        void Failed(string why) { failed = why; ended.TrySetResult(false); }
        listener.Done += Done;
        listener.Failed += Failed;
        try
        {
            listener.Listen(number, pause: 0.7, start: 15, skip: 0);
            while (!ended.Task.IsCompleted)
            {
                level.Value = ear.Level;
                if (ear.Stalled) throw new InvalidOperationException(T("The microphone went away"));
                await Task.Delay(50, closed.Token);
            }
            if (failed != null) throw new InvalidOperationException(failed);
            return await ended.Task;
        }
        finally
        {
            listener.Done -= Done;
            listener.Failed -= Failed;
        }
    }

    // ---------------------------------------------------------------- what's learned

    /// <summary>From half a second before the first loud part, and 4 seconds at most.</summary>
    internal static byte[] Trim(byte[] sound)
    {
        const int part = Ear.BytesPerSecond / 20;
        var loud = new List<double>();
        for (int at = 0; at + part <= sound.Length; at += part)
        {
            double sum = 0;
            for (int i = at; i < at + part; i += 2) { double v = BitConverter.ToInt16(sound, i); sum += v * v; }
            loud.Add(Math.Sqrt(sum));
        }
        if (loud.Count == 0) return sound;
        double most = loud.Max();
        int from = Math.Max(0, loud.FindIndex(v => v >= most * 0.1) - 10) * part;
        return sound[from..Math.Min(sound.Length, from + 4 * Ear.BytesPerSecond)];
    }

    private static IEnumerable<string> Ways(Sample s) => s.Pieces.Append(s.Words).Select(WakeWord.Fold).Where(f => f.Length > 0);
    private static bool Alike(Sample a, Sample b) => Ways(a).Any(x => x.Length >= 4 && Ways(b).Any(y => WakeWord.Like(x, y) >= 0.7));

    /// <summary>It sounds like the wake word as it's written, or as it was said before.</summary>
    internal static bool Fits(Sample s, string word, IEnumerable<Sample> good) => Ways(s).Any(w => WakeWord.Like(w, WakeWord.Fold(word)) >= 0.5) || good.Any(g => Alike(g, s));

    /// <summary>What to listen for, and what it may be written down as (none so short that other talk has it).</summary>
    internal static (List<string> Pieces, List<string> Heard) Learned(string word, IReadOnlyList<Sample> good)
    {
        string spelled = WakeWord.Spell(word);
        int least = Math.Max(4, spelled.Count(char.IsLetter) * 6 / 10), most = spelled.Count(char.IsLetter) * 2;
        bool Whole(string s) => s.Count(char.IsLetter) is int n && n >= least && n <= most;
        return (good.SelectMany(s => s.Pieces).Where(Whole).Distinct().ToList(),
            good.Select(s => WakeWord.Spell(s.Words)).Where(Whole).Distinct().ToList());
    }
}
