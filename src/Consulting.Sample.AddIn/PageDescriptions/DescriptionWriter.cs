using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.PageDescriptions;
using Eplan.EplApi.Base;
using Eplan.EplApi.DataModel;

namespace Consulting.Sample.AddIn.PageDescriptions;

/// <summary>Writes the cleaned descriptions of a <see cref="CleanupPlan"/> into the project.</summary>
/// <remarks>
/// <para>This is the pattern for every function that changes a project:</para>
/// <list type="number">
/// <item>The whole run is <b>one undo step</b> (<see cref="UndoManager"/>), so one Ctrl+Z restores the project.</item>
/// <item>Every page is written in <b>its own transaction</b> (<see cref="SafetyPoint"/>): a page EPLAN refuses is rolled
/// back alone, the others are kept.</item>
/// <item>Every write is <b>verified</b> by reading the value back; only then is the transaction committed.</item>
/// <item>A <b>progress bar</b> with a cancel button shows what happens; pages after a cancel stay unchanged.</item>
/// </list>
/// </remarks>
internal static class DescriptionWriter
{
    /// <summary>Writes the pending pages of <paramref name="plan"/>; returns the plan with the outcome of every page.</summary>
    public static CleanupPlan Apply(CleanupPlan plan, ProjectPages pages, CleanupOptions options)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(pages);

        var results = plan.Pages.ToList();
        var pending = Enumerable.Range(0, results.Count).Where(i => results[i].Outcome == CleanupOutcome.Pending).ToList();
        if (pending.Count == 0)
        {
            return plan;
        }

        using var undoManager = new UndoManager();
        using var undo = undoManager.CreateUndoStep();
        undo.SetUndoDescription(Text.T("Clean up page descriptions", "Seitenbeschreibungen bereinigen"));

        using var progress = new Progress("SimpleProgress");
        try
        {
            progress.SetAllowCancel(true);
            progress.BeginPart(100, string.Empty);
            progress.SetTitle(Text.T("Cleaning up page descriptions", "Seitenbeschreibungen werden bereinigt"));
            progress.SetNeededSteps(pending.Count);
            progress.ShowImmediately();

            foreach (var index in pending)
            {
                if (progress.Canceled())
                {
                    break;
                }

                var cleanup = results[index];
                progress.SetActionText(cleanup.Page.FullName);
                results[index] = Write(pages[cleanup.Page.Id], cleanup, options);
                progress.Step(1);
            }
        }
        finally
        {
            progress.EndPart(true);
        }

        // Pages the run did not reach (cancelled) are reported as such, never silently left "pending".
        for (var index = 0; index < results.Count; index++)
        {
            if (results[index].Outcome == CleanupOutcome.Pending)
            {
                results[index] = results[index] with
                {
                    Outcome = CleanupOutcome.Failed,
                    Message = Text.T("Cancelled before this page.", "Vor dieser Seite abgebrochen."),
                };
            }
        }

        return new CleanupPlan(results);
    }

    // Writes one page in its own transaction and verifies it; the outcome of the page.
    private static PageCleanup Write(Page page, PageCleanup cleanup, CleanupOptions options)
    {
        using var safety = SafetyPoint.Create();
        try
        {
            using var text = new MultiLangString();
            if (!string.IsNullOrEmpty(cleanup.NewStoredDescription))
            {
                text.SetAsString(cleanup.NewStoredDescription);
            }

            page.Properties.PAGE_NOMINATIOMN = text;
        }
        catch (BaseException ex)
        {
            // Not committed: the safety point rolls the page back when it is disposed.
            return cleanup with
            {
                Outcome = CleanupOutcome.Failed,
                Message = Text.T($"EPLAN refused the new description: {ex.Message}", $"EPLAN hat die neue Beschreibung abgelehnt: {ex.Message}"),
            };
        }

        // Read back what EPLAN stored: only a description that needs no further clean-up counts as written.
        if (CleanupPlanner.NeedsCleanup(ProjectPages.StoredDescription(page), options))
        {
            return cleanup with
            {
                Outcome = CleanupOutcome.Failed,
                Message = Text.T("EPLAN did not store the cleaned description.", "EPLAN hat die bereinigte Beschreibung nicht gespeichert."),
            };
        }

        safety.Commit();
        return cleanup with { Outcome = CleanupOutcome.Changed };
    }
}
