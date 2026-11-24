using Consulting.Sample.Core.Localization;

namespace Consulting.Sample.Core.PageDescriptions;

/// <summary>
/// Decides for every page whether and how its description is cleaned up, before anything in the project changes. The
/// add-in shows the plan as preview or writes its pending pages; either way the decisions are made here, where they are
/// unit-tested.
/// </summary>
public static class CleanupPlanner
{
    /// <summary>Plans the clean-up of <paramref name="pages"/>.</summary>
    /// <param name="pages">All pages of the project, in project order.</param>
    /// <param name="options">The rules to apply.</param>
    /// <param name="displayLanguage">EPLAN's GUI language (e.g. <c>de_DE</c>): its text is shown as before/after when it changes.</param>
    /// <param name="onlyPageIds">When given, only these pages are planned (the pages selected in the page navigator).</param>
    public static CleanupPlan Plan(
        IEnumerable<PageSnapshot> pages,
        CleanupOptions options,
        string displayLanguage,
        IReadOnlySet<string>? onlyPageIds = null)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(options);

        var planned = pages
            .Where(page => onlyPageIds is null || onlyPageIds.Contains(page.Id))
            .Select(page => PlanPage(page, options, displayLanguage))
            .ToArray();
        return new CleanupPlan(planned);
    }

    /// <summary>Whether <paramref name="storedDescription"/> would still change with <paramref name="options"/>.</summary>
    /// <remarks>The add-in uses it after writing a page, to verify that EPLAN really stored the clean text.</remarks>
    public static bool NeedsCleanup(string storedDescription, CleanupOptions options) =>
        MultiLanguageText.Parse(storedDescription).Any(t => DescriptionCleaner.Clean(t.Text, options) != t.Text);

    private static PageCleanup PlanPage(PageSnapshot page, CleanupOptions options, string displayLanguage)
    {
        var texts = MultiLanguageText.Parse(page.StoredDescription);
        var cleaned = texts.Select(t => t with { Text = DescriptionCleaner.Clean(t.Text, options) }).ToArray();
        var changed = texts
            .Zip(cleaned, (before, after) => (before.Language, Changed: before.Text != after.Text))
            .Where(t => t.Changed)
            .Select(t => t.Language)
            .ToArray();

        if (changed.Length == 0)
        {
            var current = MultiLanguageText.Pick(page.StoredDescription, displayLanguage);
            return new PageCleanup(page, CleanupOutcome.Unchanged, [], current, current, null);
        }

        // Shown is the language the user reads, when it changes; otherwise the first language that changes.
        var shown = changed.FirstOrDefault(l => string.Equals(l, displayLanguage, StringComparison.OrdinalIgnoreCase)) ?? changed[0];
        var before = texts.First(t => t.Language == shown).Text;
        var after = cleaned.First(t => t.Language == shown).Text;

        if (page.WriteProtected)
        {
            return new PageCleanup(page, CleanupOutcome.WriteProtected, changed, before, after, null, Text.T(
                "The page is write-protected. Remove the write protection (page properties) to clean it up.",
                "Die Seite ist schreibgeschützt. Heben Sie den Schreibschutz auf (Seiteneigenschaften), um sie zu bereinigen."));
        }

        // A text that is empty after the clean-up (it held only spaces) is removed instead of being stored empty.
        var stored = MultiLanguageText.Format(cleaned.Where(t => t.Text.Length > 0));
        return new PageCleanup(page, CleanupOutcome.Pending, changed, before, after, stored);
    }
}
