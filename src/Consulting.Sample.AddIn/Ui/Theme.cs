using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>
/// Colours and control styles of the add-in's windows, in EPLAN's light or dark theme. The styles are a small XAML
/// resource dictionary filled with the theme's colours and parsed at runtime (no compiled XAML in the add-in).
/// </summary>
/// <remarks>
/// <para>Windows are built in code and styled here, never with compiled XAML: compiled XAML loads its resources through
/// pack URIs bound to the assembly name, which is fragile in an add-in that EPLAN loads beside other add-ins.</para>
/// <para>A new control type in a window gets its style in <see cref="StyleTemplate"/>, with the colour names in braces
/// (<c>{Text}</c>, <c>{Surface}</c> …); otherwise it shows Windows' light default colours in EPLAN's dark theme.</para>
/// </remarks>
internal sealed record Theme(
    bool Dark,
    Color Window,
    Color Surface,
    Color Header,
    Color Alternate,
    Color Text,
    Color Muted,
    Color Border,
    Color Accent,
    Color AccentHover,
    Color Hover,
    Color Problem,
    Color Success,
    Color Caption)
{
    private static readonly Theme s_light = new(
        Dark: false,
        Window: Rgb(0xF3F3F3),
        Surface: Rgb(0xFFFFFF),
        Header: Rgb(0xE9EDF1),
        Alternate: Rgb(0xF7F9FB),
        Text: Rgb(0x1E1E1E),
        Muted: Rgb(0x5C5C5C),
        Border: Rgb(0xCCCCCC),
        Accent: Rgb(0x1C6EA4),
        AccentHover: Rgb(0x175B88),
        Hover: Rgb(0xE5E5E5),
        Problem: Rgb(0xC42B1C),
        Success: Rgb(0x0F7B0F),
        Caption: Rgb(0xF3F3F3));

    private static readonly Theme s_dark = new(
        Dark: true,
        Window: Rgb(0x262626),
        Surface: Rgb(0x2F2F2F),
        Header: Rgb(0x383838),
        Alternate: Rgb(0x2B2B2B),
        Text: Rgb(0xEDEDED),
        Muted: Rgb(0xA6A6A6),
        Border: Rgb(0x4A4A4A),
        Accent: Rgb(0x2B88D8),
        AccentHover: Rgb(0x3D97E3),
        Hover: Rgb(0x404040),
        Problem: Rgb(0xF1707B),
        Success: Rgb(0x6CCB5F),
        Caption: Rgb(0x262626));

    /// <summary>The theme EPLAN currently uses (read anew for every window, so a theme change applies at once).</summary>
    public static Theme Current => IsEplanDark() ? s_dark : s_light;

    /// <summary>A frozen brush of <paramref name="color"/>.</summary>
    public static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>The control styles in this theme (buttons, text boxes, check boxes, data grid).</summary>
    public ResourceDictionary Styles()
    {
        var xaml = StyleTemplate;
        foreach (var (name, color) in new[]
        {
            ("Window", Window), ("Surface", Surface), ("Header", Header), ("Alternate", Alternate), ("Text", Text),
            ("Muted", Muted), ("Border", Border), ("Accent", Accent), ("AccentHover", AccentHover), ("Hover", Hover),
        })
        {
            xaml = xaml.Replace("{" + name + "}", color.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        return (ResourceDictionary)XamlReader.Parse(xaml);
    }

    private static Color Rgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    private static bool IsEplanDark()
    {
        try
        {
            return Eplan.EplSDK.WPF.ThemeChangeProvider.isApplicationInDarkTheme();
        }
        catch (Exception)
        {
            // The WPF SDK is internal to EPLAN; without it the light theme is the safe default.
            return false;
        }
    }

    private const string StyleTemplate = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Style TargetType="Button">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Background" Value="{Surface}" />
            <Setter Property="BorderBrush" Value="{Border}" />
            <Setter Property="BorderThickness" Value="1" />
            <Setter Property="Padding" Value="16,5" />
            <Setter Property="MinWidth" Value="96" />
            <Setter Property="Cursor" Value="Hand" />
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Button">
                  <Border x:Name="Frame" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                          BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="3" Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="Frame" Property="Background" Value="{Hover}" />
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter Property="Opacity" Value="0.45" />
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <Style x:Key="PrimaryButton" TargetType="Button" BasedOn="{StaticResource {x:Type Button}}">
            <Setter Property="Foreground" Value="#FFFFFF" />
            <Setter Property="Background" Value="{Accent}" />
            <Setter Property="BorderBrush" Value="{Accent}" />
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Button">
                  <Border x:Name="Frame" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                          BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="3" Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="Frame" Property="Background" Value="{AccentHover}" />
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter Property="Opacity" Value="0.45" />
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <Style TargetType="TextBox">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Background" Value="{Surface}" />
            <Setter Property="BorderBrush" Value="{Border}" />
            <Setter Property="CaretBrush" Value="{Text}" />
            <Setter Property="Padding" Value="4,3" />
            <Setter Property="VerticalContentAlignment" Value="Center" />
          </Style>

          <!-- Own templates: Windows' default check box and radio button are drawn white, which reads inverted on the
               dark theme (the chosen option looks empty). -->
          <Style TargetType="CheckBox">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Cursor" Value="Hand" />
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="CheckBox">
                  <StackPanel Orientation="Horizontal" Background="Transparent">
                    <Border x:Name="Box" Width="15" Height="15" CornerRadius="2" BorderThickness="1.5"
                            BorderBrush="{Muted}" Background="{Surface}" VerticalAlignment="Center">
                      <Path x:Name="Mark" Data="M2.5,7 L5.5,10 L11,3.5" Stroke="#FFFFFF" StrokeThickness="2"
                            StrokeStartLineCap="Round" StrokeEndLineCap="Round" Visibility="Collapsed" />
                    </Border>
                    <ContentPresenter Margin="7,0,0,0" VerticalAlignment="Center" />
                  </StackPanel>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="Box" Property="BorderBrush" Value="{Accent}" />
                    </Trigger>
                    <Trigger Property="IsChecked" Value="True">
                      <Setter TargetName="Box" Property="Background" Value="{Accent}" />
                      <Setter TargetName="Box" Property="BorderBrush" Value="{Accent}" />
                      <Setter TargetName="Mark" Property="Visibility" Value="Visible" />
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter Property="Opacity" Value="0.45" />
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <Style TargetType="RadioButton">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Cursor" Value="Hand" />
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="RadioButton">
                  <StackPanel Orientation="Horizontal" Background="Transparent">
                    <Grid Width="15" Height="15" VerticalAlignment="Center">
                      <Ellipse x:Name="Ring" Stroke="{Muted}" StrokeThickness="1.5" Fill="{Surface}" />
                      <Ellipse x:Name="Dot" Width="7" Height="7" Fill="{Accent}" Visibility="Collapsed" />
                    </Grid>
                    <ContentPresenter Margin="7,0,0,0" VerticalAlignment="Center" />
                  </StackPanel>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                      <Setter TargetName="Ring" Property="Stroke" Value="{Accent}" />
                    </Trigger>
                    <Trigger Property="IsChecked" Value="True">
                      <Setter TargetName="Ring" Property="Stroke" Value="{Accent}" />
                      <Setter TargetName="Dot" Property="Visibility" Value="Visible" />
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter Property="Opacity" Value="0.45" />
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>

          <Style TargetType="TextBlock">
            <Setter Property="Foreground" Value="{Text}" />
          </Style>

          <Style TargetType="DataGridColumnHeader">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Background" Value="{Header}" />
            <Setter Property="BorderBrush" Value="{Border}" />
            <Setter Property="BorderThickness" Value="0,0,1,1" />
            <Setter Property="Padding" Value="6,4" />
            <Setter Property="FontWeight" Value="SemiBold" />
          </Style>

          <Style TargetType="DataGridCell">
            <Setter Property="BorderThickness" Value="0" />
            <Setter Property="Padding" Value="6,3" />
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="DataGridCell">
                  <Border Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
                    <ContentPresenter VerticalAlignment="Center" />
                  </Border>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
            <Style.Triggers>
              <Trigger Property="IsSelected" Value="True">
                <Setter Property="Background" Value="{Accent}" />
                <Setter Property="Foreground" Value="#FFFFFF" />
              </Trigger>
            </Style.Triggers>
          </Style>

          <Style TargetType="DataGrid">
            <Setter Property="Foreground" Value="{Text}" />
            <Setter Property="Background" Value="{Surface}" />
            <Setter Property="RowBackground" Value="{Surface}" />
            <Setter Property="AlternatingRowBackground" Value="{Alternate}" />
            <Setter Property="BorderBrush" Value="{Border}" />
            <Setter Property="HorizontalGridLinesBrush" Value="{Border}" />
            <Setter Property="VerticalGridLinesBrush" Value="{Border}" />
            <Setter Property="GridLinesVisibility" Value="Horizontal" />
            <Setter Property="HeadersVisibility" Value="Column" />
          </Style>
        </ResourceDictionary>
        """;
}
