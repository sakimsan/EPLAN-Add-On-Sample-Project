using System.Text;
using System.Text.RegularExpressions;

namespace Consulting.Sample.Core.PageDescriptions;

/// <summary>The text of one language in a multi-language EPLAN value.</summary>
/// <param name="Language">EPLAN language code, e.g. <c>de_DE</c>, or <see cref="MultiLanguageText.Neutral"/>.</param>
/// <param name="Text">The text in that language.</param>
public readonly record struct LanguageText(string Language, string Text);

/// <summary>
/// Reads and writes EPLAN's storage form of multi-language texts, <c>de_DE@Text;en_US@Text;</c>, where <c>??_??</c>
/// marks the language-independent text.
/// </summary>
/// <remarks>
/// EPLAN returns this form from <c>MultiLangString.GetAsString()</c> and accepts it in <c>SetAsString()</c>. Working on
/// the storage form keeps every language of a value, including those the current GUI language does not show, and makes
/// the rules unit-testable without EPLAN.
/// </remarks>
public static partial class MultiLanguageText
{
    /// <summary>Language code of the language-independent text.</summary>
    public const string Neutral = "??_??";

    /// <summary>
    /// Splits <paramref name="stored"/> into its texts per language, in stored order. A value that is not in the
    /// storage form (a plain string) is returned as one language-independent text; an empty value yields no texts.
    /// </summary>
    public static IReadOnlyList<LanguageText> Parse(string? stored)
    {
        if (string.IsNullOrEmpty(stored))
        {
            return [];
        }

        var matches = Entry().Matches(stored);
        if (matches.Count == 0 || matches[0].Index != 0)
        {
            return [new LanguageText(Neutral, stored)];
        }

        return matches.Select(m => new LanguageText(m.Groups["language"].Value, m.Groups["text"].Value)).ToArray();
    }

    /// <summary>Joins <paramref name="texts"/> into the storage form; no texts yield an empty string.</summary>
    public static string Format(IEnumerable<LanguageText> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        var stored = new StringBuilder();
        foreach (var text in texts)
        {
            stored.Append(text.Language).Append('@').Append(text.Text).Append(';');
        }

        return stored.ToString();
    }

    /// <summary>
    /// The text to show from <paramref name="stored"/>: the first non-empty text in <paramref name="preferredLanguages"/>
    /// order, then the language-independent text, then the first non-empty text of any language; an empty string when
    /// there is none.
    /// </summary>
    public static string Pick(string? stored, params string[] preferredLanguages)
    {
        ArgumentNullException.ThrowIfNull(preferredLanguages);

        var texts = Parse(stored).Where(t => !string.IsNullOrWhiteSpace(t.Text)).ToArray();
        foreach (var language in preferredLanguages.Append(Neutral))
        {
            foreach (var text in texts)
            {
                if (string.Equals(text.Language, language, StringComparison.OrdinalIgnoreCase))
                {
                    return text.Text;
                }
            }
        }

        return texts.Length > 0 ? texts[0].Text : string.Empty;
    }

    // One "<language>@<text>;" entry; the text ends at the ";" that is followed by the next entry or the end, so a ";"
    // inside a text is kept.
    [GeneratedRegex(@"(?<language>[A-Za-z?]{2}_[A-Za-z?]{2})@(?<text>.*?);(?=[A-Za-z?]{2}_[A-Za-z?]{2}@|$)", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Entry();
}
