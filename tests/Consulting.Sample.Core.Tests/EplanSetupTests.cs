using Consulting.Sample.Core.Setup;

namespace Consulting.Sample.Core.Tests;

public sealed class EplanSetupTests
{
    private const string Root = @"C:\Program Files\EPLAN\Platform";

    [Theory]
    [InlineData(@"BIN=C:\Program Files\EPLAN\Platform\2027.0.3\Bin\?-r", @"C:\Program Files\EPLAN\Platform\2027.0.3\Bin")]
    [InlineData(@"BIN=D:\EPLAN\Bin\", @"D:\EPLAN\Bin")]
    [InlineData(@"D:\EPLAN\Bin", @"D:\EPLAN\Bin")]
    [InlineData(@"BIN=\?-r", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void BinariesDirectory_reads_the_folder_of_the_registry_value(string? value, string? expected) =>
        Assert.Equal(expected, EplanSetup.BinariesDirectory(value));

    [Fact]
    public void Newest_picks_the_newest_supported_version_whose_executable_exists()
    {
        var platforms = new[]
        {
            new EplanPlatformEntry("2026.0.3", $@"BIN={Root}\2026.0.3\Bin\?-r"),
            new EplanPlatformEntry("2027.0.3", $@"BIN={Root}\2027.0.3\Bin\?-r"),
            new EplanPlatformEntry("2028.0.0", $@"BIN={Root}\2028.0.0\Bin\?-r"),
        };
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { $@"{Root}\2026.0.3\Bin\EPLAN.exe", $@"{Root}\2027.0.3\Bin\EPLAN.exe" };

        var installation = EplanSetup.Newest(platforms, "Electric P8", Root, existing.Contains);

        Assert.Equal(new EplanInstallation(new Version(2027, 0, 3), $@"{Root}\2027.0.3\Bin\EPLAN.exe", "Electric P8"), installation);
    }

    [Fact]
    public void Newest_ignores_versions_older_than_2027_and_invalid_names()
    {
        var platforms = new[] { new EplanPlatformEntry("2026.0.3", null), new EplanPlatformEntry("Setup", null) };

        Assert.Null(EplanSetup.Newest(platforms, "Electric P8", Root, _ => true));
    }

    [Fact]
    public void Newest_falls_back_to_the_standard_folder_without_a_binaries_value()
    {
        var installation = EplanSetup.Newest([new EplanPlatformEntry("2027.0.3", null)], "Pro Panel", Root, path => path == $@"{Root}\2027.0.3\Bin\EPLAN.exe");

        Assert.Equal($@"{Root}\2027.0.3\Bin\EPLAN.exe", installation?.Executable);
        Assert.Equal("Pro Panel", installation?.Variant);
    }

    [Fact]
    public void RegistrationArguments_use_EPLANs_documented_form() =>
        Assert.Equal(
            "/Variant:\"Electric P8\" EplApiModuleActionNet /register:\"C:\\Program Files\\X\\AddIn\\Eplan.EplAddin.X.dll\"",
            EplanSetup.RegistrationArguments("Electric P8", @"C:\Program Files\X\AddIn\Eplan.EplAddin.X.dll"));

    [Fact]
    public void AddInFileName_is_the_add_ins_own_assembly() =>
        Assert.Equal(AddInInfo.AddInFileName, EplanSetup.AddInFileName);
}
