using Consulting.Sample.Core.Localization;
using Eplan.EplApi.Base;
using Eplan.EplApi.DataModel;
using Eplan.EplApi.HEServices;

namespace Consulting.Sample.AddIn;

/// <summary>
/// What a command reads from the running EPLAN before it starts: the project it works on, the pages selected in the
/// page navigator and the GUI language. Every function uses these instead of its own variant, so all commands pick the
/// project the same way.
/// </summary>
internal static class EplanSession
{
    /// <summary>
    /// The project selected in the page navigator (EPLAN asks which one when several are selected).
    /// </summary>
    /// <exception cref="ConsultingException">No project is open or selected.</exception>
    public static Project CurrentProject()
    {
        var selection = new SelectionSet { LockSelectionByDefault = false };
        return selection.GetCurrentProject(true)
            ?? throw new ConsultingException(Text.T(
                "No project is selected. Open a project and select it in the page navigator.",
                "Es ist kein Projekt ausgewählt. Öffnen Sie ein Projekt und markieren Sie es im Seitennavigator."));
    }

    /// <summary>
    /// The project selected in the page navigator, opened for writing.
    /// </summary>
    /// <exception cref="ConsultingException">No project is selected, or it is opened read-only.</exception>
    public static Project CurrentProjectForWriting()
    {
        var project = CurrentProject();
        return !project.IsReadOnly
            ? project
            : throw new ConsultingException(Text.T(
                $"The project '{project.ProjectName}' is opened read-only. Close it and open it again without write protection.",
                $"Das Projekt „{project.ProjectName}“ ist schreibgeschützt geöffnet. Schließen Sie es und öffnen Sie es ohne Schreibschutz erneut."));
    }

    /// <summary>
    /// The ids (<see cref="PageId"/>) of the pages selected in the page navigator, or of the page open in the editor,
    /// that belong to <paramref name="project"/>.
    /// </summary>
    /// <exception cref="ConsultingException">No page of the project is selected.</exception>
    public static HashSet<string> SelectedPageIds(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var selection = new SelectionSet { LockSelectionByDefault = false };
        var ids = (selection.GetSelectedPages() ?? [])
            .Where(page => string.Equals(page.Project.ProjectLinkFilePath, project.ProjectLinkFilePath, StringComparison.OrdinalIgnoreCase))
            .Select(PageId)
            .ToHashSet(StringComparer.Ordinal);

        return ids.Count > 0
            ? ids
            : throw new ConsultingException(Text.T(
                "No pages are selected. Select the pages in the page navigator, or run the command for the whole project.",
                "Es sind keine Seiten markiert. Markieren Sie die Seiten im Seitennavigator oder starten Sie den Befehl für das ganze Projekt."));
    }

    /// <summary>EPLAN's own string identifier of a page (database and object id), stable while the page exists.</summary>
    public static string PageId(Page page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.ToStringIdentifier();
    }

    /// <summary>EPLAN's GUI language; English when it cannot be read.</summary>
    public static ISOCode.Language GuiLanguage()
    {
        try
        {
            using var languages = new Languages();
            return languages.GuiLanguage.GetNumber();
        }
        catch (Exception)
        {
            return ISOCode.Language.L_en_US;
        }
    }

    /// <summary>EPLAN's language code (<c>de_DE</c>) of a language enum value (<c>L_de_DE</c>).</summary>
    public static string LanguageCode(ISOCode.Language language)
    {
        var name = language.ToString();
        return name.StartsWith("L_", StringComparison.Ordinal) ? name[2..] : name;
    }
}
