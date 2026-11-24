using Consulting.Sample.Core.Configuration;
using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    // Every test works in a folder of its own, never in the user's real settings.
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "consulting-tests-" + Guid.NewGuid().ToString("N"));

    public SettingsTests() => Text.Use("en_US");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private SettingsStore Store() => new(Path.Combine(_directory, "settings.json"));

    [Fact]
    public void The_defaults_trim_and_collapse_but_keep_line_breaks()
    {
        var settings = new ConsultingSettings();

        Assert.Equal(new CleanupOptions(TrimEnds: true, CollapseSpaces: true, JoinLines: false), settings.ToCleanupOptions());
        Assert.Empty(settings.Validate());
    }

    [Fact]
    public void At_least_one_rule_must_be_switched_on() =>
        Assert.Single(new ConsultingSettings { TrimEnds = false, CollapseSpaces = false, JoinLines = false }.Validate());

    [Fact]
    public void The_default_path_is_in_the_products_folder() =>
        Assert.Equal(Path.Combine(AddInInfo.SettingsDirectory, "settings.json"), SettingsStore.DefaultPath);

    [Fact]
    public void Saved_settings_are_loaded_again()
    {
        var store = Store();
        var settings = new ConsultingSettings { CollapseSpaces = false, JoinLines = true };

        store.Save(settings);

        Assert.Equal(settings, store.Load(out var problem));
        Assert.Null(problem);
        Assert.False(File.Exists(store.FilePath + ".tmp"));
    }

    [Fact]
    public void Settings_are_stored_readable()
    {
        var store = Store();
        store.Save(new ConsultingSettings { JoinLines = true });

        var json = File.ReadAllText(store.FilePath);

        Assert.Contains("\"joinLines\": true", json, StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_file_yields_the_defaults()
    {
        Assert.Equal(new ConsultingSettings(), Store().Load(out var problem));
        Assert.Null(problem);
    }

    [Fact]
    public void A_corrupt_file_yields_the_defaults_and_is_left_untouched()
    {
        var store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, "{ not json");

        Assert.Equal(new ConsultingSettings(), store.Load(out var problem));
        Assert.NotNull(problem);
        Assert.Equal("{ not json", File.ReadAllText(store.FilePath));
    }

    [Fact]
    public void Invalid_values_in_the_file_yield_the_defaults()
    {
        var store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, """{ "trimEnds": false, "collapseSpaces": false, "joinLines": false }""");

        Assert.Equal(new ConsultingSettings(), store.Load(out var problem));
        Assert.Contains("at least one rule", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_entries_keep_their_defaults()
    {
        var store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, """{ "joinLines": true }""");

        var settings = store.Load(out _);

        Assert.True(settings.JoinLines);
        Assert.True(settings.TrimEnds);
        Assert.True(settings.CollapseSpaces);
    }

    [Fact]
    public void Unknown_entries_of_newer_versions_are_ignored()
    {
        var store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, """{ "collapseSpaces": false, "aSettingOfAFutureVersion": 3 }""");

        Assert.False(store.Load(out var problem).CollapseSpaces);
        Assert.Null(problem);
    }
}
