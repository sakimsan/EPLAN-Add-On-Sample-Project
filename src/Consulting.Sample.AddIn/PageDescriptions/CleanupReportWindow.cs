using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Consulting.Sample.AddIn.Ui;
using Consulting.Sample.Core;
using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.AddIn.PageDescriptions;

/// <summary>What the report is about: project and scope.</summary>
internal sealed record CleanupContext(string Project, CleanupScope Scope);

/// <summary>
/// Shows what the clean-up will do (preview, with the button to apply it) or did (result): a summary line, a hint what
/// to do next and one row per page that changes or needs attention, with its description before and after.
/// </summary>
internal sealed class CleanupReportWindow : ConsultingWindow
{
    private readonly CleanupPlan _plan;
    private readonly bool _preview;
    private readonly DataGrid _grid;
    private readonly List<Row> _rows;

    private CleanupReportWindow(CleanupPlan plan, CleanupContext context, bool preview)
        : base(preview
            ? Text.T($"{AddInInfo.RibbonTabName} – Preview: clean up page descriptions", $"{AddInInfo.RibbonTabName} – Vorschau: Seitenbeschreibungen bereinigen")
            : Text.T($"{AddInInfo.RibbonTabName} – Page descriptions cleaned up", $"{AddInInfo.RibbonTabName} – Seitenbeschreibungen bereinigt"))
    {
        _plan = plan;
        _preview = preview;
        _rows = plan.Reported.Select(p => new Row(p, Theme)).ToList();
        Width = 1050;
        Height = 560;
        MinWidth = 720;
        MinHeight = 320;

        var layout = new DockPanel { Margin = new Thickness(18, 14, 18, 16), LastChildFill = true };

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(Label(Text.T($"Project: {context.Project}", $"Projekt: {context.Project}"), bold: true, size: 14));
        header.Children.Add(Label(
            Text.T("Scope: ", "Bereich: ")
                + (context.Scope == CleanupScope.Selection ? Text.T("selected pages", "markierte Seiten") : Text.T("whole project", "ganzes Projekt")),
            muted: true));
        var summary = Label(plan.Summary(), bold: true);
        summary.Margin = new Thickness(0, 10, 0, 0);
        summary.Foreground = Theme.Brush(plan.HasProblems ? Theme.Problem : Theme.Text);
        header.Children.Add(summary);
        var hint = Label(Hint(), muted: true);
        hint.Margin = new Thickness(0, 4, 0, 0);
        header.Children.Add(hint);
        DockPanel.SetDock(header, Dock.Top);
        layout.Children.Add(header);

        var buttons = Buttons();
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(buttons);

        _grid = Grid();
        layout.Children.Add(_grid);
        Content = layout;
    }

    /// <summary>Shows the preview; returns whether the user chose to apply it.</summary>
    public static bool ShowPreview(CleanupPlan plan, CleanupContext context) =>
        new CleanupReportWindow(plan, context, preview: true).ShowDialog() == true;

    /// <summary>Shows the result of an applied clean-up.</summary>
    public static void ShowResult(CleanupPlan plan, CleanupContext context) =>
        new CleanupReportWindow(plan, context, preview: false).ShowDialog();

    private string Hint()
    {
        if (_rows.Count == 0)
        {
            return Text.T("Every page description in scope is already clean.", "Jede Seitenbeschreibung im Bereich ist bereits sauber.");
        }

        if (_preview)
        {
            return _plan.Pending.Count == 0
                ? Text.T("There is nothing to clean up.", "Es gibt nichts zu bereinigen.")
                : Text.T(
                    "Nothing has been changed yet. 'Apply' writes the cleaned descriptions; pages with problems are left unchanged.",
                    "Noch wurde nichts geändert. „Übernehmen“ schreibt die bereinigten Beschreibungen; Seiten mit Problemen bleiben unverändert.");
        }

        return _plan.Count(CleanupOutcome.Changed) > 0
            ? Text.T(
                "Edit > Undo (Ctrl+Z) reverts the whole run in one step.",
                "Bearbeiten > Rückgängig (Strg+Z) nimmt den gesamten Lauf in einem Schritt zurück.")
            : Text.T("No page description was changed.", "Es wurde keine Seitenbeschreibung geändert.");
    }

    private DataGrid Grid()
    {
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Extended,
            ItemsSource = _rows,
            BorderThickness = new Thickness(1),
        };

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = Text.T("Status", "Status"),
            Binding = new Binding(nameof(Row.Status)),
            Width = new DataGridLength(130),
            ElementStyle = new Style(typeof(TextBlock))
            {
                Setters =
                {
                    new Setter(TextBlock.ForegroundProperty, new Binding(nameof(Row.StatusBrush))),
                    new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold),
                },
            },
        });
        grid.Columns.Add(Column(Text.T("Page", "Seite"), nameof(Row.Page), 120));
        grid.Columns.Add(Column(Text.T("Languages", "Sprachen"), nameof(Row.Languages), 100));

        // Before and after in a fixed-width font: double spaces and the « » around the text are visible there.
        grid.Columns.Add(Column(Text.T("Before", "Vorher"), nameof(Row.Before), 230, monospace: true));
        grid.Columns.Add(Column(Text.T("After", "Nachher"), nameof(Row.After), 230, monospace: true));

        // The note takes the remaining width, but never less than a readable column.
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = Text.T("Note", "Hinweis"),
            Binding = new Binding(nameof(Row.Note)),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            MinWidth = 200,
            ElementStyle = new Style(typeof(TextBlock)) { Setters = { new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap) } },
        });

        return grid;
    }

    private static DataGridTextColumn Column(string header, string property, double width, bool monospace = false)
    {
        var column = new DataGridTextColumn { Header = header, Binding = new Binding(property), Width = new DataGridLength(width) };
        if (monospace)
        {
            column.FontFamily = new FontFamily("Consolas");
        }

        return column;
    }

    private DockPanel Buttons()
    {
        var panel = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };

        var problemsOnly = new CheckBox
        {
            Content = Text.T("Show problems only", "Nur Probleme anzeigen"),
            IsEnabled = _plan.HasProblems,
            Margin = new Thickness(0, 0, 16, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        problemsOnly.Click += (_, _) => _grid.ItemsSource = problemsOnly.IsChecked == true ? _rows.Where(r => r.IsProblem).ToList() : _rows;
        DockPanel.SetDock(problemsOnly, Dock.Left);
        panel.Children.Add(problemsOnly);

        var copy = Button(Text.T("Copy", "Kopieren"), (_, _) => CopyToClipboard());
        copy.Margin = new Thickness(0);
        copy.ToolTip = Text.T("Copies the table as tab-separated text (e.g. for Excel or an e-mail).", "Kopiert die Tabelle als tabulatorgetrennten Text (z. B. für Excel oder eine E-Mail).");
        copy.IsEnabled = _rows.Count > 0;
        DockPanel.SetDock(copy, Dock.Left);
        panel.Children.Add(copy);

        var close = Button(_preview ? Text.T("Cancel", "Abbrechen") : Text.T("Close", "Schließen"), (_, _) => Close(), primary: !_preview);
        close.IsCancel = true;
        DockPanel.SetDock(close, Dock.Right);
        panel.Children.Add(close);

        if (_preview)
        {
            var apply = Button(Text.T("Apply", "Übernehmen"), (_, _) => DialogResult = true, primary: true);
            apply.IsEnabled = _plan.Pending.Count > 0;
            DockPanel.SetDock(apply, Dock.Right);
            panel.Children.Add(apply);
        }

        return panel;
    }

    private void CopyToClipboard()
    {
        var text = new StringBuilder();
        text.AppendJoin('\t', _grid.Columns.Select(c => c.Header)).AppendLine();
        foreach (var row in _rows)
        {
            text.AppendJoin('\t', row.Status, row.Page, row.Languages, row.Before, row.After, row.Note).AppendLine();
        }

        try
        {
            Clipboard.SetText(text.ToString());
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another application holds the clipboard; copying is a convenience, the window stays open.
        }
    }

    /// <summary>One row of the table (public for WPF data binding).</summary>
    public sealed class Row(PageCleanup cleanup, Theme theme)
    {
        /// <summary>Localised outcome.</summary>
        public string Status { get; } = cleanup.OutcomeLabel;

        /// <summary>Colour of the outcome: problems red, changes green.</summary>
        public Brush StatusBrush { get; } = Theme.Brush(
            cleanup.IsProblem ? theme.Problem
            : cleanup.Outcome is CleanupOutcome.Changed or CleanupOutcome.Pending ? theme.Success
            : theme.Muted);

        /// <summary>Full page name.</summary>
        public string Page { get; } = cleanup.Page.FullName;

        /// <summary>The languages whose text changes.</summary>
        public string Languages { get; } = string.Join(", ", cleanup.Languages);

        /// <summary>The description before, with its invisible characters made visible.</summary>
        public string Before { get; } = DescriptionCleaner.Visible(cleanup.Before);

        /// <summary>The description after, with its invisible characters made visible.</summary>
        public string After { get; } = DescriptionCleaner.Visible(cleanup.After);

        /// <summary>Why the page was not changed, if it was not.</summary>
        public string Note { get; } = cleanup.Message ?? string.Empty;

        /// <summary>Whether the page needs attention.</summary>
        public bool IsProblem { get; } = cleanup.IsProblem;
    }
}
