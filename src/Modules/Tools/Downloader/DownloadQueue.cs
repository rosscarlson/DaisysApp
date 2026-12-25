using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using DaisysApp.Logging;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>
/// The downloads, so many at once: each in a folder of its own beside where it goes (.downloading-…), then moved into
/// place under the video's title, never over another file. Used on the UI thread.
/// </summary>
internal sealed class DownloadQueue(DownloaderSettings settings, Dispatcher ui)
{
    private sealed record Job(MediaItem Item, Pick Pick, string Folder, string Name, bool Again);

    private readonly List<Job> waiting = [];
    private readonly List<Job> working = [];
    private readonly HashSet<string> cleaned = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>One started, ended, or was stopped.</summary>
    public event Action? Changed;

    public bool Any => waiting.Count + working.Count > 0;

    /// <summary><paramref name="again"/>: also when it was downloaded before.</summary>
    public void Add(MediaItem item, bool again = false)
    {
        if (item.Active) return;
        var s = settings;
        string folder = s.ListFolder && item.List.Length > 0 ? Path.Combine(s.Folder, SafeName(item.List)) : s.Folder;
        folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)); // (as a file's own folder is written, to tell it's there already)
        string name = s.Numbered && item.Number > 0 ? item.Number.ToString("D" + item.Digits) + " - " : "";
        item.State = MediaState.Waiting;
        item.Status = T("Waiting");
        item.Progress = 0;
        item.Cancel = new CancellationTokenSource();
        waiting.Add(new Job(item, new Pick(item.Version, s.AudioOnly, s.MaxHeight, s.Mp4, item.Version != null && !s.AudioOnly ? "best" : s.AudioType), folder, name, again));
        Pump();
    }

    public void Stop(MediaItem item)
    {
        if (waiting.FirstOrDefault(j => j.Item == item) is { } j)
        {
            waiting.Remove(j);
            Ended(item, MediaState.Idle, T("Stopped"));
        }
        else item.Cancel?.Cancel();
        Changed?.Invoke();
    }

    public void StopAll()
    {
        foreach (var j in waiting.Concat(working).ToList()) Stop(j.Item);
    }

    private static void Ended(MediaItem item, MediaState state, string status)
    {
        item.State = state;
        item.Status = status;
        item.Progress = 0;
    }

    private void Pump()
    {
        while (waiting.Count > 0 && working.Count < Math.Clamp(settings.AtOnce, 1, 4))
        {
            var j = waiting[0];
            waiting.RemoveAt(0);
            working.Add(j);
            _ = Work(j);
        }
        Changed?.Invoke();
    }

    private async Task Work(Job j)
    {
        var item = j.Item;
        string key = item.Id + "/" + j.Pick.Key;
        string? work = null;
        try
        {
            if (!j.Again && settings.Done.FirstOrDefault(d => d.Key == key && Path.GetDirectoryName(d.Path)!.Equals(j.Folder, StringComparison.OrdinalIgnoreCase) && File.Exists(d.Path)) is { } had)
            {
                item.File = had.Path;
                item.Ticked = false;
                Ended(item, MediaState.Done, T("Already downloaded"));
                return;
            }
            item.State = MediaState.Working;
            item.Status = T("Starting…");
            var cancel = item.Cancel!.Token;
            await YtDlp.Ready(t => ui.BeginInvoke(() => { if (item.Busy) item.Status = t; }), cancel);
            work = await Task.Run(() => WorkFolder(settings.Folder), cancel);
            var reader = new Reader(item, ui);
            string[] fixedArgs =
            [
                "--no-playlist", "--newline", "--progress", "--retries", "10", "-o", Path.Combine(work.Replace("%", "%%"), "%(id)s.%(ext)s"),
                "--progress-template", "download:@P|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|%(info.format_id)s",
                "--progress-template", "postprocess:@Q",
                "--print", "before_dl:@F|%(.{title,format_id,width,height,fps,vcodec,acodec,filesize,filesize_approx,requested_formats})j",
                "--print", "after_move:@D|%(filepath)s",
            ];
            await YtDlp.Run(settings, [.. fixedArgs, .. j.Pick.Args(settings.Details)], item.Url, reader.Line, cancel);
            if (reader.File is not { } made || !File.Exists(made)) throw new FileNotFoundException(T("yt-dlp said it was done, but there's no file"));
            string title = reader.Title.Length > 0 ? reader.Title : item.Title;
            string path = await Task.Run(() => Place(made, j.Folder, SafeName(j.Name + title)));
            long size = new FileInfo(path).Length;
            settings.Done.RemoveAll(d => d.Path.Equals(path, StringComparison.OrdinalIgnoreCase) || d.Key == key && !File.Exists(d.Path));
            settings.Done.Add(new() { Key = key, Path = path });
            if (settings.Done.Count > 10000) settings.Done.RemoveRange(0, settings.Done.Count - 10000);
            settings.Save();
            item.File = path;
            item.Ticked = false; // (ticked again, it's for another version)
            Ended(item, MediaState.Done, string.Join(" · ", new[] { reader.What, Path.GetExtension(path).TrimStart('.').ToUpperInvariant(), Sizes.Bytes(size) }.Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)));
            Log.Here.Info($"Downloader: {item.Url} → {path} ({item.Status})");
        }
        catch (OperationCanceledException) { Ended(item, MediaState.Idle, T("Stopped")); }
        catch (Exception ex)
        {
            Ended(item, MediaState.Failed, ex.Message);
            Log.Here.Error($"Downloader: {item.Url}", ex);
        }
        finally
        {
            if (work != null) await Task.Run(() => Remove(work));
            working.Remove(j);
            Pump();
        }
    }

    /// <summary>A new folder for one download, on the drive it's going to. The first in a run of the app takes away what a
    /// run that ended in the middle left behind.</summary>
    private string WorkFolder(string folder)
    {
        string root = Path.Combine(folder, ".downloading-" + AppPaths.ShortName);
        lock (cleaned)
            if (cleaned.Add(root) && Directory.Exists(root)) Remove(root);
        Directory.CreateDirectory(root).Attributes |= FileAttributes.Hidden;
        return Directory.CreateDirectory(Path.Combine(root, Guid.NewGuid().ToString("N")[..8])).FullName;
    }

    private static void Remove(string work)
    {
        // (a stopped yt-dlp's files can be held a moment longer)
        for (int i = 0; i < 10; i++)
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, true); break; }
            catch { Thread.Sleep(300); }
        }
        // (the folder they're all in, once it's empty)
        try { if (Path.GetDirectoryName(work) is { } root && Path.GetFileName(root).StartsWith(".downloading-")) Directory.Delete(root); } catch { }
    }

    private static readonly object placing = new();

    /// <summary>Moves the file into the folder under the name; one already there keeps its name and this one gets a (2).</summary>
    private static string Place(string made, string folder, string name)
    {
        lock (placing)
        {
            Directory.CreateDirectory(folder);
            string ext = Path.GetExtension(made), path = Path.Combine(folder, name + ext);
            for (int n = 2; File.Exists(path); n++) path = Path.Combine(folder, $"{name} ({n}){ext}");
            File.Move(made, path);
            return path;
        }
    }

    /// <summary>A title as a file's or folder's name.</summary>
    internal static string SafeName(string title)
    {
        var b = new System.Text.StringBuilder();
        foreach (char c in title)
            b.Append(c switch { ':' => " -", '"' => "'", '/' or '\\' or '|' => "-", '<' => "(", '>' => ")", '?' or '*' => "", < ' ' => " ", _ => c.ToString() });
        string s = System.Text.RegularExpressions.Regex.Replace(b.ToString(), @"\s+", " ").Trim();
        if (s.Length > 120) s = s[..(char.IsHighSurrogate(s[119]) ? 119 : 120)];
        s = s.Trim(' ', '.');
        if (s.Length == 0) s = "_";
        return System.Text.RegularExpressions.Regex.IsMatch(s, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? "_" + s : s;
    }

    /// <summary>What yt-dlp prints as it goes, put on the item: the picture's and the sound's parts as one progress.</summary>
    private sealed class Reader(MediaItem item, Dispatcher ui)
    {
        private readonly Dictionary<string, double> got = new();
        private readonly Dictionary<string, double> sizes = new();
        private long last;

        public string? File { get; private set; }
        public string Title { get; private set; } = "";
        public string What { get; private set; } = "";

        public void Line(string line)
        {
            if (line.StartsWith("@P|")) Progress(line.Split('|'));
            else if (line.StartsWith("@Q")) { if (last > 0) Show(T("Finishing…"), 1); } // (the cover is made ready before the download)
            else if (line.StartsWith("@D|")) File = line[3..];
            else if (line.StartsWith("@F|"))
            {
                using var doc = JsonDocument.Parse(line[3..]);
                var r = doc.RootElement;
                Title = Json.Text(r, "title");
                var parts = r.TryGetProperty("requested_formats", out var p) && p.ValueKind == JsonValueKind.Array ? p.EnumerateArray().ToList() : [r];
                foreach (var f in parts)
                    sizes[Json.Text(f, "format_id")] = Json.Number(f, "filesize") is > 0 and var n ? n : Json.Number(f, "filesize_approx");
                using var formats = JsonDocument.Parse($"{{\"formats\":[{string.Join(",", parts.Select(f => f.GetRawText()))}]}}");
                What = MediaVersion.Read(formats.RootElement).FirstOrDefault() is { } v ? v.HasVideo ? $"{v.Name} {v.VideoCodec}" : v.AudioCodec : "";
            }
        }

        private void Progress(string[] p)
        {
            if (p.Length < 7) return;
            double done = Num(p[1]), total = Num(p[2]) is > 0 and var t ? t : Num(p[3]), speed = Num(p[4]);
            got[p[6]] = done;
            if (total > 0) sizes[p[6]] = total;
            long now = Environment.TickCount64;
            if (now - last < 150) return;
            last = now;
            double all = sizes.Values.Sum(), have = got.Values.Sum();
            string text = all > 0 ? F("{0} of {1}", Sizes.Percent(have / all), Sizes.Bytes((long)all)) : Sizes.Bytes((long)have);
            if (speed > 0) text += " · " + Sizes.Speed(speed);
            if (speed > 0 && all > have) text += " · " + F("{0} left", Sizes.Duration(TimeSpan.FromSeconds(Math.Min((all - have) / speed, 359999))));
            Show(text, all > 0 ? Math.Min(1, have / all) : 0);
        }

        private void Show(string text, double progress) => ui.BeginInvoke(() =>
        {
            if (!item.Busy) return;
            item.Status = text;
            item.Progress = progress;
        });

        private static double Num(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }
}
