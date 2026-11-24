using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.Core.Tests.PageDescriptions;

public sealed class CleanupPlannerTests
{
    private static readonly CleanupOptions s_defaults = new();

    public CleanupPlannerTests() => Text.Use("en_US");

    private static PageSnapshot Page(string id, string description, bool writeProtected = false) =>
        new(id, "/" + id, description, writeProtected);

    [Fact]
    public void A_page_with_superfluous_spaces_is_planned_with_every_language_cleaned()
    {
        var plan = CleanupPlanner.Plan([Page("1", "de_DE@ Motor  Steuerung;en_US@Motor control ;")], s_defaults, "de_DE");

        var page = Assert.Single(plan.Pending);
        Assert.Equal(CleanupOutcome.Pending, page.Outcome);
        Assert.Equal(["de_DE", "en_US"], page.Languages);
        Assert.Equal(" Motor  Steuerung", page.Before);
        Assert.Equal("Motor Steuerung", page.After);
        Assert.Equal("de_DE@Motor Steuerung;en_US@Motor control;", page.NewStoredDescription);
    }

    [Fact]
    public void Before_and_after_show_the_first_changed_language_when_the_GUI_language_is_clean()
    {
        var page = CleanupPlanner.Plan([Page("1", "de_DE@Steuerung;en_US@Motor  control;")], s_defaults, "de_DE").Pages[0];

        Assert.Equal(["en_US"], page.Languages);
        Assert.Equal("Motor  control", page.Before);
        Assert.Equal("Motor control", page.After);
    }

    [Fact]
    public void A_clean_page_is_unchanged_and_not_reported()
    {
        var plan = CleanupPlanner.Plan([Page("1", "de_DE@Steuerung;en_US@Control;")], s_defaults, "en_US");

        var page = Assert.Single(plan.Pages);
        Assert.Equal(CleanupOutcome.Unchanged, page.Outcome);
        Assert.Equal("Control", page.Before);
        Assert.Null(page.NewStoredDescription);
        Assert.Empty(plan.Pending);
        Assert.Empty(plan.Reported);
    }

    [Fact]
    public void A_page_without_description_is_unchanged() =>
        Assert.Equal(CleanupOutcome.Unchanged, CleanupPlanner.Plan([Page("1", string.Empty)], s_defaults, "de_DE").Pages[0].Outcome);

    [Fact]
    public void A_write_protected_page_is_reported_but_never_planned_for_writing()
    {
        var plan = CleanupPlanner.Plan([Page("1", "de_DE@ Motor;", writeProtected: true)], s_defaults, "de_DE");

        var page = Assert.Single(plan.Reported);
        Assert.Equal(CleanupOutcome.WriteProtected, page.Outcome);
        Assert.True(page.IsProblem);
        Assert.Null(page.NewStoredDescription);
        Assert.NotNull(page.Message);
        Assert.Empty(plan.Pending);
        Assert.True(plan.HasProblems);
    }

    [Fact]
    public void A_clean_write_protected_page_is_no_problem() =>
        Assert.False(CleanupPlanner.Plan([Page("1", "de_DE@Motor;", writeProtected: true)], s_defaults, "de_DE").HasProblems);

    [Fact]
    public void A_text_of_only_spaces_is_removed_instead_of_stored_empty()
    {
        var page = CleanupPlanner.Plan([Page("1", "de_DE@   ;en_US@Control;")], s_defaults, "de_DE").Pending[0];

        Assert.Equal("en_US@Control;", page.NewStoredDescription);
    }

    [Fact]
    public void A_description_of_only_spaces_becomes_empty() =>
        Assert.Equal(string.Empty, CleanupPlanner.Plan([Page("1", "??_??@  ;")], s_defaults, "de_DE").Pending[0].NewStoredDescription);

    [Fact]
    public void Only_the_selected_pages_are_planned()
    {
        var pages = new[] { Page("1", "de_DE@ A;"), Page("2", "de_DE@ B;"), Page("3", "de_DE@ C;") };

        var plan = CleanupPlanner.Plan(pages, s_defaults, "de_DE", new HashSet<string> { "1", "3" });

        Assert.Equal(["1", "3"], plan.Pages.Select(p => p.Page.Id));
    }

    [Fact]
    public void The_pages_keep_the_project_order()
    {
        var pages = new[] { Page("b", "de_DE@ B;"), Page("a", "de_DE@A;"), Page("c", "de_DE@ C;") };

        Assert.Equal(["b", "a", "c"], CleanupPlanner.Plan(pages, s_defaults, "de_DE").Pages.Select(p => p.Page.Id));
    }

    [Fact]
    public void The_summary_counts_every_outcome_that_occurs()
    {
        var pages = new[] { Page("1", "de_DE@ A;"), Page("2", "de_DE@ B;"), Page("3", "de_DE@C;"), Page("4", "de_DE@ D;", writeProtected: true) };

        var summary = CleanupPlanner.Plan(pages, s_defaults, "de_DE").Summary();

        Assert.Equal("Pages: 2 to clean up · 1 write-protected · 1 already clean", summary);
    }

    [Fact]
    public void The_summary_is_localised()
    {
        Text.Use("de_DE");
        try
        {
            Assert.Equal("Seiten: 1 zu bereinigen", CleanupPlanner.Plan([Page("1", "de_DE@ A;")], s_defaults, "de_DE").Summary());
        }
        finally
        {
            Text.Use("en_US");
        }
    }

    [Fact]
    public void An_empty_scope_says_so() =>
        Assert.Equal("There are no pages in scope.", new CleanupPlan([]).Summary());

    [Theory]
    [InlineData("de_DE@Motor;en_US@Motor;", false)]
    [InlineData("de_DE@Motor;en_US@Motor ;", true)]
    [InlineData("", false)]
    public void NeedsCleanup_checks_every_language(string stored, bool expected) =>
        Assert.Equal(expected, CleanupPlanner.NeedsCleanup(stored, s_defaults));
}
