namespace Consulting.Sample.Core.Setup;

/// <summary>An EPLAN installation the add-in can be registered in.</summary>
/// <param name="Version">Platform version, e.g. 2027.0.3.</param>
/// <param name="Executable">Path of EPLAN.exe.</param>
/// <param name="Variant">Product variant to start, e.g. "Electric P8".</param>
public sealed record EplanInstallation(Version Version, string Executable, string Variant);

/// <summary>A platform version as EPLAN's setup records it in the registry.</summary>
/// <param name="Name">Name of the registry key, e.g. "2027.0.3".</param>
/// <param name="Binaries">Value of InstallInfo\Directories\Binaries, e.g. <c>BIN=C:\Program Files\EPLAN\Platform\2027.0.3\Bin\?-r</c>.</param>
public sealed record EplanPlatformEntry(string Name, string? Binaries);

/// <summary>
/// How the installed add-in is registered in EPLAN: EPLAN is started with its documented action
/// <c>EplApiModuleActionNet /register:&lt;add-in&gt;</c>, which loads the add-in and keeps it registered for the Windows
/// user. The registry access itself lives in the registration program; this is the logic behind it.
/// </summary>
public static class EplanSetup
{
    /// <summary>File name of the add-in assembly EPLAN loads.</summary>
    public const string AddInFileName = AddInInfo.AddInFileName;

    /// <summary>Registry key (HKLM) under which EPLAN's setup records its products and platform versions.</summary>
    public const string RegistryKey = @"SOFTWARE\EPLAN\Eplan W3";

    /// <summary>The first platform version the add-in runs on (it is built against the .NET 8 API of EPLAN 2027).</summary>
    public static Version MinimumVersion { get; } = new(2027, 0);

    /// <summary>Product variants in order of preference; EPLAN.exe has to be started with an installed one.</summary>
    public static IReadOnlyList<string> Variants { get; } = ["Electric P8", "Pro Panel", "Fluid", "Preplanning"];

    /// <summary>The Bin folder of a Binaries registry value (<c>BIN=&lt;folder&gt;\?-r</c>), or null.</summary>
    public static string? BinariesDirectory(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var separator = value.IndexOf('=', StringComparison.Ordinal);
        var directory = (separator >= 0 ? value[(separator + 1)..] : value).Split('?')[0].Trim().TrimEnd('\\');
        return directory.Length == 0 ? null : directory;
    }

    /// <summary>The newest platform version the add-in runs on whose EPLAN.exe exists.</summary>
    /// <param name="platforms">The platform versions found in the registry.</param>
    /// <param name="variant">The installed product variant to start.</param>
    /// <param name="fallbackRoot">Standard installation folder (<c>%ProgramFiles%\EPLAN\Platform</c>), tried when the registry has no Bin folder.</param>
    /// <param name="fileExists">Checks whether a file exists (injected for tests).</param>
    public static EplanInstallation? Newest(IEnumerable<EplanPlatformEntry> platforms, string variant, string fallbackRoot, Func<string, bool> fileExists)
    {
        ArgumentNullException.ThrowIfNull(platforms);
        ArgumentNullException.ThrowIfNull(fileExists);

        return platforms
            .Select(p => (Entry: p, Version: Version.TryParse(p.Name, out var version) ? version : null))
            .Where(p => p.Version is not null && p.Version >= MinimumVersion)
            .OrderByDescending(p => p.Version)
            .Select(p => Executable(p.Entry, fallbackRoot, fileExists) is { } exe ? new EplanInstallation(p.Version!, exe, variant) : null)
            .FirstOrDefault(i => i is not null);
    }

    /// <summary>Command line that starts EPLAN and registers <paramref name="addIn"/>, exactly in EPLAN's documented form.</summary>
    public static string RegistrationArguments(string variant, string addIn) =>
        $"/Variant:\"{variant}\" EplApiModuleActionNet /register:\"{addIn}\"";

    private static string? Executable(EplanPlatformEntry entry, string fallbackRoot, Func<string, bool> fileExists)
    {
        string?[] candidates =
        [
            BinariesDirectory(entry.Binaries) is { } bin ? Path.Combine(bin, "EPLAN.exe") : null,
            Path.Combine(fallbackRoot, entry.Name, "Bin", "EPLAN.exe"),
        ];
        return candidates.FirstOrDefault(c => c is not null && fileExists(c));
    }
}
