using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaisysApp.Shell;

/// <summary>
/// The Status Overlay card, on Settings → General under Audio (<see cref="StatusOverlay"/>): on or off, the keyboard's
/// keys, shortcuts, how long a status stays, its style (<see cref="StatusStylesView"/>), its colours (as Video → Overlay's), Edit (move and size it) and Test, which shows the
/// volume through the overlay's own API. At the right, as tall as those: the texts it has shown, to edit (<see cref="StatusTextsView"/>).
/// </summary>
public sealed class StatusSettingsView : Border
{
    private static readonly string[] BackgroundColors = { "#000000", "#202020", "#0B1A33", "#0E2A16", "#2A0E14", "#1E1033" };
    private static readonly string[] TextColors = { "#FFFFFF", "#FFE45C", "#6CFF8C", "#6CE7FF", "#FFB040", "#FF7AC8" };
    private static readonly string[] BarColors = { "#6CE7FF", "#3D8BFF", "#6CFF8C", "#FFE45C", "#FFB040", "#FF7AC8" };

    public StatusSettingsView()
    {
        SetResourceReference(StyleProperty, "Card");
        var s = StatusOverlay.Settings;
        var panel = new StackPanel();
        var header = new TextBlock { Text = T("Status Overlay") };
        header.SetResourceReference(StyleProperty, "CardHeader");
        panel.Children.Add(header);

        var details = new StackPanel();
        var keys = new CheckBox { Content = T("Volume and media keys"), IsChecked = s.MediaKeys, Margin = new Thickness(0, 0, 0, 8), ToolTip = T("The keyboard's volume, mute and play / pause keys") };
        keys.Click += (_, _) => { s.MediaKeys = keys.IsChecked == true; StatusOverlay.Save(); StatusOverlay.Keys(); };
        details.Children.Add(keys);
        var shortcuts = new CheckBox { Content = T("Shortcuts"), IsChecked = s.Shortcuts, Margin = new Thickness(0, 0, 0, 8), ToolTip = T("A shortcut's key when it's pressed, for those whose bell is ticked beside their ×") };
        shortcuts.Click += (_, _) => { s.Shortcuts = shortcuts.IsChecked == true; StatusOverlay.Save(); };
        details.Children.Add(shortcuts);

        var seconds = new ComboBox { Width = 120 };
        foreach (int n in new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15 })
            seconds.Items.Add(new ComboBoxItem { Content = P(n, "{0} second", "{0} seconds"), Tag = (double)n });
        seconds.SelectedItem = seconds.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (double)i.Tag == s.Seconds) ?? seconds.Items[2];
        seconds.SelectionChanged += (_, _) => { if (seconds.SelectedItem is ComboBoxItem i) { s.Seconds = (double)i.Tag; StatusOverlay.Save(); } };
        System.Windows.Automation.AutomationProperties.SetName(seconds, T("Shows for"));
        details.Children.Add(Row(T("Shows for"), seconds));

        // (since 4.31.1d) the styles, each drawn as it looks now; its colours and opacity are under them
        var refresh = new List<Action>();
        var styles = new StatusStylesView(() => { foreach (var r in refresh) r(); Preview(); }) { Margin = new Thickness(0, 0, 0, 8) };
        details.Children.Add(styles);
        details.Children.Add(Row(T("Background"), Colours(BackgroundColors, () => s.BackgroundColor, c => s.BackgroundColor = c, refresh, styles.Recolour)));
        var opacity = new Slider { Minimum = 0, Maximum = 100, Width = 160, SmallChange = 5, LargeChange = 10, IsSnapToTickEnabled = true, TickFrequency = 5,
            Value = Math.Round(s.Opacity * 100), VerticalAlignment = VerticalAlignment.Center };
        var percent = new TextBlock { Text = F("{0:0}%", opacity.Value), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        bool filling = false;
        opacity.ValueChanged += (_, _) =>
        {
            percent.Text = F("{0:0}%", opacity.Value);
            if (filling) return;
            s.Opacity = opacity.Value / 100;
            StatusOverlay.Save();
            styles.Recolour();
            Preview();
        };
        refresh.Add(() => { filling = true; opacity.Value = Math.Round(s.Opacity * 100); filling = false; });
        System.Windows.Automation.AutomationProperties.SetName(opacity, T("Opacity"));
        details.Children.Add(Row(T("Opacity"), new StackPanel { Orientation = Orientation.Horizontal, Children = { opacity, percent } }));
        details.Children.Add(Row(T("Text"), Colours(TextColors, () => s.TextColor, c => s.TextColor = c, refresh, styles.Recolour)));
        details.Children.Add(Row(T("Bar"), Colours(BarColors, () => s.BarColor, c => s.BarColor = c, refresh, styles.Recolour)));

        // as every widget: Make Widget while there's none; Edit, Test and Delete while there is
        var make = new Button { Content = Shared.Widgets.Widget.MakeText, Padding = new Thickness(12, 3, 12, 3), ToolTip = T("Volume, mute and media on screen") };
        make.SetResourceReference(StyleProperty, "AccentButton");
        make.Click += (_, _) => StatusOverlay.MakeWidget();
        var edit = new Button { Content = T("Edit"), Padding = new Thickness(12, 3, 12, 3), ToolTip = T("Move and size it") };
        edit.Click += (_, _) => StatusOverlay.Edit();
        var test = new Button { Content = T("Test"), Padding = new Thickness(12, 3, 12, 3), Margin = new Thickness(8, 0, 0, 0) };
        test.Click += (_, _) => Preview();
        var delete = Shared.Widgets.Widget.DeleteButton(StatusOverlay.DeleteWidget, T("Status Overlay"));
        delete.Margin = new Thickness(8, 0, 0, 0);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        void Fill()
        {
            buttons.Children.Clear();
            if (StatusOverlay.Made) { buttons.Children.Add(edit); buttons.Children.Add(test); buttons.Children.Add(delete); }
            else buttons.Children.Add(make);
        }
        Fill();
        StatusOverlay.MadeChanged += Fill;
        Unloaded += (_, _) => StatusOverlay.MadeChanged -= Fill;
        Loaded += (_, _) => { StatusOverlay.MadeChanged -= Fill; StatusOverlay.MadeChanged += Fill; Fill(); };
        details.Children.Add(buttons);
        // the texts beside them, scrolled at the left side's height so the card is no taller
        var texts = new StatusTextsView { Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top, Height = 0 };
        details.VerticalAlignment = VerticalAlignment.Top;
        details.SizeChanged += (_, _) => texts.Height = details.ActualHeight;
        var columns = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() }, Children = { details, texts } };
        Grid.SetColumn(texts, 1);
        panel.Children.Add(columns);
        Child = panel;
    }

    /// <summary>The volume as it is now, through the overlay's API, as any module shows a status.</summary>
    private static void Preview()
    {
        if (StatusKeys.Read() is { } v) StatusOverlay.Volume(v.Level, v.Muted);
        else StatusOverlay.Volume(0.5);
    }

    /// <summary>Swatches and a #RRGGBB box.</summary>
    private static StackPanel Colours(string[] swatches, Func<string> get, Action<string> set, List<Action> refresh, Action changed)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var box = new TextBox { Width = 86, Text = get(), Margin = new Thickness(2, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
        refresh.Add(() => box.Text = get());
        void Pick(string c) { set(c); box.Text = c; StatusOverlay.Save(); changed(); Preview(); }
        foreach (string c in swatches)
        {
            var b = new Button { Width = 22, Height = 22, Margin = new Thickness(0, 0, 5, 0), ToolTip = c, Background = new SolidColorBrush(StatusOverlay.ParseColor(c, Colors.Black)),
                Template = SwatchTemplate };
            System.Windows.Automation.AutomationProperties.SetName(b, c);
            b.Click += (_, _) => Pick(c);
            row.Children.Add(b);
        }
        box.LostFocus += (_, _) =>
        {
            string text = box.Text.Trim();
            if (!text.StartsWith('#')) text = "#" + text;
            var c = StatusOverlay.ParseColor(text, Color.FromArgb(0, 1, 2, 3));
            if (c == Color.FromArgb(0, 1, 2, 3)) { box.Text = get(); return; }
            string hex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            if (hex != get()) Pick(hex); else box.Text = hex;
        };
        row.Children.Add(box);
        return row;
    }

    private static readonly ControlTemplate SwatchTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
        <ControlTemplate TargetType="Button" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
            <Border Background="{TemplateBinding Background}" CornerRadius="4" BorderThickness="1" BorderBrush="{DynamicResource ControlBorderStrongBrush}"/>
        </ControlTemplate>
        """);

    private static StackPanel Row(string label, UIElement item)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        p.Children.Add(new TextBlock { Text = label, Width = 80, VerticalAlignment = VerticalAlignment.Center });
        p.Children.Add(item);
        return p;
    }
}
