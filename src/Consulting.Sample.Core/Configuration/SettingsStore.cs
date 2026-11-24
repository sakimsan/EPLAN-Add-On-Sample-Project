using System.Text.Json;
using System.Text.Json.Serialization;

namespace Consulting.Sample.Core.Configuration;

/// <summary>
/// Loads and saves <see cref="ConsultingSettings"/> as JSON. A missing file yields the defaults; a file that cannot be
/// read or holds invalid settings also yields the defaults and is left untouched, so a typo never stops the add-in.
/// </summary>
/// <param name="path">Full path of the settings file.</param>
public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Default location: <c>%APPDATA%\&lt;product&gt;\settings.json</c> (roams with the Windows profile).</summary>
    public static string DefaultPath => Path.Combine(AddInInfo.SettingsDirectory, "settings.json");

    /// <summary>Full path of the settings file.</summary>
    public string FilePath { get; } = path;

    /// <summary>Reads the settings or returns the defaults.</summary>
    /// <param name="problem">Why the file was not used, when it existed but could not be read or was invalid.</param>
    public ConsultingSettings Load(out string? problem)
    {
        problem = null;
        if (!File.Exists(FilePath))
        {
            return new ConsultingSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<ConsultingSettings>(File.ReadAllText(FilePath), s_options) ?? new ConsultingSettings();
            if (settings.Validate() is { Count: > 0 } problems)
            {
                problem = $"Settings file '{FilePath}' is invalid ({string.Join(" ", problems)}); using defaults.";
                return new ConsultingSettings();
            }

            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            problem = $"Settings file '{FilePath}' could not be read ({ex.Message}); using defaults.";
            return new ConsultingSettings();
        }
    }

    /// <summary>Writes the settings atomically (temporary file, then move), so a crash never leaves half a file.</summary>
    public void Save(ConsultingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, s_options));
        File.Move(temporary, FilePath, overwrite: true);
    }
}
