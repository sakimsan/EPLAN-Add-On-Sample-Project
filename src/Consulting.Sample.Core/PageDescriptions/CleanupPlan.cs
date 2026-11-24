using Consulting.Sample.Core.Localization;

namespace Consulting.Sample.Core.PageDescriptions;

/// <summary>What happens, or happened, to the description of one page.</summary>
public enum CleanupOutcome
{
    /// <summary>The description will be cleaned up (planned, not yet written).</summary>
    Pending,

    /// <summary>The description was cleaned up.</summary>
    Changed,

    /// <summary>The description is already clean; nothing to do.</summary>
    Unchanged,

    /// <summary>The description needs a clean-up, but the page is write-protected and stays as it is.</summary>
    WriteProtected,

    /// <summary>EPLAN refused the new description, or the run was cancelled before this page.</summary>
    Failed,
}

/// <summary>The clean-up of one page.</summary>
/// <param name="Page">The page as it was read.</param>
/// <param name="Outcome">What happens or happened.</param>
/// <param name="Languages">The languages whose text changes (empty when nothing changes).</param>
/// <param name="Before">The text shown as "before": in the GUI language if it changes, else in the first changed language.</param>
/// <param name="After">The same language's text after the clean-up.</param>
/// <param name="NewStoredDescription">The description to write, in storage form; only for pages that change.</param>
/// <param name="Message">Why the page is not changed, if it is not (localised).</param>
public sealed record PageCleanup(
    PageSnapshot Page,
    CleanupOutcome Outcome,
    IReadOnlyList<string> Languages,
    string Before,
    string After,
    string? NewStoredDescription,
    string? Message = null)
{
    /// <summary>Whether the page needs the user's attention.</summary>
    public bool IsProblem => Outcome is CleanupOutcome.WriteProtected or CleanupOutcome.Failed;

    /// <summary>The localised name of <see cref="Outcome"/>.</summary>
    public string OutcomeLabel => Outcome switch
    {
        CleanupOutcome.Pending => Text.T("To clean up", "Wird bereinigt"),
        CleanupOutcome.Changed => Text.T("Cleaned up", "Bereinigt"),
        CleanupOutcome.Unchanged => Text.T("Already clean", "Bereits sauber"),
        CleanupOutcome.WriteProtected => Text.T("Write-protected", "Schreibgeschützt"),
        _ => Text.T("Failed", "Fehlgeschlagen"),
    };
}

/// <summary>
/// The clean-up of all pages in scope: made by <see cref="CleanupPlanner"/> (outcomes <see cref="CleanupOutcome.Pending"/>,
/// <see cref="CleanupOutcome.Unchanged"/> and <see cref="CleanupOutcome.WriteProtected"/>) and returned by the add-in
/// with the outcome of every written page.
/// </summary>
public sealed class CleanupPlan
{
    /// <summary>Creates the plan from the pages in project order.</summary>
    public CleanupPlan(IReadOnlyList<PageCleanup> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        Pages = pages;
        Pending = pages.Where(p => p.Outcome == CleanupOutcome.Pending).ToArray();
        Reported = pages.Where(p => p.Outcome != CleanupOutcome.Unchanged).ToArray();
    }

    /// <summary>Every page in scope, in project order.</summary>
    public IReadOnlyList<PageCleanup> Pages { get; }

    /// <summary>The pages still to write.</summary>
    public IReadOnlyList<PageCleanup> Pending { get; }

    /// <summary>The pages the report lists: all but the already clean ones.</summary>
    public IReadOnlyList<PageCleanup> Reported { get; }

    /// <summary>Whether a page needs the user's attention.</summary>
    public bool HasProblems => Pages.Any(p => p.IsProblem);

    /// <summary>The number of pages with <paramref name="outcome"/>.</summary>
    public int Count(CleanupOutcome outcome) => Pages.Count(p => p.Outcome == outcome);

    /// <summary>One line for the report and the log, e.g. "Pages: 4 cleaned up · 1 write-protected · 120 already clean".</summary>
    public string Summary()
    {
        if (Pages.Count == 0)
        {
            return Text.T("There are no pages in scope.", "Im Bereich sind keine Seiten.");
        }

        var parts = new[]
        {
            (Outcome: CleanupOutcome.Pending, English: "to clean up", German: "zu bereinigen"),
            (Outcome: CleanupOutcome.Changed, English: "cleaned up", German: "bereinigt"),
            (Outcome: CleanupOutcome.WriteProtected, English: "write-protected", German: "schreibgeschützt"),
            (Outcome: CleanupOutcome.Failed, English: "failed", German: "fehlgeschlagen"),
            (Outcome: CleanupOutcome.Unchanged, English: "already clean", German: "bereits sauber"),
        }
            .Select(p => (Count: Count(p.Outcome), p.English, p.German))
            .Where(p => p.Count > 0)
            .Select(p => $"{p.Count} {Text.T(p.English, p.German)}");

        return Text.T("Pages: ", "Seiten: ") + string.Join(" · ", parts);
    }
}
