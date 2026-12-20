using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>Settings → Music → Tracker: what splits songs (the CPU, or the GPU with its pack), and where songs are kept.</summary>
public sealed class TrackerSettingsView : UserControl
{
    private readonly TrackerSettings settings;
    private readonly Separator separator;
    private readonly TextBlock packText = Ui.Secondary("", wrap: true);
    private readonly ProgressBar packBar = Ui.Bar(6);
    private readonly StackPanel packButtons = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock songsText = Ui.Secondary();
    private CancellationTokenSource? downloading;

    public TrackerSettingsView(TrackerSettings settings, Separator separator)
    {
        this.settings = settings;
        this.separator = separator;

        var engine = Ui.Choice(new[] { (T("Auto"), "auto"), (T("CPU"), "cpu"), (T("NVIDIA GPU"), "gpu") }, settings.Engine, v => { settings.Engine = v; settings.Save(); }, 160);
        engine.ToolTip = T("Auto: the GPU when its pack is installed");
        var engineRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = T("Split on"), Width = 90, VerticalAlignment = VerticalAlignment.Center }, engine } };

        packBar.Margin = new Thickness(0, 8, 0, 0);
        packBar.Visibility = Visibility.Collapsed;
        var pack = new StackPanel { Margin = new Thickness(0, 14, 0, 0), Children = { new TextBlock { Text = T("NVIDIA GPU pack"), FontWeight = FontWeights.SemiBold }, packText, packBar, packButtons } };

        var badge = new CheckBox { Content = T("Title bar bubble while splitting"), IsChecked = settings.Badge, Margin = new Thickness(0, 14, 0, 0) };
        Ui.OnToggle(badge, on => { settings.Badge = on; settings.Save(); if (!on) Shell.TitleBadges.Set("Music", null); });

        var splitting = Ui.Card(new StackPanel { Children = { engineRow, pack, badge } }, T("Splitting"), new Thickness(0, 0, 0, 12));

        var open = Ui.Button(T("Open folder"), () => { Directory.CreateDirectory(MusicPaths.Songs); Ui.Open(MusicPaths.Songs); });
        var songs = Ui.Card(new StackPanel { Children = { songsText, new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Children = { open } } } }, T("Songs"));

        Content = Ui.Page(new StackPanel { Children = { splitting, songs } });
        IsVisibleChanged += (_, _) => { if (IsVisible) Show(); };
        Show();
    }

    private void Show()
    {
        bool installed = GpuPack.Installed;
        packButtons.Children.Clear();
        if (downloading != null)
        {
            packButtons.Children.Add(Ui.Button(T("Cancel"), () => downloading?.Cancel()));
        }
        else if (installed)
        {
            packText.Text = F("Installed ({0})", Sizes.Bytes(GpuPack.Bytes));
            packButtons.Children.Add(ConfirmButton.Make(T("Remove"), () => { GpuPack.Remove(); Show(); }));
        }
        else
        {
            packText.Text = GpuPack.HasNvidia ? T("About 8× faster on NVIDIA (GeForce 10 or newer) · 1.7 GB")
                : T("No NVIDIA graphics card");
            packButtons.Children.Add(Ui.Button(T("Download"), () => _ = GetPack(), accent: true));
        }
        long bytes = Directory.Exists(MusicPaths.Songs) ? new DirectoryInfo(MusicPaths.Songs).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;
        songsText.Text = F("{0} split, {1}", Song.All().Count, Sizes.Bytes(bytes));
    }

    private async Task GetPack()
    {
        if (downloading != null) return;
        downloading = new CancellationTokenSource();
        packBar.Visibility = Visibility.Visible;
        packBar.Value = 0;
        Show();
        packText.Text = T("Downloading…");
        try
        {
            await GpuPack.Get((d, t) => Dispatcher.BeginInvoke(() =>
            {
                packBar.Value = t > 0 ? 100.0 * d / t : 0;
                packText.Text = F("Downloading… {0} of {1}", Sizes.Bytes(d), Sizes.Bytes(t));
            }), downloading.Token);
        }
        catch (OperationCanceledException) { GpuPack.Remove(); }
        catch (Exception ex)
        {
            Logging.Log.Here.Error("Music → Tracker: GPU pack", ex);
            GpuPack.Remove();
            downloading = null;
            packBar.Visibility = Visibility.Collapsed;
            Show();
            packText.Text = F("Couldn't download it: {0}", ex.Message);
            return;
        }
        downloading = null;
        packBar.Visibility = Visibility.Collapsed;
        Show();
    }
}
