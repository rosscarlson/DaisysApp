using System.IO;
using System.Text.Json;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Splits one song at a time: fetches the model the first time, then runs <see cref="SeparateTask"/> in a second copy of
/// the app and follows its progress file. <see cref="Changed"/> (on the UI thread) whenever its state or progress moves.
/// </summary>
public sealed class Separator
{
    private readonly TrackerSettings settings;
    private CancellationTokenSource? cancel;
    private string? folder;

    public Separator(TrackerSettings settings) => this.settings = settings;

    public bool Busy { get; private set; }

    /// <summary>A song being split (not a shorter job: the sax, notes).</summary>
    public bool Splitting { get; private set; }
    /// <summary>What it's doing ("Downloading the model", "Splitting on the GPU"…) and how far (0–1, or null).</summary>
    public string Status { get; private set; } = "";
    public double? Fraction { get; private set; }
    public string? Title { get; private set; }

    public event Action? Changed;

    /// <summary>Whether the GPU would split now (from the setting and the pack).</summary>
    public bool UsesGpu => settings.Engine switch { "cpu" => false, _ => GpuPack.Installed };

    /// <summary>Splits <paramref name="path"/> (or opens it, if it's been split before): the song, or null.</summary>
    public async Task<Song?> Split(string path)
    {
        if (Busy) return null;
        string id = Song.IdFor(path);
        var existing = Song.Load(Path.Combine(MusicPaths.Songs, id));
        if (existing is { Complete: true }) return existing;

        Busy = Splitting = true;
        Title = Name(path);
        cancel = new CancellationTokenSource();
        var log = Logging.Log.Here;
        try
        {
            if (!Model.IsInstalled)
            {
                Set(T("Downloading the model"), 0);
                await Model.Get((d, t) => Set(T("Downloading the model"), t > 0 ? (double)d / t : null), cancel.Token);
            }
            var song = new Song { Id = id, Title = Title, Source = path, Added = DateTime.Now };
            folder = song.Folder;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            bool gpu = UsesGpu;
            string doing = gpu ? T("Splitting on the GPU") : T("Splitting on the CPU");
            Set(doing, null);
            log.Info($"Music → Tracker: splitting {Path.GetFileName(path)} on the {(gpu ? "GPU" : "CPU")}");
            var run = ModuleTasks.RunAsync<SeparateTask>(new[] { path, folder, Model.Path, gpu ? "cuda" : "cpu", MusicPaths.Gpu }, elevated: false);
            while (!run.IsCompleted)
            {
                await Task.WhenAny(run, Task.Delay(400));
                if (ReadProgress(folder) is { } p) Set(doing, p);
            }
            await run;
            var result = ReadResult(folder);
            if (cancel.IsCancellationRequested || result?.Note == "cancelled")
            {
                log.Info("Music → Tracker: split cancelled");
                Clean(folder);
                Set(T("Cancelled"), null);
                return null;
            }
            // (tried once: a song it fails on plays without a Sax lane)
            song.Sax = LeadSplit.Version;
            song.Save();
            if (result is not { Ok: true })
            {
                log.Warn("Music → Tracker: split failed: " + (result?.Note ?? "no result (exit " + run.Result + ")"));
                Clean(folder);
                Set(F("Couldn't split it: {0}", result?.Note ?? T("the splitter stopped")), null);
                return null;
            }
            song.Frames = result.Frames;
            song.Engine = result.Engine;
            song.SplitSeconds = result.Seconds;
            song.Save();
            await TakeSax(song);
            log.Info($"Music → Tracker: split {song.Title} ({song.Duration:0} s) on the {result.Engine.ToUpperInvariant()} in {result.Seconds:0.0} s"
                + (result.Note != null ? " (" + result.Note + ")" : ""));
            Set(result.Note != null && result.Engine == "cpu" && gpu ? T("Split on the CPU: the GPU couldn't be used") : "", null);
            return song;
        }
        catch (OperationCanceledException)
        {
            Set(T("Cancelled"), null);
            return null;
        }
        catch (Exception ex)
        {
            log.Error("Music → Tracker: split", ex);
            if (folder != null) Clean(folder);
            Set(F("Couldn't split it: {0}", ex.Message), null);
            return null;
        }
        finally
        {
            Busy = Splitting = false;
            Title = null;
            folder = null;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Takes the sax out of a song's Other (<see cref="LeadSplit"/>), for a song split before there was a Sax lane or by an
    /// older way: a few seconds, on one core at low priority. False if it couldn't (the song plays without a Sax lane).
    /// </summary>
    public async Task<bool> FindSax(Song song)
    {
        if (Busy) return false;
        Busy = true;
        Title = song.Title;
        cancel = new CancellationTokenSource();
        try { return await TakeSax(song); }
        finally
        {
            Busy = false;
            Title = null;
            Set("", null);
        }
    }

    /// <summary>
    /// What a stem plays, for its sheet music (<see cref="Transcriber"/>; the song's beats too, the first time): a few
    /// seconds a minute, on one core at low priority. False if it couldn't or was cancelled.
    /// </summary>
    public async Task<bool> Transcribe(Song song, string stem)
    {
        if (Busy) return false;
        var log = Logging.Log.Here;
        Busy = true;
        Title = song.Title;
        folder = song.Folder;
        cancel = new CancellationTokenSource();
        string doing = F("Writing out {0}", Stems.All.FirstOrDefault(s => s.Id == stem)?.Name ?? stem);
        string json = Path.Combine(song.Folder, "notes.json"), stop = Path.Combine(song.Folder, "cancel");
        try
        {
            try { File.Delete(json); File.Delete(stop); } catch { }
            Set(doing, 0);
            var run = ModuleTasks.RunAsync<SeparateTask>(new[] { "notes", song.Folder, stem }, elevated: false);
            while (!run.IsCompleted)
            {
                await Task.WhenAny(run, Task.Delay(300));
                if (ReadProgress(song.Folder) is { } p) Set(doing, p);
            }
            await run;
            SeparationResult? result = null;
            try { result = JsonSerializer.Deserialize<SeparationResult>(File.ReadAllText(json)); } catch { }
            if (result is not { Ok: true })
            {
                log.Warn("Music → Tracker: couldn't write out " + stem + " of " + song.Title + ": " + (result?.Note ?? "no result (exit " + run.Result + ")"));
                Set(result?.Note == "cancelled" ? "" : F("Couldn't write it out: {0}", result?.Note ?? "exit " + run.Result), null);
                return false;
            }
            log.Info($"Music → Tracker: wrote out {stem} of {song.Title} in {result.Seconds:0.0} s");
            Set("", null);
            return true;
        }
        catch (Exception ex)
        {
            log.Error("Music → Tracker: writing out " + stem + " of " + song.Title, ex);
            Set(F("Couldn't write it out: {0}", ex.Message), null);
            return false;
        }
        finally
        {
            try { File.Delete(stop); } catch { }
            Busy = false;
            Title = null;
            folder = null;
            Changed?.Invoke();
        }
    }

    private async Task<bool> TakeSax(Song song)
    {
        var log = Logging.Log.Here;
        string doing = T("Finding the sax");
        Set(doing, 0);
        string folder = song.Folder, json = Path.Combine(folder, "sax.json");
        try
        {
            try { File.Delete(json); } catch { }
            var run = ModuleTasks.RunAsync<SeparateTask>(new[] { "sax", folder }, elevated: false);
            while (!run.IsCompleted)
            {
                await Task.WhenAny(run, Task.Delay(400));
                if (ReadProgress(folder) is { } p) Set(doing, p);
            }
            await run;
            SeparationResult? result = null;
            try { result = JsonSerializer.Deserialize<SeparationResult>(File.ReadAllText(json)); } catch { }
            // (tried once: a song it fails on plays without a Sax lane)
            song.Sax = LeadSplit.Version;
            song.Save();
            if (result is not { Ok: true })
            {
                log.Warn("Music → Tracker: couldn't find the sax in " + song.Title + ": " + (result?.Note ?? "no result (exit " + run.Result + ")"));
                return false;
            }
            log.Info($"Music → Tracker: sax taken out of {song.Title} in {result.Seconds:0.0} s ({result.Note})");
            return true;
        }
        catch (Exception ex)
        {
            log.Error("Music → Tracker: finding the sax in " + song.Title, ex);
            return false;
        }
    }

    /// <summary>A song's name: "Artist - Title" from its tags (Windows' own reading of them), else its file's name without a track number.</summary>
    public static string Name(string path)
    {
        try
        {
            var type = Type.GetTypeFromProgID("Shell.Application");
            if (type != null)
            {
                dynamic shell = Activator.CreateInstance(type)!;
                dynamic? item = shell.NameSpace(Path.GetDirectoryName(path))?.ParseName(Path.GetFileName(path));
                if (item != null)
                {
                    string title = (item.ExtendedProperty("System.Title") as string ?? "").Trim();
                    object? artists = item.ExtendedProperty("System.Music.Artist");
                    string artist = (artists is object[] { Length: > 0 } a ? a[0] as string : artists as string ?? "")?.Trim() ?? "";
                    if (title.Length > 0) return artist.Length > 0 ? $"{artist} - {title}" : title;
                }
            }
        }
        catch { }
        string name = Path.GetFileNameWithoutExtension(path);
        var m = System.Text.RegularExpressions.Regex.Match(name, @"^\d{1,3}[\s.\-_]+(.+)$");
        return m.Success ? m.Groups[1].Value : name;
    }

    public void Cancel()
    {
        cancel?.Cancel();
        if (folder != null) try { File.WriteAllText(Path.Combine(folder, "cancel"), ""); } catch { }
    }

    private void Set(string status, double? fraction)
    {
        Status = status;
        Fraction = fraction;
        Changed?.Invoke();
    }

    private static double? ReadProgress(string folder)
    {
        try
        {
            var parts = File.ReadAllText(Path.Combine(folder, "progress.txt")).Split(' ');
            return parts.Length == 2 && int.TryParse(parts[0], out int d) && int.TryParse(parts[1], out int t) && t > 0 ? (double)d / t : null;
        }
        catch { return null; }
    }

    private static SeparationResult? ReadResult(string folder)
    {
        try { return JsonSerializer.Deserialize<SeparationResult>(File.ReadAllText(Path.Combine(folder, "result.json"))); }
        catch { return null; }
    }

    private static void Clean(string folder)
    {
        for (int i = 0; i < 5; i++)
        {
            try { if (Directory.Exists(folder)) Directory.Delete(folder, true); return; }
            catch { Thread.Sleep(300); }
        }
    }
}
