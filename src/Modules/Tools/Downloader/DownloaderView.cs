using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using DaisysApp.Logging;

namespace DaisysApp.Applets.Tools.Downloader;

/// <summary>
/// Downloader (Tools tab): a YouTube address along the top (pasting one looks it up), what to take and where it goes under
/// it, the videos found with their progress, and at the right every version there is of the one picked.
/// </summary>
internal sealed class DownloaderView : DockPanel
{
    private readonly DownloaderSettings settings;
    private readonly DownloadQueue queue;
    private readonly TextBox address = new() { VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Button get, start, stop;
    private readonly TextBlock message = Ui.Secondary(wrap: true);
    private readonly TextBlock folder = Ui.Secondary();
    private readonly TextBlock title = Ui.Header("");
    private readonly CheckBox all = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed };
    private readonly DataGrid list = Ui.Table();
    private readonly ListBox versions = new() { BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock versionsNote = Ui.Secondary(wrap: true);
    private readonly ComboBox quality, video, audio;
    private readonly List<MediaItem> items = [];
    private CancellationTokenSource? looking;
    private CancellationTokenSource? lookingVersions;
    private bool drawing;

    public DownloaderView(DownloaderSettings settings, DownloadQueue queue)
    {
        this.settings = settings;
        this.queue = queue;
        queue.Changed += Refresh;

        // ---- the address
        get = Ui.IconButton("\uE721", T("Find"), T("Look up the address"), () => _ = Find(), accent: true);
        AutomationProperties.SetName(address, T("YouTube address"));
        address.ToolTip = T("A YouTube video, playlist or channel");
        address.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _ = Find(); } };
        DataObject.AddPastingHandler(address, (_, e) =>
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is string t && Lookup.Address(t) != null)
                Dispatcher.BeginInvoke(() => { address.Text = t.Trim(); _ = Find(); });
        });
        var top = new DockPanel();
        SetDock(get, Dock.Right);
        get.Margin = new Thickness(8, 0, 0, 0);
        top.Children.Add(get);
        top.Children.Add(address);

        // ---- what to take
        var picture = Ui.Chip(T("Video"), !settings.AudioOnly);
        var sound = Ui.Chip(T("Audio only"), settings.AudioOnly);
        quality = Ui.Choice(new[] { 0, 4320, 2160, 1440, 1080, 720, 480, 360 }.Select(h => (h switch { 0 => T("Best quality"), 4320 => "4320p (8K)", 2160 => "2160p (4K)", _ => h + "p" }, h)),
            settings.MaxHeight, v => { settings.MaxHeight = v; Saved(); }, 130);
        quality.ToolTip = T("The best up to this");
        video = Ui.Choice([(T("Any codec"), false), ("MP4 (H.264)", true)], settings.Mp4, v => { settings.Mp4 = v; Saved(); }, 130);
        video.ToolTip = T("Any codec: the best picture (MP4 or MKV). H.264: plays everywhere, up to 1080p");
        audio = Ui.Choice([(T("Original"), "best"), ("M4A", "m4a"), ("MP3", "mp3"), ("WAV", "wav")], settings.AudioType, v => { settings.AudioType = v; Saved(); }, 110);
        audio.ToolTip = T("Original: as YouTube has it, not converted");
        AutomationProperties.SetName(quality, T("Quality"));
        AutomationProperties.SetName(video, T("Video type"));
        AutomationProperties.SetName(audio, T("Audio type"));
        foreach (var c in new[] { quality, video, audio }) c.Margin = new Thickness(2, 0, 6, 0);
        void Kind(bool sounds)
        {
            settings.AudioOnly = sounds;
            picture.IsChecked = !sounds;
            sound.IsChecked = sounds;
            ShowKind();
            Saved();
        }
        picture.Click += (_, _) => Kind(false);
        sound.Click += (_, _) => Kind(true);

        var numbered = new CheckBox { Content = T("Number files"), IsChecked = settings.Numbered, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), ToolTip = T("01 - Title, in the playlist's order") };
        Ui.OnToggle(numbered, v => { settings.Numbered = v; Saved(); });
        var own = new CheckBox { Content = T("Playlist folder"), IsChecked = settings.ListFolder, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), ToolTip = T("A playlist's files in a folder of its name") };
        Ui.OnToggle(own, v => { settings.ListFolder = v; Saved(); });

        folder.VerticalAlignment = VerticalAlignment.Center;
        folder.TextTrimming = TextTrimming.CharacterEllipsis;
        folder.MaxWidth = 420;
        folder.Margin = new Thickness(16, 0, 0, 0);
        ShowFolder();
        var change = Ui.Spaced(Ui.Button(T("Change…"), ChangeFolder));
        var open = Ui.Spaced(Ui.IconButton("\uE838", "", T("Open the folder"), () =>
        {
            try { Directory.CreateDirectory(settings.Folder); Ui.Open(settings.Folder); } catch (Exception ex) { Say(ex.Message, true); }
        }));
        var options = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var e in new FrameworkElement[] { picture, sound, quality, video, audio, own, numbered, folder, change, open }) options.Children.Add(e);
        message.Margin = new Thickness(0, 8, 0, 0);
        message.Visibility = Visibility.Collapsed;
        var card = Ui.Card(new StackPanel { Children = { top, options, message } }, new Thickness(0, 0, 0, 12));
        SetDock(card, Dock.Top);
        Children.Add(card);

        // ---- the versions of the one picked
        versions.ItemContainerStyle = Ui.ListRow;
        versions.SetResourceReference(BackgroundProperty, "CardBrush");
        ScrollViewer.SetHorizontalScrollBarVisibility(versions, ScrollBarVisibility.Disabled);
        versions.SelectionChanged += (_, _) =>
        {
            if (drawing || Picked is not { } item || versions.SelectedItem is not ListBoxItem row) return;
            item.Version = row.Tag as MediaVersion;
        };
        AutomationProperties.SetName(versions, T("Versions"));
        var head = Ui.Header(T("Versions"));
        head.Margin = new Thickness(0, 0, 0, 8);
        SetDock(head, Dock.Top);
        SetDock(versionsNote, Dock.Top);
        var side = Ui.Card(new DockPanel { Children = { head, versionsNote, versions } });
        side.Width = 380;
        side.Margin = new Thickness(12, 0, 0, 0);
        SetDock(side, Dock.Right);
        Children.Add(side);

        // ---- the list
        start = Ui.IconButton("\uE896", T("Download"), T("Download the ticked ones"), Start, accent: true);
        stop = Ui.IconButton("\uE71A", T("Stop"), T("Stop every download"), queue.StopAll);
        AutomationProperties.SetName(all, T("All"));
        all.ToolTip = T("All");
        all.Click += (_, _) =>
        {
            bool on = all.IsChecked == true;
            foreach (var i in items) if (!i.Active) i.Ticked = on;
            Refresh();
        };
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        var name = new DockPanel { Children = { all, title } };
        title.VerticalAlignment = VerticalAlignment.Center;
        title.Margin = new Thickness(0);
        var row1 = Ui.HeaderRow(name, stop, start);
        SetDock(row1, Dock.Top);
        MakeColumns();
        list.SelectionChanged += (_, _) => _ = ShowVersions();
        list.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject d && ItemsControl.ContainerFromElement(list, d) is DataGridRow { Item: MediaItem { File: { } f } } && File.Exists(f)) Ui.Open(f);
        };
        list.ContextMenuOpening += (_, e) => { if (Menu() is { } m) list.ContextMenu = m; else e.Handled = true; };
        list.ContextMenu = new ContextMenu();
        Children.Add(Ui.Card(new DockPanel { Children = { row1, list } }));

        ShowKind();
        Refresh();
        _ = ShowVersions();
    }

    private MediaItem? Picked => list.SelectedItem as MediaItem;

    private void Saved() => settings.Save();

    private void ShowKind()
    {
        quality.Visibility = video.Visibility = settings.AudioOnly ? Visibility.Collapsed : Visibility.Visible;
        audio.Visibility = settings.AudioOnly ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowFolder()
    {
        folder.Text = settings.Folder;
        folder.ToolTip = settings.Folder;
    }

    private void ChangeFolder()
    {
        var d = new Microsoft.Win32.OpenFolderDialog { Title = T("Save downloads to"), InitialDirectory = Directory.Exists(settings.Folder) ? settings.Folder : "" };
        if (d.ShowDialog(Window.GetWindow(this)) != true) return;
        settings.Folder = d.FolderName;
        Saved();
        ShowFolder();
    }

    private void Say(string text, bool error = false)
    {
        message.Text = text;
        message.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        message.SetResourceReference(TextBlock.ForegroundProperty, error ? "ErrorTextBrush" : "TextSecondaryBrush");
    }

    // ---------------------------------------------------------------- finding

    private async Task Find()
    {
        looking?.Cancel();
        if (address.Text.Trim().Length == 0) return;
        if (Lookup.Address(address.Text) is not { } where) { Say(T("That isn't a YouTube address"), true); return; }
        var mine = looking = new CancellationTokenSource();
        get.IsEnabled = false;
        Say(T("Looking…"));
        try
        {
            await YtDlp.Ready(t => Dispatcher.BeginInvoke(() => { if (looking == mine && !get.IsEnabled) Say(t); }), mine.Token);
            Say(T("Looking…"));
            var found = await Lookup.Get(settings, where.Url, mine.Token);
            if (looking != mine) return;
            // (one of a playlist's: the list, with only that one ticked)
            var one = where.Only != null ? found.Items.FirstOrDefault(i => i.Id == where.Only) : null;
            if (one != null) foreach (var i in found.Items) i.Ticked = i == one;
            var busy = items.Where(i => i.Active).ToList();
            foreach (var i in items) i.PropertyChanged -= ItemChanged;
            items.Clear();
            items.AddRange(found.Items);
            items.AddRange(busy);
            foreach (var i in items) i.PropertyChanged += ItemChanged;
            list.ItemsSource = null;
            list.ItemsSource = items;
            title.Text = found.IsList ? $"{found.Title} ({Sizes.Count(found.Items.Count)})" : found.Title;
            title.ToolTip = title.Text;
            list.SelectedItem = one ?? found.Items.FirstOrDefault();
            if (list.SelectedItem != null) list.ScrollIntoView(list.SelectedItem);
            Say(found.Items.Count == 0 ? T("Nothing found there") : "");
            Log.Here.Info($"Downloader: {where.Url}: {found.Title}, {found.Items.Count} found");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (looking == mine) Say(ex.Message, true);
            Log.Here.Error($"Downloader: {where.Url}", ex);
        }
        finally
        {
            if (looking == mine) { get.IsEnabled = true; Refresh(); }
        }
    }

    // ---------------------------------------------------------------- the versions

    private async Task ShowVersions()
    {
        lookingVersions?.Cancel();
        var mine = lookingVersions = new CancellationTokenSource();
        var item = Picked;
        FillVersions(item);
        if (item == null || item.Versions != null) return;
        versionsNote.Text = T("Looking…");
        versionsNote.Visibility = Visibility.Visible;
        try
        {
            await Task.Delay(400, mine.Token); // (arrowing through the list asks only for where it stops)
            await YtDlp.Ready(_ => { }, mine.Token);
            item.Versions = await Lookup.Versions(settings, item, mine.Token);
            if (Picked == item) FillVersions(item);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (Picked == item) versionsNote.Text = ex.Message; }
    }

    private void FillVersions(MediaItem? item)
    {
        drawing = true;
        versions.Items.Clear();
        versionsNote.Text = item == null ? T("Pick a video to see its versions") : "";
        versionsNote.Visibility = item == null ? Visibility.Visible : Visibility.Collapsed;
        if (item != null)
        {
            versions.Items.Add(VersionRow(null));
            foreach (var v in item.Versions ?? []) versions.Items.Add(VersionRow(v));
            versions.SelectedItem = versions.Items.Cast<ListBoxItem>().FirstOrDefault(r => Equals(r.Tag, item.Version));
        }
        drawing = false;
    }

    private static ListBoxItem VersionRow(MediaVersion? v)
    {
        var g = new Grid();
        foreach (double w in new[] { 82.0, 92, 0, 72 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w > 0 ? new GridLength(w) : new GridLength(1, GridUnitType.Star) });
        void Cell(int column, string text, bool main, bool right = false)
        {
            var t = main ? new TextBlock { Text = text } : Ui.Secondary(text);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            if (right) t.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(t, column);
            g.Children.Add(t);
        }
        if (v == null)
        {
            var auto = new TextBlock { Text = T("Auto") };
            Grid.SetColumnSpan(auto, 4);
            g.Children.Add(auto);
        }
        else
        {
            Cell(0, v.Name, true);
            Cell(1, v.Codec, false);
            Cell(2, v.Rate, false, true);
            Cell(3, v.Size, false, true);
        }
        var row = new ListBoxItem { Content = g, Tag = v, Padding = new Thickness(8, 4, 8, 4), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        row.ToolTip = v == null ? T("The best that fits the options above") : v.HasVideo ? $"{v.Width} × {v.Height} · {v.Ext} · {v.Id}" : $"{v.Ext} · {v.Id}";
        AutomationProperties.SetName(row, v?.Short ?? T("Auto"));
        return row;
    }

    // ---------------------------------------------------------------- the list

    private void MakeColumns()
    {
        list.SelectionUnit = DataGridSelectionUnit.FullRow;
        list.Columns.Add(new DataGridTemplateColumn { Width = 34, CellTemplate = Template("""
            <CheckBox IsChecked="{Binding Ticked, UpdateSourceTrigger=PropertyChanged}" AutomationProperties.Name="{Binding Title}" VerticalAlignment="Center" HorizontalAlignment="Center"/>
            """) });
        list.Columns.Add(Ui.Column("#", nameof(MediaItem.NumberText), 44, nameof(MediaItem.Number), right: true));
        list.Columns.Add(Trimmed(Ui.Column(T("Title"), nameof(MediaItem.Title), -3)));
        list.Columns.Add(Trimmed(Ui.Column(T("Channel"), nameof(MediaItem.Channel), -1)));
        list.Columns.Add(Ui.Column(T("Length"), nameof(MediaItem.Length), 70, nameof(MediaItem.Seconds), right: true));
        list.Columns.Add(Ui.Column(T("Version"), nameof(MediaItem.VersionText), 110));
        list.Columns.Add(new DataGridTemplateColumn
        {
            Header = T("Status"), Width = new DataGridLength(2.2, DataGridLengthUnitType.Star), SortMemberPath = nameof(MediaItem.State),
            CellTemplate = Template("""
                <StackPanel VerticalAlignment="Center">
                    <TextBlock Text="{Binding Status}" ToolTip="{Binding Status}" TextTrimming="CharacterEllipsis">
                        <TextBlock.Style>
                            <Style TargetType="TextBlock">
                                <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
                                <Style.Triggers><DataTrigger Binding="{Binding Failed}" Value="True"><Setter Property="Foreground" Value="{DynamicResource ErrorTextBrush}"/></DataTrigger></Style.Triggers>
                            </Style>
                        </TextBlock.Style>
                    </TextBlock>
                    <ProgressBar Value="{Binding Progress, Mode=OneWay}" Maximum="1" Height="3" Margin="0,2,0,0" BorderThickness="0" Foreground="{DynamicResource AccentBrush}" Background="{DynamicResource ControlBrush}">
                        <ProgressBar.Style>
                            <Style TargetType="ProgressBar">
                                <Setter Property="Visibility" Value="Collapsed"/>
                                <Style.Triggers><DataTrigger Binding="{Binding Busy}" Value="True"><Setter Property="Visibility" Value="Visible"/></DataTrigger></Style.Triggers>
                            </Style>
                        </ProgressBar.Style>
                    </ProgressBar>
                </StackPanel>
                """),
        });
    }

    /// <summary>The column's text cut short with an ellipsis, all of it in its tooltip.</summary>
    private static DataGridTextColumn Trimmed(DataGridTextColumn c)
    {
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
        style.Setters.Add(new Setter(ToolTipProperty, c.Binding));
        c.ElementStyle = style;
        return c;
    }

    private static DataTemplate Template(string xaml) => (DataTemplate)XamlReader.Parse(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" + xaml + "</DataTemplate>");

    private void ItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MediaItem.Ticked) or nameof(MediaItem.State)) Refresh();
    }

    private void Start()
    {
        foreach (var i in items.Where(i => i.Ticked && !i.Active).ToList()) queue.Add(i);
    }

    private bool refreshing;

    /// <summary>The buttons, once however many items changed.</summary>
    private void Refresh()
    {
        if (refreshing) return;
        refreshing = true;
        Dispatcher.BeginInvoke(() =>
        {
            refreshing = false;
            int n = items.Count(i => i.Ticked && !i.Active);
            var text = (TextBlock)((StackPanel)start.Content).Children[1];
            text.Text = n > 1 ? F("Download {0}", n) : T("Download");
            AutomationProperties.SetName(start, text.Text);
            start.IsEnabled = n > 0;
            stop.IsEnabled = queue.Any;
            all.Visibility = items.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            int ticked = items.Count(i => i.Ticked);
            all.IsChecked = ticked == items.Count ? true : ticked == 0 ? false : null;
        });
    }

    private ContextMenu? Menu()
    {
        if (Picked is not { } item) return null;
        var m = new ContextMenu();
        void Add(string text, Action act)
        {
            var i = new MenuItem { Header = text };
            i.Click += (_, _) => act();
            m.Items.Add(i);
        }
        if (item.File is { } f && File.Exists(f))
        {
            Add(T("Open"), () => Ui.Open(f));
            Add(T("Show in folder"), () => Ui.Open("explorer.exe", $"/select,\"{f}\""));
        }
        if (item.Active) Add(T("Stop"), () => queue.Stop(item));
        else Add(item.State == MediaState.Done ? T("Download again") : T("Download"), () => queue.Add(item, again: item.State == MediaState.Done));
        Add(T("Open on YouTube"), () => Ui.Open(item.Url));
        Add(T("Copy address"), () => Ui.Copy(item.Url));
        return m;
    }

    public void Shutdown()
    {
        looking?.Cancel();
        lookingVersions?.Cancel();
    }
}
