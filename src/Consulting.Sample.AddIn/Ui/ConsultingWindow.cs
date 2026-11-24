using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>
/// Base of the add-in's windows: owned by EPLAN's main window (centred on it, never behind it, not in the task bar),
/// in EPLAN's light or dark theme including the title bar, closed with Escape. Every window of the add-in derives from
/// it and builds its content in code with the helpers below.
/// </summary>
/// <remarks>
/// Show the windows modally (<see cref="Window.ShowDialog"/>) from a command. A modeless window (<see cref="Window.Show"/>)
/// outlives the action that opened it: it then needs a <c>LockingStep</c> around every EPLAN access, and EPLAN does not
/// close while it is open (see docs\03-eplan-api.md).
/// </remarks>
internal abstract class ConsultingWindow : Window
{
    /// <summary>Creates the window in the current theme.</summary>
    /// <param name="title">The localised window title.</param>
    protected ConsultingWindow(string title)
    {
        Theme = Theme.Current;
        Title = title;
        Resources.MergedDictionaries.Add(Theme.Styles());
        Background = Theme.Brush(Theme.Window);
        Foreground = Theme.Brush(Theme.Text);
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 12.5;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        NativeWindow.OwnByEplan(this);
        SourceInitialized += (_, _) =>
        {
            if (Theme.Dark)
            {
                NativeWindow.ApplyDarkTitleBar(this, Theme.Caption);
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }

    /// <summary>The theme the window was created in.</summary>
    protected Theme Theme { get; }

    /// <summary>A text block in the theme.</summary>
    protected TextBlock Label(string text, double size = 12.5, bool bold = false, bool muted = false) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = Theme.Brush(muted ? Theme.Muted : Theme.Text),
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>A button; the primary one carries the accent colour and reacts to Enter.</summary>
    protected Button Button(string text, RoutedEventHandler click, bool primary = false)
    {
        var button = new Button { Content = text, Margin = new Thickness(8, 0, 0, 0), IsDefault = primary };
        if (primary)
        {
            button.Style = (Style)Resources["PrimaryButton"];
        }

        button.Click += click;
        return button;
    }
}
