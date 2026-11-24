using System.Text.RegularExpressions;

namespace Consulting.Sample.Core.PageDescriptions;

/// <summary>Which rules the clean-up of a text applies.</summary>
/// <param name="TrimEnds">Removes spaces at the start and end of the text and of every line.</param>
/// <param name="CollapseSpaces">Replaces several spaces or tabs in a row with one space.</param>
/// <param name="JoinLines">Replaces line breaks with a space, so the description is one line.</param>
public sealed record CleanupOptions(bool TrimEnds = true, bool CollapseSpaces = true, bool JoinLines = false)
{
    /// <summary>Whether at least one rule is switched on.</summary>
    public bool Any => TrimEnds || CollapseSpaces || JoinLines;
}

/// <summary>
/// Cleans up the text of a page description: superfluous spaces, as they come from copying texts out of Excel or Word,
/// and optionally line breaks. The rules work on one language's text; <see cref="CleanupPlanner"/> applies them to every
/// language of a page.
/// </summary>
public static partial class DescriptionCleaner
{
    /// <summary>Applies the rules of <paramref name="options"/> to <paramref name="text"/>.</summary>
    public static string Clean(string text, CleanupOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);

        // The order matters: joined lines may leave spaces to collapse, collapsed runs may leave one space to trim.
        var result = text;
        if (options.JoinLines)
        {
            result = LineBreaks().Replace(result, " ");
        }

        if (options.CollapseSpaces)
        {
            result = SpaceRuns().Replace(result, " ");
        }

        if (options.TrimEnds)
        {
            result = SpacesAtLineEnds().Replace(result, string.Empty).Trim();
        }

        return result;
    }

    /// <summary>
    /// The text with its invisible parts made visible, for the preview: enclosed in « », line breaks as ↵ and tabs as →.
    /// Shown in a fixed-width font, double spaces then stand out.
    /// </summary>
    public static string Visible(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return "«" + LineBreaks().Replace(text, "↵").Replace("\t", "→", StringComparison.Ordinal) + "»";
    }

    [GeneratedRegex(@"\r\n|\n|\r", RegexOptions.CultureInvariant)]
    private static partial Regex LineBreaks();

    // Two or more spaces/tabs, or a single tab.
    [GeneratedRegex(@"[ \t]{2,}|\t", RegexOptions.CultureInvariant)]
    private static partial Regex SpaceRuns();

    // Spaces/tabs right before or right after a line break.
    [GeneratedRegex(@"[ \t]+(?=\r\n|\n|\r)|(?<=\n|\r)[ \t]+", RegexOptions.CultureInvariant)]
    private static partial Regex SpacesAtLineEnds();
}
