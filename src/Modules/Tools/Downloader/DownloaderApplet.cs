using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>
/// Downloader, a sub-tab of the Tools tab: YouTube videos, playlists and channels saved as files, in the best quality or
/// any version there is, or only the sound. Settings → Tools → Downloader: how many at once, details in the files, the
/// sign-in for private videos, and yt-dlp's version.
/// </summary>
public sealed class DownloaderApplet : IApplet
{
    private readonly DownloaderSettings settings = DownloaderSettings.Load();
    private readonly DownloadQueue queue;
    private readonly DownloaderView view;
    private readonly FrameworkElement settingsView;

    public DownloaderApplet()
    {
        queue = new DownloadQueue(settings, Dispatcher.CurrentDispatcher);
        view = new DownloaderView(settings, queue);
        settingsView = SettingsPage();
    }

    public FrameworkElement View => view;
    public FrameworkElement? SettingsView => settingsView;

    public void Start() { }

    public void SaveSettings() => settings.Save();

    public void Dispose()
    {
        view.Shutdown();
        queue.StopAll();
    }

    private FrameworkElement SettingsPage()
    {
        var s = settings;
        var downloads = new StackPanel { Children = { Ui.Header(T("Downloads")) } };
        downloads.Children.Add(Line(T("At once"), Ui.Choice(Enumerable.Range(1, 4).Select(n => (n.ToString(), n)), s.AtOnce, v => { s.AtOnce = v; s.Save(); }, 70)));
        var details = new CheckBox { Content = T("Cover and details in the file"), IsChecked = s.Details, Margin = new Thickness(0, 10, 0, 0), ToolTip = T("The thumbnail, title, channel, date, description and chapters") };
        Ui.OnToggle(details, v => { s.Details = v; s.Save(); });
        downloads.Children.Add(details);

        var signIn = new StackPanel { Children = { Ui.Header(T("Sign-in")) } };
        var file = new TextBox { Text = s.CookieFile, Width = 260, VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(file, T("Cookies file"));
        file.LostFocus += (_, _) => { s.CookieFile = file.Text.Trim().Trim('"'); s.Save(); };
        var browse = Ui.Spaced(Ui.Button(T("Browse…"), () =>
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = T("Cookies file"), Filter = "cookies.txt|*.txt|*.*|*.*" };
            if (d.ShowDialog() != true) return;
            file.Text = s.CookieFile = d.FileName;
            s.Save();
        }));
        var fileLine = Line(T("File"), new StackPanel { Orientation = Orientation.Horizontal, Children = { file, browse } });
        void ShowFile() => fileLine.Visibility = s.Cookies == CookieSource.File ? Visibility.Visible : Visibility.Collapsed;
        var source = Ui.Choice([(T("None"), CookieSource.None), ("Firefox", CookieSource.Firefox), (T("Cookies file"), CookieSource.File)], s.Cookies, v => { s.Cookies = v; s.Save(); ShowFile(); }, 130);
        source.ToolTip = T("For private and age-restricted videos: the YouTube sign-in in Firefox, or one exported to a cookies.txt (Chrome and Edge don't share theirs)");
        signIn.Children.Add(Line(T("From"), source));
        signIn.Children.Add(fileLine);
        ShowFile();

        var program = new StackPanel { Children = { Ui.Header("yt-dlp") } };
        var version = Ui.Secondary();
        version.VerticalAlignment = VerticalAlignment.Center;
        void ShowVersion() => version.Text = YtDlp.Version is { Length: > 0 } v ? v : T("Not downloaded yet");
        ShowVersion();
        Button check = null!;
        check = Ui.Spaced(Ui.Button(T("Update"), async () =>
        {
            check.IsEnabled = false;
            try
            {
                await YtDlp.Ready(t => version.Dispatcher.BeginInvoke(() => { if (!check.IsEnabled) version.Text = t; }), CancellationToken.None, look: true);
                ShowVersion();
            }
            catch (Exception ex) { version.Text = ex.Message; Logging.Log.Here.Error("Downloader: updating yt-dlp", ex); }
            finally { check.IsEnabled = true; }
        }, T("It's also looked for once a day, when it's used")));
        program.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Children = { version, check } });
        program.IsVisibleChanged += (_, _) => { if (program.IsVisible && check.IsEnabled) ShowVersion(); };

        var page = new WrapPanel();
        foreach (var p in new[] { downloads, signIn, program })
        {
            var card = Ui.Card(p, new Thickness(0, 0, 12, 12));
            card.VerticalAlignment = VerticalAlignment.Top;
            card.MinWidth = 260;
            page.Children.Add(card);
        }
        return page;
    }

    private static FrameworkElement Line(string label, FrameworkElement control)
    {
        var t = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, MinWidth = 70, Margin = new Thickness(0, 0, 10, 0) };
        return new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Children = { t, control } };
    }
}
