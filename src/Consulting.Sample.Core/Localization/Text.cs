namespace Consulting.Sample.Core.Localization;

/// <summary>
/// The user-facing language of the add-in. Every text exists in English and German; the add-in follows EPLAN's GUI
/// language, which it sets once at start-up (<see cref="Use"/>). Texts are written next to the code that uses them
/// (<c>Text.T("Pages", "Seiten")</c>), so a message and its translation are always reviewed together.
/// </summary>
/// <remarks>
/// Resource files (.resx) are deliberately not used: satellite assemblies of an add-in are looked up beside EPLAN.exe,
/// not beside the add-in, and a missing translation would only show at run time.
/// </remarks>
public static class Text
{
    private static volatile bool s_german;

    /// <summary>Whether texts are currently shown in German.</summary>
    public static bool IsGerman => s_german;

    /// <summary>
    /// Selects the language from an EPLAN/ISO language code such as <c>de_DE</c>, <c>de-AT</c> or <c>en_US</c>.
    /// German variants select German; everything else (also <see langword="null"/>) selects English.
    /// </summary>
    public static void Use(string? languageCode) =>
        s_german = languageCode is not null && languageCode.TrimStart().StartsWith("de", StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns the text in the current language.</summary>
    /// <param name="english">The English text.</param>
    /// <param name="german">The German text (with umlauts and German quotation marks „…“).</param>
    public static string T(string english, string german) => s_german ? german : english;
}
