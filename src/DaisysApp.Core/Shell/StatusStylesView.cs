using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DaisysApp.Shell;

/// <summary>
/// (since 4.31.1d) The Status Overlay card's styles: a tile each, three to a row, with the volume drawn in that style and
/// the colours it has now (<see cref="StatusStyle"/>); a click puts the overlay in it.
/// </summary>
internal sealed class StatusStylesView : StackPanel
{
    private readonly List<(StatusStyle Style, StatusLook Look, RadioButton Tile)> tiles = new();

    public StatusStylesView(Action picked)
    {
        var label = new TextBlock { Text = T("Style"), Margin = new Thickness(0, 0, 0, 4) };
        Children.Add(label);
        var grid = new UniformGrid { Columns = 3, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var style in StatusStyle.All)
        {
            var look = style.Make();
            look.Fill(new StatusContent(StatusOverlay.Glyphs.Volume2, T("Volume"), "65%", 0.65));
            var name = new TextBlock { Text = style.Name(), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            var tile = new RadioButton
            {
                GroupName = "StatusStyle", Width = 146, Margin = new Thickness(0, 0, 8, 8), Template = TileTemplate, IsChecked = style.Id == StatusOverlay.Settings.Style,
                Content = new Viewbox { Child = look.Root, Stretch = Stretch.Uniform, Height = 40, Margin = new Thickness(8), IsHitTestVisible = false }, Tag = name,
            };
            AutomationProperties.SetName(tile, style.Name());
            tile.Checked += (_, _) => { if (StatusOverlay.Settings.Style == style.Id) return; StatusOverlay.SetStyle(style); picked(); };
            tiles.Add((style, look, tile));
            grid.Children.Add(tile);
        }
        Children.Add(grid);
        Recolour();
    }

    /// <summary>The tiles in their styles' colours as they are now.</summary>
    public void Recolour()
    {
        foreach (var (style, look, _) in tiles) StatusOverlay.Colour(look, StatusOverlay.Colours(style));
    }

    // (a dark picture behind each, as a game or a desktop would be: a see-through style shows as it is on one)
    private static readonly ControlTemplate TileTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
        <ControlTemplate TargetType="RadioButton" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
            <StackPanel Background="Transparent">
                <Border x:Name="Edge" CornerRadius="8" BorderThickness="2" BorderBrush="{DynamicResource ControlBorderStrongBrush}">
                    <Border.Background>
                        <LinearGradientBrush StartPoint="0,0" EndPoint="1,1">
                            <GradientStop Color="#4A5874" Offset="0"/>
                            <GradientStop Color="#2A3040" Offset="0.6"/>
                            <GradientStop Color="#3B2F4A" Offset="1"/>
                        </LinearGradientBrush>
                    </Border.Background>
                    <ContentPresenter/>
                </Border>
                <ContentPresenter Content="{TemplateBinding Tag}"/>
            </StackPanel>
            <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Edge" Property="BorderBrush" Value="{DynamicResource TextSecondaryBrush}"/></Trigger>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Edge" Property="BorderBrush" Value="{DynamicResource TextSecondaryBrush}"/></Trigger>
                <Trigger Property="IsChecked" Value="True"><Setter TargetName="Edge" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/></Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
}
