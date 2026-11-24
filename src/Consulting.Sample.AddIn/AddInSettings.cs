using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.Core.Configuration;

namespace Consulting.Sample.AddIn;

/// <summary>The settings of the current user, read fresh for every command so a change applies at once.</summary>
internal static class AddInSettings
{
    /// <summary>The store in <c>%APPDATA%\&lt;product&gt;\settings.json</c>.</summary>
    public static SettingsStore Store { get; } = new(SettingsStore.DefaultPath);

    /// <summary>Reads the settings; problems with the file are logged and the defaults are used.</summary>
    public static ConsultingSettings Load()
    {
        var settings = Store.Load(out var problem);
        if (problem is not null)
        {
            Log.Warn(problem);
        }

        return settings;
    }
}
