using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaisysApp.Shell;

/// <summary>
/// The Status Overlay card, on Settings → General under Audio (<see cref="StatusOverlay"/>): on or off, the keyboard's
/// keys, how long a status stays, its colours (as Video → Overlay's), Edit (move and size it) and Test, which shows the
/// volume through the overlay's own API.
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
        var on = new CheckBox { Content = T("Show"), IsChecked = s.Enabled, Margin = new Thickness(0, 0, 0, 8), ToolTip = T("Volume, mute and media on screen") };
        on.Click += (_, _) => { StatusOverlay.SetEnabled(on.IsChecked == true); details.IsEnabled = s.Enabled; };
        panel.Children.Add(on);

        var keys = new CheckBox { Content = T("Volume and media keys"), IsChecked = s.MediaKeys, Margin = new Thickness(0, 0, 0, 8), ToolTip = T("The keyboard's volume, mute and play / pause keys") };
        keys.Click += (_, _) => { s.MediaKeys = keys.IsChecked == true; StatusOverlay.SetEnabled(s.Enabled); };
        details.Children.Add(keys);

        var seconds = new ComboBox { Width = 120 };
        foreach (int n in new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15 })
            seconds.Items.Add(new ComboBoxItem { Content = P(n, "{0} second", "{0} seconds"), Tag = (double)n });
        seconds.SelectedItem = seconds.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (double)i.Tag == s.Seconds) ?? seconds.Items[2];
        seconds.SelectionChanged += (_, _) => { if (seconds.SelectedItem is ComboBoxItem i) { s.Seconds = (double)i.Tag; StatusOverlay.Save(); } };
        System.Windows.Automation.AutomationProperties.SetName(seconds, T("Shows for"));
        details.Children.Add(Row(T("Shows for"), seconds));

        details.Children.Add(Row(T("Background"), Colours(BackgroundColors, () => s.BackgroundColor, c => s.BackgroundColor = c)));
        var opacity = new Slider { Minimum = 0, Maximum = 100, Width = 160, SmallChange = 5, LargeChange = 10, IsSnapToTickEnabled = true, TickFrequency = 5,
            Value = Math.Round(s.Opacity * 100), VerticalAlignment = VerticalAlignment.Center };
        var percent = new TextBlock { Text = F("{0:0}%", opacity.Value), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        opacity.ValueChanged += (_, _) => { percent.Text = F("{0:0}%", opacity.Value); s.Opacity = opacity.Value / 100; StatusOverlay.Save(); Preview(); };
        System.Windows.Automation.AutomationProperties.SetName(opacity, T("Opacity"));
        details.Children.Add(Row(T("Opacity"), new StackPanel { Orientation = Orientation.Horizontal, Children = { opacity, percent } }));
        details.Children.Add(Row(T("Text"), Colours(TextColors, () => s.TextColor, c => s.TextColor = c)));
        details.Children.Add(Row(T("Bar"), Colours(BarColors, () => s.BarColor, c => s.BarColor = c)));

        var edit = new Button { Content = T("Edit"), Padding = new Thickness(12, 3, 12, 3), ToolTip = T("Move and size it") };
        edit.Click += (_, _) => StatusOverlay.Edit();
        var test = new Button { Content = T("Test"), Padding = new Thickness(12, 3, 12, 3), Margin = new Thickness(8, 0, 0, 0) };
        test.Click += (_, _) => Preview();
        details.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { edit, test } });
        details.IsEnabled = s.Enabled;
        panel.Children.Add(details);
        Child = panel;
    }

    /// <summary>The volume as it is now, through the overlay's API, as any module shows a status.</summary>
    private static void Preview()
    {
        if (StatusKeys.Read() is { } v) StatusOverlay.Volume(v.Level, v.Muted);
        else StatusOverlay.Volume(0.5);
    }

    /// <summary>Swatches and a #RRGGBB box.</summary>
    private static StackPanel Colours(string[] swatches, Func<string> get, Action<string> set)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var box = new TextBox { Width = 86, Text = get(), Margin = new Thickness(2, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
        void Pick(string c) { set(c); box.Text = c; StatusOverlay.Save(); Preview(); }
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
