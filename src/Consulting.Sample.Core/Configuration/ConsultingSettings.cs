using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.Core.Configuration;

/// <summary>
/// The user's settings of the add-in. Every value has a default that fits the common case, so every function works
/// without any setup. New settings are new properties with a default: settings files of older versions then still load
/// (a missing entry keeps its default).
/// </summary>
public sealed record ConsultingSettings
{
    /// <summary>Removes spaces at the start and end of a description and of each of its lines.</summary>
    public bool TrimEnds { get; init; } = true;

    /// <summary>Replaces several spaces or tabs in a row with one space.</summary>
    public bool CollapseSpaces { get; init; } = true;

    /// <summary>Replaces line breaks with a space (off by default: line breaks are often wanted).</summary>
    public bool JoinLines { get; init; }

    /// <summary>The clean-up rules these settings stand for.</summary>
    public CleanupOptions ToCleanupOptions() => new(TrimEnds, CollapseSpaces, JoinLines);

    /// <summary>Problems that make the settings unusable (localised); empty when they are valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        if (!ToCleanupOptions().Any)
        {
            problems.Add(Text.T(
                "Switch on at least one rule of the clean-up.",
                "Schalten Sie mindestens eine Regel der Bereinigung ein."));
        }

        return problems;
    }
}
