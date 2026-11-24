using System.Diagnostics;
using Consulting.Sample.AddIn.Actions;
using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.Core.Configuration;
using Consulting.Sample.Core.PageDescriptions;
using Eplan.EplApi.DataModel;

namespace Consulting.Sample.AddIn.PageDescriptions;

/// <summary>Which pages a command processes.</summary>
internal enum CleanupScope
{
    /// <summary>Every page of the selected project.</summary>
    Project,

    /// <summary>The pages selected in the page navigator.</summary>
    Selection,
}

/// <summary>
/// The example function of the template: cleans up the page descriptions of a project (superfluous spaces, optionally
/// line breaks). It shows the flow every function follows: read → plan (Core) → preview or write → log → report.
/// </summary>
internal static class CleanupCommand
{
    /// <summary>Plans the clean-up and writes it (or, with <paramref name="preview"/>, only shows what would change).</summary>
    /// <exception cref="ConsultingException">A condition the user can resolve (no project, read-only, no selection …).</exception>
    public static void Run(CleanupScope scope, bool preview, ReportMode report)
    {
        var settings = AddInSettings.Load();
        var options = settings.ToCleanupOptions();

        // A preview may look at a read-only project; writing needs a project opened for writing.
        var project = preview ? EplanSession.CurrentProject() : EplanSession.CurrentProjectForWriting();
        var language = EplanSession.LanguageCode(EplanSession.GuiLanguage());

        var timer = Stopwatch.StartNew();
        var pages = ProjectPages.Read(project);
        var selected = scope == CleanupScope.Selection ? EplanSession.SelectedPageIds(project) : null;
        var plan = CleanupPlanner.Plan(pages.Snapshots, options, language, selected);
        var context = new CleanupContext(project.ProjectName, scope);

        if (preview)
        {
            Log.Info($"Preview in '{project.ProjectName}' ({scope}): {plan.Summary()}");
            if (CleanupReportWindow.ShowPreview(plan, context))
            {
                // "Apply" in the preview: run again for real, with the project as it is now.
                Run(scope, preview: false, report);
            }

            return;
        }

        var result = plan.Pending.Count == 0 ? plan : DescriptionWriter.Apply(plan, pages, options);
        LogResult(project, scope, settings, result, timer.Elapsed);

        if (report == ReportMode.Always || (report == ReportMode.Problems && result.HasProblems))
        {
            CleanupReportWindow.ShowResult(result, context);
        }
    }

    // One line per run, and one line per page that needs attention, so a user's report can be traced in the log.
    private static void LogResult(Project project, CleanupScope scope, ConsultingSettings settings, CleanupPlan result, TimeSpan elapsed)
    {
        Log.Info($"Clean-up in '{project.ProjectName}' ({scope}, {settings}) in {elapsed.TotalMilliseconds:0} ms: {result.Summary()}");
        foreach (var page in result.Pages.Where(p => p.IsProblem))
        {
            Log.Warn($"  {page.Page.FullName}: {page.OutcomeLabel} — {page.Message}");
        }
    }
}
