using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DaisysApp.Applets.AI;

/// <summary>
/// DI's whiteboard: a small window like the Notepad's where it shows what's worth seeing (lists, steps, links, pictures),
/// to read, change and copy from. Each answer is a page of its own (‹ › go back to earlier ones, until DI is closed). It opens
/// by itself when there's something new, without taking the focus from what you're in.
/// </summary>
internal sealed class DiBoard
{
    private sealed class Page
    {
        public FlowDocument Doc = NewDocument();
        public string Asked = "";
    }

    private const int MostPages = 30;
    private const double WidestPicture = 640;
    private static readonly HttpClient Web = MakeWeb();

    private readonly AiSettings settings;
    private readonly List<Page> pages = new() { new Page() };
    private readonly RichTextBox box = new() { IsDocumentEnabled = true, AcceptsTab = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10, 8, 10, 8), VerticalContentAlignment = VerticalAlignment.Top };
    private readonly TextBlock asked = new() { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
    private readonly Button back, next;
    private readonly DockPanel content = new() { Margin = new Thickness(10) };
    private Window? window;
    private int at;
    private bool writing, edited, closed;

    public DiBoard(AiSettings settings)
    {
        this.settings = settings;
        box.SetResourceReference(Control.ForegroundProperty, "TextBrush");
        box.SetResourceReference(Control.BackgroundProperty, "ControlBrush");
        box.SetResourceReference(Control.BorderBrushProperty, "ControlBorderBrush");
        box.Resources.Add(typeof(Hyperlink), new Style(typeof(Hyperlink)) { Setters = { new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("AccentBrush")) } });
        box.SetResourceReference(TextBoxBase.CaretBrushProperty, "TextBrush");
        box.SetResourceReference(TextBoxBase.SelectionBrushProperty, "AccentBrush");
        box.TextChanged += (_, _) => { if (!writing) edited = true; };
        AutomationProperties.SetName(box, T("Whiteboard"));
        DataObject.AddPastingHandler(box, Pasting);
        box.ContextMenu = new ContextMenu();
        box.ContextMenuOpening += (_, e) => FillMenu(e);

        Button Tool(string glyph, string tip, Action click)
        {
            var b = Ui.IconButton(glyph, "", tip, click);
            b.Padding = new Thickness(8, 4, 8, 4);
            b.Margin = new Thickness(0, 0, 4, 0);
            b.Focusable = false;
            return b;
        }
        back = Tool("\uE76B", T("Earlier"), () => Go(at - 1));
        next = Tool("\uE76C", T("Later"), () => Go(at + 1));
        var left = new StackPanel { Orientation = Orientation.Horizontal, Children =
        {
            back, next,
            Tool("\uE8DD", T("Bold (Ctrl+B)"), () => EditingCommands.ToggleBold.Execute(null, box)),
            Tool("\uE8DB", T("Italic (Ctrl+I)"), () => EditingCommands.ToggleItalic.Execute(null, box)),
            Tool("\uE8DC", T("Underline (Ctrl+U)"), () => EditingCommands.ToggleUnderline.Execute(null, box)),
        } };
        var pin = Ui.Chip(T("On top"), settings.Di.BoardTopmost, T("Stay on top of other windows"));
        pin.Focusable = false;
        Ui.OnToggle(pin, on => { settings.Di.BoardTopmost = on; settings.Save(); if (window != null) window.Topmost = on; });
        var copy = Ui.IconButton("\uE8C8", T("Copy"), T("Copy the selection, or everything"), () => Ui.Copy(box.Selection.IsEmpty ? TextOf(box.Document.ContentStart, box.Document.ContentEnd) : TextOf(box.Selection.Start, box.Selection.End)), accent: true);
        copy.Focusable = false;
        copy.Margin = new Thickness(6, 0, 0, 0);
        var clear = Tool("\uE74D", T("Clear (Ctrl+Z brings it back)"), () => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text = "");
        clear.Margin = new Thickness(6, 0, 0, 0);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Children = { pin, clear, copy } };
        asked.SetResourceReference(FrameworkElement.StyleProperty, "SecondaryText");
        asked.TextWrapping = TextWrapping.NoWrap;
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(left);
        bar.Children.Add(right);
        bar.Children.Add(asked);
        DockPanel.SetDock(bar, Dock.Top);
        content.Children.Add(bar);
        content.Children.Add(box);
        Go(0);
        CleanPictures();
    }

    private static FlowDocument NewDocument() => new() { PagePadding = new Thickness(0), FontFamily = Look.Font, FontSize = Look.Size };

    // ---------------------------------------------------------------- writing

    /// <summary>What DI shows: a new page (an empty one is used), the window opened if it isn't.</summary>
    public void Write(string question, string markdown)
    {
        if (closed) return;
        if (!IsEmpty(pages[^1].Doc)) pages.Add(new Page());
        if (pages.Count > MostPages) pages.RemoveAt(0);
        var page = pages[^1];
        page.Asked = question;
        writing = true;
        try
        {
            page.Doc.Blocks.Clear();
            int from = 0;
            foreach (Match m in Regex.Matches(markdown, @"!\[([^\]]*)\]\((https://[^)\s]+)\)"))
            {
                Add(markdown[from..m.Index]);
                var p = new Paragraph(new Run("…")) { Margin = new Thickness(0, 0, 0, 12) };
                page.Doc.Blocks.Add(p);
                _ = PictureAsync(p, m.Groups[2].Value, m.Groups[1].Value);
                from = m.Index + m.Length;
            }
            Add(markdown[from..]);
        }
        finally { writing = false; }
        Go(pages.Count - 1);
        Open(activate: false);

        void Add(string md)
        {
            if (md.Trim().Length > 0) foreach (var b in Markdown.Blocks(md.Trim(), box).ToList()) page.Doc.Blocks.Add(b);
        }
    }

    /// <summary>What you changed on the page showing since DI wrote it (or since it was last asked), as Markdown; else null.</summary>
    public string? TakeEdits()
    {
        if (!edited) return null;
        edited = false;
        string md = FlowMarkdown.From(box.Document, Look.Size, Look.Font, _ => "[picture]").Trim();
        return md.Length == 0 ? "(empty)" : md.Length > 6000 ? md[..6000] + "…" : md;
    }

    private void Go(int page)
    {
        at = Math.Clamp(page, 0, pages.Count - 1);
        writing = true;
        try { if (box.Document != pages[at].Doc) box.Document = pages[at].Doc; }
        finally { writing = false; }
        edited = false;
        box.ScrollToHome();
        asked.Text = pages[at].Asked;
        asked.ToolTip = asked.Text.Length > 0 ? asked.Text : null;
        back.IsEnabled = at > 0;
        next.IsEnabled = at < pages.Count - 1;
    }

    private static bool IsEmpty(FlowDocument d) => !d.Blocks.SelectMany(RichInput.Descendants).Any(e => e is InlineUIContainer or BlockUIContainer || e is Run r && r.Text.Trim().Length > 0);

    /// <summary>Text as another program wants it: no spare lines at the ends, a bullet a plain "- ".</summary>
    private static string TextOf(TextPointer start, TextPointer end) =>
        Regex.Replace(new TextRange(start, end).Text, @"(?m)^\u2022\s+", "- ").Trim('\r', '\n', ' ');

    // ---------------------------------------------------------------- pictures

    private static string Pictures => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppPaths.ShortName, "DI pictures");

    private static HttpClient MakeWeb()
    {
        var h = Shared.Network.Http.Client(20, "image/*");
        h.MaxResponseContentBufferSize = 15_000_000;
        return h;
    }

    /// <summary>A picture DI found, in place of <paramref name="p"/>'s dots; its address as a link if it can't be had.</summary>
    private async Task PictureAsync(Paragraph p, string url, string name)
    {
        BitmapSource? picture = null;
        try
        {
            var bytes = await Web.GetByteArrayAsync(url);
            picture = await Task.Run(() => Keep(bytes));
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: a picture couldn't be shown: {ex.Message}"); }
        if (closed) return;
        bool was = edited;
        writing = true;
        try
        {
            p.Inlines.Clear();
            if (picture != null) p.Inlines.Add(new InlineUIContainer(Shown(picture, name)));
            else p.Inlines.AddRange(((Paragraph)Markdown.Blocks($"[{(name.Length > 0 ? name.Replace("[", "").Replace("]", "") : url)}]({url})", box).First()).Inlines.ToList());
        }
        finally { writing = false; edited = was; }
    }

    /// <summary>
    /// A picture kept as a file and read from it (off the UI thread): WPF's undo and copy write a picture down as its
    /// address, and throw on one that has none.
    /// </summary>
    private static BitmapSource Keep(byte[] bytes)
    {
        Directory.CreateDirectory(Pictures);
        string file = Path.Combine(Pictures, Guid.NewGuid().ToString("N") + ".img");
        File.WriteAllBytes(file, bytes);
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(file);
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

    /// <summary>A picture pasted in: kept as DI's are.</summary>
    private void Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(DataFormats.UnicodeText) || !e.DataObject.GetDataPresent(DataFormats.Bitmap)) return;
        e.CancelCommand();
        try
        {
            if (e.DataObject.GetData(DataFormats.Bitmap) is not BitmapSource b) return;
            var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(b) } };
            using var ms = new MemoryStream();
            encoder.Save(ms);
            var picture = Keep(ms.ToArray());
            if (!box.Selection.IsEmpty) box.Selection.Text = "";
            box.CaretPosition = new InlineUIContainer(Shown(picture, ""), box.CaretPosition.GetInsertionPosition(LogicalDirection.Forward)).ElementEnd;
        }
        catch (Exception ex) { Logging.Log.Here.Warn($"DI: pasting a picture: {ex.Message}"); }
    }

    // ---------------------------------------------------------------- the right-click menu

    private void FillMenu(ContextMenuEventArgs e)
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
        Item(T("Copy"), box.Copy, !box.Selection.IsEmpty);
        Item(T("Copy All"), () => Ui.Copy(TextOf(box.Document.ContentStart, box.Document.ContentEnd)));
        menu.Items.Add(new Separator());
        Item(T("Cut"), box.Cut, !box.Selection.IsEmpty);
        Item(T("Paste"), box.Paste);
        Item(T("Undo"), () => box.Undo(), box.CanUndo);
    }

    // ---------------------------------------------------------------- the window

    public void Toggle()
    {
        if (window is { IsVisible: true }) window.Close(); else Open(activate: false);
    }

    /// <summary>Its window, made if it's closed. Without <paramref name="activate"/> what you're in keeps the focus.</summary>
    public void Open(bool activate)
    {
        if (closed) return;
        if (window != null)
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            if (activate) window.Activate();
            return;
        }
        var w = new Window
        {
            Title = T("Whiteboard"), Width = 560, Height = 480, MinWidth = 420, MinHeight = 200, Content = content, ShowActivated = activate,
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
        if (activate) w.Activate();
    }

    public void Close()
    {
        closed = true;
        window?.Close();
    }
}
