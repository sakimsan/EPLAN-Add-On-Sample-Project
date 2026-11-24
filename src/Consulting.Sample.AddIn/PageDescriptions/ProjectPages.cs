using Consulting.Sample.Core.PageDescriptions;
using Eplan.EplApi.DataModel;

namespace Consulting.Sample.AddIn.PageDescriptions;

/// <summary>
/// The pages of a project as the planner sees them (<see cref="PageSnapshot"/>), together with the EPLAN pages to apply
/// the plan to. Reading happens once, before planning; the planner itself never touches EPLAN.
/// </summary>
internal sealed class ProjectPages
{
    private readonly Dictionary<string, Page> _pages;

    private ProjectPages(IReadOnlyList<PageSnapshot> snapshots, Dictionary<string, Page> pages)
    {
        Snapshots = snapshots;
        _pages = pages;
    }

    /// <summary>All pages of the project, in project order.</summary>
    public IReadOnlyList<PageSnapshot> Snapshots { get; }

    /// <summary>The EPLAN page of a snapshot.</summary>
    public Page this[string id] => _pages[id];

    /// <summary>Reads every page of <paramref name="project"/>.</summary>
    public static ProjectPages Read(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var snapshots = new List<PageSnapshot>();
        var pages = new Dictionary<string, Page>(StringComparer.Ordinal);
        foreach (var page in project.Pages)
        {
            var id = EplanSession.PageId(page);
            pages[id] = page;
            snapshots.Add(new PageSnapshot(id, page.Name, StoredDescription(page), page.WriteProtected));
        }

        return new ProjectPages(snapshots, pages);
    }

    /// <summary>
    /// The page description (<c>PAGE_NOMINATIOMN</c>, EPLAN's own spelling) in storage form, with every language:
    /// <c>de_DE@Text;en_US@Text;</c>. Empty when the page has no description.
    /// </summary>
    /// <remarks>
    /// A multi-language property read with <c>ToString()</c> yields only some text, depending on the property; reading
    /// it as <c>MultiLangString</c> is the reliable way to get every language.
    /// </remarks>
    public static string StoredDescription(Page page)
    {
        ArgumentNullException.ThrowIfNull(page);

        // Property values and multi-language strings hold native EPLAN memory: always dispose them.
        using var value = page.Properties.PAGE_NOMINATIOMN;
        if (value.IsEmpty)
        {
            return string.Empty;
        }

        using var text = value.ToMultiLangString();
        return text.GetAsString();
    }
}
