using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DaisysApp.Shared;
using DaisysApp.Shared.Hotkeys;

namespace DaisysApp.Shell;

/// <summary>
/// Settings → Shortcuts: every shortcut the modules have (Core's <see cref="Hotkeys"/>), a card per module: click one
/// to change it, Reset puts back the one it came with, Delete unbinds it. Taken and shared ones say so under them.
/// Above them, the controllers whose buttons are used: Move… gives a controller's shortcuts to another one.
/// Bindings without a key show with Show Unbound.
/// </summary>
internal sealed class ShortcutsPage : StackPanel
{
    private readonly StackPanel cards = new(), controllers = new();
    private string shownControllers = "";
    private IDisposable? looking;
    private readonly CheckBox unbound = new() { Content = T("Show Unbound"), Margin = new Thickness(0, 0, 0, 12) };
    private string shown = "";
    private bool queued;
    /// <summary>(since SimEffects Analysis 0.3.3) In a card already: each module a part of it, not a card of its own.</summary>
    private readonly bool inCard;

    public ShortcutsPage(bool inCard = false)
    {
        this.inCard = inCard;
        unbound.Click += (_, _) => Build(force: true);
        Children.Add(unbound);
        Children.Add(controllers);
        Children.Add(cards);
        Hotkeys.Changed += Later;
        Loaded += (_, _) =>
        {
            Build(force: false);
            if (looking != null) return;
            // (while it's shown, which controllers are plugged in stays right)
            looking = ControllerButtons.Listen();
            ControllerButtons.Identified += Later;
            ControllerButtons.Rescan();
        };
        Unloaded += (_, _) =>
        {
            ControllerButtons.Identified -= Later;
            looking?.Dispose();
            looking = null;
        };
    }

    // (after a binding is set or added: not while a box on the page is still in its own Click)
    private void Later()
    {
        if (queued) return;
        queued = true;
        Dispatcher.BeginInvoke(() => { queued = false; Build(force: false); }, DispatcherPriority.Background);
    }

    private List<Hotkey> Listed() => Hotkeys.All.Where(h => unbound.IsChecked == true || h.Value != null).ToList();

    /// <summary>Builds the cards again when which bindings are listed changed (a value changing keeps them).</summary>
    private void Build(bool force)
    {
        BuildControllers();
        var list = Listed();
        string ids = string.Join("\n", list.Select(h => h.Id));
        if (!force && ids == shown) return;
        shown = ids;
        cards.Children.Clear();
        if (list.Count == 0)
        {
            var none = new TextBlock { Text = unbound.IsChecked == true ? T("No shortcuts") : T("No shortcuts set") };
            none.SetResourceReference(StyleProperty, "SecondaryText");
            cards.Children.Add(none);
            return;
        }
        foreach (var module in list.GroupBy(h => h.Spec.Module).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
        {
            var card = new Border();
            if (!inCard) card.SetResourceReference(StyleProperty, "Card");
            card.Margin = new Thickness(0, 0, 0, 12);
            var body = new StackPanel();
            var header = new TextBlock { Text = module.Key };
            if (inCard) { header.FontWeight = FontWeights.SemiBold; header.Margin = new Thickness(0, 0, 0, 6); }
            else header.SetResourceReference(StyleProperty, "CardHeader");
            body.Children.Add(header);
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bell = ShortcutBox.NotifyHeader();
            Grid.SetColumn(bell, 1);
            grid.Children.Add(bell);
            foreach (var h in module) Row(grid, h);
            body.Children.Add(grid);
            card.Child = body;
            cards.Children.Add(card);
        }
    }

    /// <summary>A row per controller a shortcut is on: its name, how many, and Move….</summary>
    private void BuildControllers()
    {
        var here = ControllerButtons.PluggedIn;
        var used = Hotkeys.All.Select(h => ControllerButtons.ControllerOf(h.Value)).Where(c => c != null).Select(c => c!.Value)
            .GroupBy(c => c.Key).Select(g => (g.Key, g.First().Name, Count: g.Count())).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        string now = string.Join("\n", used) + "\n\n" + string.Join("\n", here);
        if (now == shownControllers) return;
        shownControllers = now;
        controllers.Children.Clear();
        if (used.Count == 0) return;

        var card = new Border { Margin = new Thickness(0, 0, 0, 12) };
        if (!inCard) card.SetResourceReference(StyleProperty, "Card");
        var body = new StackPanel();
        var header = new TextBlock { Text = T("Controllers") };
        if (inCard) { header.FontWeight = FontWeights.SemiBold; header.Margin = new Thickness(0, 0, 0, 6); }
        else header.SetResourceReference(StyleProperty, "CardHeader");
        body.Children.Add(header);
        foreach (var c in used)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var others = here.Where(d => d.Key != c.Key).ToList();
            var move = new Button { Content = T("Move…"), Padding = new Thickness(8, 3, 8, 3), IsEnabled = others.Count > 0, ToolTip = T("Move its shortcuts to another controller") };
            System.Windows.Automation.AutomationProperties.SetName(move, F("Move {0}", c.Name));
            move.Click += (_, _) =>
            {
                var menu = new ContextMenu { PlacementTarget = move, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
                foreach (var d in others)
                {
                    string name = $"{d.Name} ({d.Number})";
                    var item = new MenuItem { Header = new TextBlock { Text = name } };
                    System.Windows.Automation.AutomationProperties.SetName(item, name);
                    item.Click += (_, _) => Hotkeys.MoveController(c.Key, d.Key);
                    menu.Items.Add(item);
                }
                menu.IsOpen = true;
            };
            DockPanel.SetDock(move, Dock.Right);
            row.Children.Add(move);
            var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            text.Inlines.Add(new System.Windows.Documents.Run(c.Name) { FontWeight = FontWeights.SemiBold });
            string more = P(c.Count, "{0} shortcut", "{0} shortcuts");
            if (here.All(d => d.Key != c.Key)) more += " · " + T("Not plugged in");
            var info = new System.Windows.Documents.Run("  " + more);
            info.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "TextSecondaryBrush");
            text.Inlines.Add(info);
            row.Children.Add(text);
            body.Children.Add(row);
        }
        card.Child = body;
        controllers.Children.Add(card);
    }

    private static void Row(Grid grid, Hotkey h)
    {
        int row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var name = new TextBlock { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 12, 8), TextWrapping = TextWrapping.Wrap };
        if (h.Spec.Target is { } target) name.Inlines.Add(new System.Windows.Documents.Run(target + " · ") { FontWeight = FontWeights.SemiBold });
        name.Inlines.Add(new System.Windows.Documents.Run(h.Spec.Name));
        if (h.Spec.Where is { } where)
        {
            var w = new System.Windows.Documents.Run("  " + where);
            w.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "TextSecondaryBrush");
            name.Inlines.Add(w);
        }
        Grid.SetRow(name, row);
        grid.Children.Add(name);

        var box = new ShortcutBox(h) { ShowClear = false, Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(box, row);
        Grid.SetColumn(box, 1);
        grid.Children.Add(box);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 0, 0, 8) };
        var reset = new Button { Content = T("Reset"), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0), ToolTip = h.Spec.Default };
        reset.Click += (_, _) => h.Bind(h.Spec.Default);
        var delete = ConfirmButton.Make(T("Delete"), () => h.Bind(null));
        delete.Padding = new Thickness(8, 3, 8, 3);
        void Show()
        {
            reset.Visibility = h.Spec.Default != null && !string.Equals(h.Value, h.Spec.Default, StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Hidden;
            delete.IsEnabled = h.Value != null;
        }
        Show();
        h.Changed += Show;
        box.Unloaded += (_, _) => h.Changed -= Show;
        box.Loaded += (_, _) => { h.Changed -= Show; h.Changed += Show; Show(); };
        buttons.Children.Add(reset);
        buttons.Children.Add(delete);
        Grid.SetRow(buttons, row);
        Grid.SetColumn(buttons, 2);
        grid.Children.Add(buttons);
    }
}
