using System.Windows;
using System.Windows.Controls;
using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.Core;
using Consulting.Sample.Core.Configuration;
using Consulting.Sample.Core.Localization;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>
/// The user's settings: which rules the clean-up of page descriptions applies. A new setting gets a property in
/// <see cref="ConsultingSettings"/> (with its default and validation there) and a control here.
/// </summary>
internal sealed class SettingsWindow : ConsultingWindow
{
    private readonly CheckBox _trimEnds;
    private readonly CheckBox _collapseSpaces;
    private readonly CheckBox _joinLines;
    private readonly TextBlock _problems;

    private SettingsWindow(ConsultingSettings settings)
        : base(Text.T($"{AddInInfo.RibbonTabName} – Settings", $"{AddInInfo.RibbonTabName} – Einstellungen"))
    {
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;

        var form = new StackPanel { Margin = new Thickness(20, 16, 20, 18) };

        form.Children.Add(Heading(Text.T("Clean up page descriptions", "Seitenbeschreibungen bereinigen")));
        form.Children.Add(Explanation(Text.T(
            "Which superfluous characters the clean-up removes. Every language of a description is cleaned.",
            "Welche überflüssigen Zeichen die Bereinigung entfernt. Jede Sprache einer Beschreibung wird bereinigt.")));

        _trimEnds = Option(
            Text.T("Remove spaces at the start and end", "Leerzeichen am Anfang und Ende entfernen"),
            Text.T("Also at the start and end of every line.", "Auch am Anfang und Ende jeder Zeile."),
            form);
        _collapseSpaces = Option(
            Text.T("Replace several spaces with one", "Mehrere Leerzeichen durch eines ersetzen"),
            Text.T("Tabs count as spaces.", "Tabulatoren zählen als Leerzeichen."),
            form);
        _joinLines = Option(
            Text.T("Join lines", "Zeilen zusammenführen"),
            Text.T("Replaces line breaks with a space, so every description is one line.", "Ersetzt Zeilenumbrüche durch ein Leerzeichen, sodass jede Beschreibung einzeilig ist."),
            form);

        _problems = Label(string.Empty);
        _problems.Foreground = Theme.Brush(Theme.Problem);
        _problems.Margin = new Thickness(0, 12, 0, 0);
        _problems.Visibility = Visibility.Collapsed;
        form.Children.Add(_problems);

        var buttons = new DockPanel { Margin = new Thickness(0, 18, 0, 0), LastChildFill = false };
        var defaults = Button(Text.T("Defaults", "Standard"), (_, _) => Fill(new ConsultingSettings()));
        defaults.Margin = new Thickness(0);
        DockPanel.SetDock(defaults, Dock.Left);
        buttons.Children.Add(defaults);
        var cancel = Button(Text.T("Cancel", "Abbrechen"), (_, _) => Close());
        cancel.IsCancel = true;
        DockPanel.SetDock(cancel, Dock.Right);
        buttons.Children.Add(cancel);
        var save = Button("OK", (_, _) => Save(), primary: true);
        DockPanel.SetDock(save, Dock.Right);
        buttons.Children.Add(save);
        form.Children.Add(buttons);

        Content = form;
        Fill(settings);
    }

    /// <summary>Shows the settings of the current user; saves them when confirmed. Returns whether they were saved.</summary>
    public static bool Edit() => new SettingsWindow(AddInSettings.Load()).ShowDialog() == true;

    private void Save()
    {
        var settings = new ConsultingSettings
        {
            TrimEnds = _trimEnds.IsChecked == true,
            CollapseSpaces = _collapseSpaces.IsChecked == true,
            JoinLines = _joinLines.IsChecked == true,
        };

        // Invalid settings are never saved: the window stays open and says what is wrong.
        var problems = settings.Validate();
        if (problems.Count > 0)
        {
            _problems.Text = string.Join(Environment.NewLine, problems);
            _problems.Visibility = Visibility.Visible;
            return;
        }

        AddInSettings.Store.Save(settings);
        Log.Info($"Settings saved: {settings}");
        DialogResult = true;
    }

    private void Fill(ConsultingSettings settings)
    {
        _trimEnds.IsChecked = settings.TrimEnds;
        _collapseSpaces.IsChecked = settings.CollapseSpaces;
        _joinLines.IsChecked = settings.JoinLines;
        _problems.Visibility = Visibility.Collapsed;
    }

    // A check box with an explanation below it, added to the form.
    private CheckBox Option(string text, string explanation, Panel form)
    {
        var option = new CheckBox { Content = text, Margin = new Thickness(0, 10, 0, 0) };
        form.Children.Add(option);
        form.Children.Add(Explanation(explanation, left: 22));
        return option;
    }

    private TextBlock Heading(string text)
    {
        var heading = Label(text, size: 13.5, bold: true);
        heading.Margin = new Thickness(0, 0, 0, 2);
        return heading;
    }

    private TextBlock Explanation(string text, double left = 0)
    {
        var explanation = Label(text, muted: true);
        explanation.Margin = new Thickness(left, 2, 0, 4);
        return explanation;
    }
}
