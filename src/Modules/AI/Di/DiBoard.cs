using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DaisysApp.Applets.AI;

/// <summary>
/// DI's whiteboard: its conversation as a chat (as Search's My prompts shows a session's), what you said and what it
/// answered in full, to read back and copy from; with what it's doing, its questions, and a box to write or paste in.
/// It opens by itself for a first reply, one with more than was said aloud, or a question, without taking the focus.
/// </summary>
internal sealed class DiBoard
{
    private const double WidestPicture = 640;
    private static readonly HttpClient Web = MakeWeb();

    private readonly AiSettings settings;
    private readonly StackPanel chat = new() { Margin = new Thickness(0, 0, 10, 0) };
    private readonly ScrollViewer scroller = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private readonly TextBlock status = new() { TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(2, 8, 0, 0), FontSize = 13 };
    private readonly RichInput input = new() { MinHeight = 36, MaxHeight = 160, Padding = new Thickness(8, 6, 8, 6) };
    private readonly DockPanel content = new() { Margin = new Thickness(10) };
    /// <summary>At the top, in the middle: how big the session is, and your plan's usage under it.</summary>
    private readonly StackPanel size = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0), Background = Brushes.Transparent };
    private readonly TextBlock sizeText = new() { FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock planText = new() { FontSize = 12, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Button compact;
    private Window? window;
    private FrameworkElement? asked;
    private bool closed, shownOnce;

    /// <summary>Something written in the box, with its images.</summary>
    public event Action<string, IReadOnlyList<ImageData>>? Written;
    public event Action? NewSession, Compact;

    public DiBoard(AiSettings settings)
    {
        this.settings = settings;
        Button Tool(string glyph, string text, string tip, Action click)
        {
            var b = Ui.IconButton(glyph, text, tip, click);
            b.Margin = new Thickness(0, 0, 6, 0);
            b.Focusable = false;
            return b;
        }
        compact = Tool("\uE73F", T("Compact"), T("Summarise the conversation so far to free up the context (/compact)"), () => Compact?.Invoke());
        var left = new StackPanel { Orientation = Orientation.Horizontal, Children =
        {
            Tool("\uE710", T("New Session"), T("Forget this conversation and start another (or say it)"), () => NewSession?.Invoke()),
            compact,
        } };
        var pin = Ui.Chip(T("On top"), settings.Di.BoardTopmost, T("Stay on top of other windows"));
        pin.Focusable = false;
        Ui.OnToggle(pin, on => { settings.Di.BoardTopmost = on; settings.Save(); if (window != null) window.Topmost = on; });
        var copy = Ui.IconButton("\uE8C8", T("Copy"), T("Copy the selection, or the last reply"), CopyOne, accent: true);
        copy.Focusable = false;
        copy.Margin = new Thickness(6, 0, 0, 0);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { pin, copy } };
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(right, Dock.Right);
        size.Children.Add(sizeText);
        size.Children.Add(planText);
        planText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        bar.Children.Add(left);
        bar.Children.Add(right);
        bar.Children.Add(size);
        DockPanel.SetDock(bar, Dock.Top);

        var send = new Button { Content = T("Send"), Padding = new Thickness(12, 0, 12, 0), MinHeight = 36, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Bottom, ToolTip = T("Ctrl+Enter sends") };
        send.Click += (_, _) => Send();
        input.PreviewKeyDown += (_, e) =>
        {
            bool enter = e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) != 0 || e.Key == Key.System && e.SystemKey == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
            if (enter) { e.Handled = true; Send(); }
        };
        AutomationProperties.SetName(input, T("Message"));
        var write = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        DockPanel.SetDock(send, Dock.Right);
        write.Children.Add(send);
        write.Children.Add(input);
        DockPanel.SetDock(write, Dock.Bottom);
        status.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        DockPanel.SetDock(status, Dock.Bottom);
        scroller.Content = chat;
        chat.Resources.Add(typeof(Hyperlink), new Style(typeof(Hyperlink)) { Setters = { new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("AccentBrush")) } });
        scroller.Background = Look.Brush(Look.A.ChatBackground) ?? Brushes.Transparent;
        AutomationProperties.SetName(scroller, T("Conversation"));

        content.Children.Add(bar);
        content.Children.Add(write);
        content.Children.Add(status);
        content.Children.Add(scroller);
        CleanPictures();
    }

    private void Send()
    {
        var (text, images) = input.Message();
        if (text.Trim().Length == 0 && images.Count == 0) return;
        input.Clear();
        Written?.Invoke(text.Trim(), images);
    }

    // ---------------------------------------------------------------- the conversation

    /// <summary>What it's doing, under the conversation.</summary>
    public string Status { set { if (status.Text != value) status.Text = value; } }

    /// <summary>There's something to summarise.</summary>
    public bool CanCompact { set => compact.IsEnabled = value; }

    /// <param name="full">How full its context is, 0–1: amber from 70%, red from 90%.</param>
    public void Size(string tokens, string plan, string tip, double full)
    {
        sizeText.Text = tokens;
        planText.Text = plan;
        planText.Visibility = plan.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        size.ToolTip = tip;
        AutomationProperties.SetName(sizeText, tokens);
        if (full >= 0.7) sizeText.Foreground = Palette.Brush(Palette.Of(full >= 0.9 ? SessionState.Error : SessionState.Waiting));
        else sizeText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
    }

    /// <summary>What you said (or wrote).</summary>
    public void Mine(string text, IReadOnlyList<ImageData>? images = null)
    {
        asked = new UserBubble(text, images: images);
        chat.Children.Add(asked);
        Scroll();
    }

    /// <summary>Its reply in full.</summary>
    /// <param name="more">There's more in it than was said aloud: the window opens for it.</param>
    /// <param name="pictures">Its pictures may be fetched (else only those already here show; the others are links).</param>
    public void Reply(string markdown, bool more, bool pictures, DateTime? when = null, bool history = false)
    {
        if (closed || markdown.Trim().Length == 0) return;
        var found = new List<(string Url, string Name)>();
        const string picture = @"!\[([^\]]*)\]\((https://[^)\s]+)\)";
        // (one on a line of its own is shown; one inside a table or a sentence is a link)
        markdown = Regex.Replace(markdown.Trim(), @"(?m)^[ \t]*(?:[-*][ \t]+)?" + picture + @"[ \t]*\r?$", m => { found.Add((m.Groups[2].Value, m.Groups[1].Value)); return $"\n\uE000{found.Count - 1}\n"; });
        markdown = Regex.Replace(markdown, picture, m => PictureLink(m.Groups[2].Value, m.Groups[1].Value));
        var reply = new AssistantText { When = history ? when : DateTime.Now, Margin = new Thickness(0, 4, 24, 12) };
        reply.Finish(markdown);
        reply.ContextMenu = new ContextMenu();
        reply.ContextMenuOpening += (_, e) => FillMenu(reply, e);
        foreach (var p in reply.Document.Blocks.OfType<Paragraph>().ToList())
            if (new TextRange(p.ContentStart, p.ContentEnd).Text is ['\uE000', .. var n] && int.TryParse(n, out int i) && i < found.Count) _ = PictureAsync(p, found[i].Url, found[i].Name, pictures);
        chat.Children.Add(reply);
        if (history) return;
        if (more || !shownOnce) Open(activate: false);
        Scroll();
    }

    /// <summary>A line of its own: a problem, a new session, compacted.</summary>
    public void Note(string text, bool error = false, string? icon = null)
    {
        chat.Children.Add(new NoteLine(text, error, icon) { Margin = new Thickness(4, 4, 0, 12) });
        asked = null;
        Scroll();
    }

    /// <summary>Something it asks (a tool's card, with its buttons): the window opens for it.</summary>
    public void Ask(FrameworkElement card)
    {
        card.Margin = new Thickness(4, 4, 0, 10);
        chat.Children.Add(card);
        Open(activate: false);
        asked = null;
        Scroll();
    }

    /// <summary>To the end, or to what you said last if the reply to it is longer than the window (it's read from its top).</summary>
    private void Scroll() => scroller.Dispatcher.BeginInvoke(() =>
    {
        if (asked is { IsVisible: true } from) scroller.ScrollToVerticalOffset(Math.Max(0, from.TranslatePoint(new Point(0, 0), chat).Y - 6));
        else scroller.ScrollToEnd();
    }, DispatcherPriority.Loaded);

    // ---------------------------------------------------------------- copying

    /// <summary>Text as another program wants it: no spare lines at the ends, a bullet a plain "- ".</summary>
    private static string TextOf(TextPointer start, TextPointer end) =>
        Regex.Replace(new TextRange(start, end).Text, @"(?m)^\u2022\s+", "- ").Trim('\r', '\n', ' ');

    /// <summary>A reply without its time.</summary>
    private static TextRange All(AssistantText reply) =>
        new(reply.Document.ContentStart, reply.When != null && reply.Document.Blocks.LastBlock is { PreviousBlock: { } last } ? last.ContentEnd : reply.Document.ContentEnd);

    /// <summary>As formatted text (a table stays one in Word or Excel) and as plain text.</summary>
    private static void Copy(TextRange range)
    {
        string text = TextOf(range.Start, range.End);
        try
        {
            var data = new DataObject();
            data.SetText(text);
            using var ms = new MemoryStream();
            range.Save(ms, DataFormats.Rtf);
            data.SetData(DataFormats.Rtf, Encoding.ASCII.GetString(ms.ToArray()));
            // (not flushed: with a clipboard watcher about, that can hold the window up for seconds)
            Clipboard.SetDataObject(data, false);
        }
        catch (Exception ex)
        {
            Logging.Log.Here.Debug($"DI: copying as rich text: {ex.Message}");
            Ui.Copy(text);
        }
    }

    private void CopyOne()
    {
        // (the selection of the text last clicked in, else of any)
        var replies = chat.Children.OfType<AssistantText>().ToList();
        if ((replies.LastOrDefault(r => !r.Selection.IsEmpty && r.IsKeyboardFocusWithin) ?? replies.LastOrDefault(r => !r.Selection.IsEmpty)) is { } picked) Copy(picked.Selection);
        else if (replies.LastOrDefault() is { } last) Copy(All(last));
    }

    /// <summary>A reply's right-click menu.</summary>
    private static void FillMenu(AssistantText box, ContextMenuEventArgs e)
    {
        var menu = box.ContextMenu!;
        menu.Items.Clear();
        void Item(string text, Action click, bool on = true)
        {
            var i = new MenuItem { Header = text, IsEnabled = on };
            i.Click += (_, _) => click();
            menu.Items.Add(i);
        }
        // what's under the pointer: a picture, a link, a line
        var over = e.OriginalSource as DependencyObject;
        if (over is Image { Source: BitmapSource picture }) Item(T("Copy Picture"), () =>
        {
            try { Clipboard.SetImage(picture); }
            catch (Exception ex) { Logging.Log.Here.Warn($"DI: copying a picture: {ex.Message}"); }
        });
        for (var d = over; d is TextElement t; d = t.Parent)
            if (d is Hyperlink { NavigateUri: { } uri }) { Item(T("Copy Link"), () => Ui.Copy(uri.AbsoluteUri)); break; }
        var line = e.CursorLeft >= 0 ? box.GetPositionFromPoint(new Point(e.CursorLeft, e.CursorTop), true)?.Paragraph : box.CaretPosition.Paragraph;
        if (line != null && TextOf(line.ContentStart, line.ContentEnd) is { Length: > 0 } words)
            // (a line of a list without its bullet or number: what's wanted is the name on it)
            Item(T("Copy Line"), () => Ui.Copy(Regex.Replace(words, @"^(-|\d+[.)])\s+", "")));
        Item(T("Copy"), () => Copy(box.Selection), !box.Selection.IsEmpty);
        Item(T("Copy Reply"), () => Copy(All(box)));
    }

    // ---------------------------------------------------------------- pictures

    private static string Pictures => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "DI pictures");

    private static HttpClient MakeWeb()
    {
        var h = Shared.Network.Http.Client(20, "image/*");
        h.MaxResponseContentBufferSize = 15_000_000;
        return h;
    }

    private static string PictureLink(string url, string name) => $"[{(name.Length > 0 ? name : url)}]({url})";

    /// <summary>A picture DI found, in place of <paramref name="p"/>; its address as a link if it can't be had.</summary>
    private async Task PictureAsync(Paragraph p, string url, string name, bool fetch)
    {
        BitmapSource? picture = null;
        p.Inlines.Clear();
        p.Inlines.Add(new Run("…"));
        try { picture = await GetPictureAsync(url, fetch); }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: a picture couldn't be shown: {ex.Message}"); }
        if (closed) return;
        p.Inlines.Clear();
        if (picture != null) p.Inlines.Add(new InlineUIContainer(Shown(picture, name)));
        else p.Inlines.AddRange(((Paragraph)Markdown.Blocks(PictureLink(url, name), chat).First()).Inlines.ToList());
    }

    /// <summary>A picture put on the clipboard; false if it isn't here and may not be fetched.</summary>
    public async Task<bool> CopyPictureAsync(string url, bool fetch)
    {
        if (await GetPictureAsync(url, fetch) is not { } picture) return false;
        Clipboard.SetImage(picture);
        return true;
    }

    /// <summary>A picture kept here, or fetched (once: the whiteboard and the clipboard can want the same one).</summary>
    private readonly Dictionary<string, Task<BitmapSource?>> fetching = new();

    private Task<BitmapSource?> GetPictureAsync(string url, bool fetch)
    {
        if (fetching.TryGetValue(url, out var going) && !going.IsCompleted) return going;
        return fetching[url] = Get();
        async Task<BitmapSource?> Get()
        {
            string file = Path.Combine(Pictures, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))[..32] + ".img");
            if (File.Exists(file)) return await Task.Run(() => Load(file));
            if (!fetch) return null;
            var bytes = await Web.GetByteArrayAsync(url);
            return await Task.Run(() => { Directory.CreateDirectory(Pictures); File.WriteAllBytes(file, bytes); return Load(file); });
        }
    }

    /// <summary>Read from its file (WPF's copy writes a picture down as its address, and throws on one that has none).</summary>
    private static BitmapSource Load(string file)
    {
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(file);
            // (a photo's full size would make a reply copied tens of MB)
            using (var stream = File.OpenRead(file))
                if (BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0].PixelWidth > 1280) b.DecodePixelWidth = 1280;
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch { File.Delete(file); throw; }
    }

    private static Image Shown(BitmapSource b, string name) => new()
    {
        Source = b, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxWidth = Math.Min(WidestPicture, b.PixelWidth), MaxHeight = 480,
        HorizontalAlignment = HorizontalAlignment.Left, ToolTip = name.Length > 0 ? name : null,
    };

    /// <summary>Pictures more than two weeks old go.</summary>
    private static void CleanPictures() => Task.Run(() =>
    {
        try
        {
            if (!Directory.Exists(Pictures)) return;
            foreach (var f in Directory.GetFiles(Pictures, "*.img")) if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-14)) File.Delete(f);
        }
        catch (Exception ex) { Logging.Log.Here.Debug($"DI: cleaning its pictures: {ex.Message}"); }
    });

    // ---------------------------------------------------------------- the window

    public void Toggle()
    {
        if (window is { IsVisible: true }) window.Close(); else Open(activate: false);
    }

    /// <summary>Its window, made if it's closed. Without <paramref name="activate"/> what you're in keeps the focus.</summary>
    public void Open(bool activate)
    {
        if (closed) return;
        shownOnce = true;
        if (window != null)
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            if (activate) window.Activate();
            return;
        }
        var w = new Window
        {
            Title = T("DI Whiteboard"), Width = 620, Height = 640, MinWidth = 540, MinHeight = 200, Content = content, ShowActivated = activate,
            Topmost = settings.Di.BoardTopmost, Icon = Application.Current.MainWindow?.Icon, WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        if (settings.Di.BoardBounds is [var left, var top, var width, var height] && width > 200 && height > 150
            && left + width > SystemParameters.VirtualScreenLeft + 50 && left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
            && top > SystemParameters.VirtualScreenTop - 20 && top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
        {
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            (w.Left, w.Top, w.Width, w.Height) = (left, top, width, height);
        }
        w.SetResourceReference(Control.BackgroundProperty, "WindowBrush");
        w.SetResourceReference(Control.ForegroundProperty, "TextBrush");
        w.SourceInitialized += (_, _) => Theming.ThemeManager.ApplyTitleBar(w);
        w.Closing += (_, _) =>
        {
            var b = w.WindowState == WindowState.Normal ? new Rect(w.Left, w.Top, w.Width, w.Height) : w.RestoreBounds;
            settings.Di.BoardBounds = [b.Left, b.Top, b.Width, b.Height];
            settings.Save();
        };
        w.Closed += (_, _) => { w.Content = null; window = null; };
        window = w;
        w.Show();
        Scroll();
        if (activate) w.Activate();
    }

    public void Close()
    {
        closed = true;
        window?.Close();
    }
}
