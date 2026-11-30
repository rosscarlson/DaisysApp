using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DaisysApp.Logging;
using DaisysApp.Settings;

namespace DaisysApp.Shell;

/// <summary>
/// One tab that holds several tools, each on its own sub-tab (Video: Resizer, Mini Mirror and Gaming). Each tool is an
/// <see cref="IApplet"/> without an [Applet] attribute of its own (so it isn't a tab by itself), with its own code,
/// settings file and Settings page as before; the group starts, saves and stops them all, hands key presses to the
/// one showing, and puts their Settings pages and tray menus under its own. The sub-tab showing is remembered in
/// &lt;Id&gt;.json. Applets from other modules that name this group (<see cref="AppletAttribute.Group"/>) join it as
/// sub-tabs too (<see cref="AddTool"/>, by the app): Video's Resizer is a module of its own. A group made only of such
/// applets (Gaming: Joy2Key and ForzaWheel) is made by the app from their <see cref="TabGroupAttribute"/>.
/// </summary>
public abstract class AppletGroup : IApplet
{
    /// <summary>One tool in the group: an id (for the remembered sub-tab), its title and icon, and the tool.</summary>
    public sealed record Tool(string Id, string Title, string Icon, IApplet Applet);

    /// <summary>Which sub-tab was showing. Saved in %APPDATA%\DaisysApp\&lt;group id&gt;.json.</summary>
    public sealed class GroupSettings
    {
        public string? Tool { get; set; }
    }

    private readonly List<Tool> tools = new();
    private readonly List<(string Id, int Order)> places = new(); // every sub-tab's place, in order (one that failed too)
    private readonly GroupSettings settings;
    private readonly SubTabs view = new();
    private SubTabs? settingsView;
    private readonly string fileName;
    private readonly string? wanted; // the sub-tab to open on, from last time

    private readonly AppletAttribute meta;

    /// <summary>A group described by its own [Applet] attribute.</summary>
    protected AppletGroup() : this(null) { }

    /// <summary>A group described by <paramref name="meta"/> (one the app makes from a <see cref="TabGroupAttribute"/>).</summary>
    protected AppletGroup(AppletAttribute? meta)
    {
        this.meta = meta ?? AppletAttribute.Of(GetType());
        fileName = this.meta.Id;
        settings = JsonStore.Load<GroupSettings>(fileName);
        wanted = settings.Tool;
        view.Selected += id => settings.Tool = id;
    }

    /// <summary>The group's name, icon, place and description.</summary>
    public AppletAttribute Meta => meta;

    private Logger GroupLog => Log.For(Log.NameOf(GetType().Assembly));

    /// <summary>
    /// Adds a tool (in the derived class's constructor, in sub-tab order). <paramref name="order"/> places it among the
    /// group's sub-tabs (<see cref="AppletAttribute.GroupOrder"/>); by default after the ones added before (10, 20, 30…).
    /// </summary>
    /// <remarks>A tool switched off in Settings → General → Modules (<see cref="ToolSwitches"/>) isn't made; one that
    /// <paramref name="needs"/> another (Video's Recording, the Overlay) is off with it.</remarks>
    protected void Add(string id, string title, string icon, Func<IApplet> create, int? order = null) => Add(id, title, icon, create, order, null);

    /// <summary>As above, for a tool that <paramref name="needs"/> another one of the group's (a separate overload, so
    /// modules built against the one above, before 2.0, still find it).</summary>
    protected void Add(string id, string title, string icon, Func<IApplet> create, int? order, string? needs)
    {
        // (a product, SimEffects Analysis, makes only the sub-tabs it shows and the ones they need)
        if (AppPaths.Product is { } product && !product.Makes(meta.Id, id))
        {
            GroupLog.Info($"{id} isn't part of {AppPaths.DisplayName}: not loaded");
            return;
        }
        ToolSwitches.Declare(meta.Id, id, title, needs);
        if (!ToolSwitches.IsOn(meta.Id, id, needs))
        {
            GroupLog.Info($"{id} is switched off: not loaded");
            return;
        }
        Insert(id, title, icon, create, order ?? (places.Count + 1) * 10, GroupLog);
    }

    /// <summary>
    /// Adds an applet from another module that names this group (<see cref="AppletAttribute.Group"/>), at its
    /// <see cref="AppletAttribute.GroupOrder"/>. Called by the app after creating the group.
    /// </summary>
    public void AddTool(AppletAttribute tool, Func<IApplet> create, Logger log)
    {
        Insert(tool.Id, Any(tool.Title), tool.Icon, create, tool.GroupOrder, log);
        view.Select(wanted); // (the one remembered may be this one; else the first)
    }

    private void Insert(string id, string title, string icon, Func<IApplet> create, int order, Logger log)
    {
        int at = places.FindIndex(p => p.Order > order);
        if (at < 0) at = places.Count;
        var sw = Stopwatch.StartNew();
        IApplet applet;
        try { applet = create(); }
        catch (Exception ex)
        {
            log.Error($"{id} couldn't be created", ex);
            ErrorLog.Write($"{id} create", ex);
            var text = new TextBlock { Text = F("{0} couldn't load: {1}", title, (ex.InnerException ?? ex).Message), TextWrapping = TextWrapping.Wrap };
            text.SetResourceReference(FrameworkElement.StyleProperty, "SecondaryText");
            view.Add(id, title, icon, text, at);
            places.Insert(at, (id, order));
            return;
        }
        log.Info($"{id} created in {sw.ElapsedMilliseconds} ms");
        var tool = new Tool(id, title, icon, applet);
        tools.Insert(tools.Count(t => places.Take(at).Any(p => p.Id == t.Id)), tool);
        view.Add(id, title, icon, applet.View, at);
        if (wanted == id) view.Select(id);
        // one a product makes only for another (Video's Overlay, for Recording): no sub-tab, settings, setup or tray items
        if (AppPaths.Product?.Shows(meta.Id, id) == false)
        {
            unseen.Add(id);
            view.SetShown(id, false);
        }
        // (since SimEffects Analysis 0.6.1) its settings still a card on the product's Settings (Video's Recording)
        if (applet.SettingsView is { } page && (!unseen.Contains(id) || AppPaths.Product?.Lists($"{meta.Id}/{id}") == true))
        {
            settingsView ??= new SubTabs();
            // in the same order as the sub-tabs
            settingsView.Add(id, title, icon, page, Seen.Where(t => t.Applet.SettingsView != null).ToList().IndexOf(tool));
        }
        places.Insert(at, (id, order));
    }

    public IReadOnlyList<Tool> Tools => tools;

    private readonly HashSet<string> unseen = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The tools but the ones a product made only for another's sake.</summary>
    private IEnumerable<Tool> Seen => tools.Where(t => !unseen.Contains(t.Id));

    /// <summary>
    /// (since SimEffects Analysis 0.2.1) Takes a tool's page out of the group's sub-tabs, for a product that
    /// shows it as a tab of its own (<see cref="AppPaths.ProductInfo.Tabs"/>); null if there's none.
    /// </summary>
    public FrameworkElement? TakeView(string id)
    {
        if (tools.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) is not { } t) return null;
        return view.Take(t.Id);
    }

    /// <summary>(since SimEffects Analysis 0.3.0) Takes a tool's settings page out of the group's, for a product's
    /// Settings on one page (<see cref="AppPaths.ProductInfo.Settings"/>); null if there's none.</summary>
    public FrameworkElement? TakeSettings(string id)
    {
        if (tools.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) is not { } t) return null;
        return settingsView?.Take(t.Id);
    }

    /// <summary>Takes what's at the right of the sub-tabs (SimEffects' Play / Stop), for a product's own tab row.</summary>
    public UIElement? TakeHeader()
    {
        var header = view.Right;
        view.Right = null;
        return header;
    }

    /// <summary>Something at the right of the sub-tabs' row, shown on every sub-tab (SimEffects' Profile drop-down; since Core 0.42).</summary>
    protected UIElement? HeaderRight
    {
        get => view.Right;
        set => view.Right = value;
    }

    public FrameworkElement View => view;

    /// <summary>The tools' Settings pages as sub-tabs (null if none has one).</summary>
    public FrameworkElement? SettingsView => settingsView;

    private IApplet? Showing => tools.FirstOrDefault(t => t.Id == view.Current)?.Applet;

    /// <summary>Shows a tool's sub-tab.</summary>
    public void Select(string id) => view.Select(id);

    /// <summary>The group's tool with that id, or null (also for one whose sub-tab is hidden).</summary>
    public IApplet? ToolFor(string id) =>
        hidden.Contains(id) ? null : tools.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.Applet;

    private readonly HashSet<string> hidden = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Shows or hides a tool's sub-tab on the tab, for a tool switched off by a setting of its own (Network's Zabbix). Its
    /// page under Settings stays, where it can be switched back on.
    /// </summary>
    protected void ShowTool(string id, bool shown)
    {
        if (shown) hidden.Remove(id); else hidden.Add(id);
        view.SetShown(id, shown);
    }

    private void Each(string what, Action<IApplet> action)
    {
        foreach (var t in tools)
        {
            try { action(t.Applet); }
            catch (Exception ex)
            {
                GroupLog.Error($"{t.Id}: {what} failed", ex);
                ErrorLog.Write($"{t.Id} {what}", ex);
            }
        }
    }

    public void Start()
    {
        foreach (var t in tools)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                t.Applet.Start();
                GroupLog.Info($"{t.Id} started in {sw.ElapsedMilliseconds} ms");
            }
            catch (Exception ex)
            {
                GroupLog.Error($"{t.Id} couldn't start", ex);
                ErrorLog.Write($"{t.Id}.Start", ex);
            }
        }
    }

    public void OnPreviewKeyDown(KeyEventArgs e) => Showing?.OnPreviewKeyDown(e);

    public void OnWindowHidden() => Each("window hidden", a => a.OnWindowHidden());

    public void SaveSettings()
    {
        JsonStore.Save(fileName, settings);
        Each("saving settings", a => a.SaveSettings());
    }

    public bool NeedsOnboarding => tools.Any(t => t.Applet.NeedsOnboarding);

    public void RunOnboarding(Window owner)
    {
        foreach (var t in tools)
            if (t.Applet.NeedsOnboarding) t.Applet.RunOnboarding(owner);
    }

    /// <summary>The tools' setup wizard pages, one after another (null if none has one).</summary>
    public FrameworkElement? SetupPage => Pages(Seen.Select(t => t.Applet.SetupPage));

    /// <summary>Some tool has a setting it can't do without missing.</summary>
    public bool SetupRequired => Seen.Any(t => { try { return t.Applet.SetupRequired; } catch { return false; } });

    /// <summary>The pages of the tools that need setting up, one after another.</summary>
    public FrameworkElement? RequiredSetupPage => Pages(Seen.Select(t => t.Applet.RequiredSetupPage));

    private static FrameworkElement? Pages(IEnumerable<FrameworkElement?> all)
    {
        var pages = all.OfType<FrameworkElement>().ToList();
        if (pages.Count <= 1) return pages.FirstOrDefault();
        var panel = new StackPanel();
        foreach (var p in pages)
        {
            p.Margin = new Thickness(0, 0, 0, 18);
            panel.Children.Add(p);
        }
        return panel;
    }

    /// <summary>Each tool's tray items: as they are if only one tool has some, else a submenu per tool.</summary>
    public IReadOnlyList<AppletMenuItem>? TrayMenu
    {
        get
        {
            var menus = new List<(Tool Tool, IReadOnlyList<AppletMenuItem> Items)>();
            foreach (var t in Seen)
            {
                IReadOnlyList<AppletMenuItem>? items = null;
                try { items = t.Applet.TrayMenu; } catch { }
                if (items is { Count: > 0 }) menus.Add((t, items));
            }
            if (menus.Count == 0) return null;
            if (menus.Count == 1) return menus[0].Items;
            return menus.Select(m => new AppletMenuItem(m.Tool.Title, Children: m.Items)).ToList();
        }
    }

    public void Dispose()
    {
        try { JsonStore.Save(fileName, settings); } catch { }
        Each("shutting down", a => a.Dispose());
    }
}
