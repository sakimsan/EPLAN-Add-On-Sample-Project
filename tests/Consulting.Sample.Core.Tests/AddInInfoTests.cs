namespace Consulting.Sample.Core.Tests;

/// <summary>
/// Guards the add-in's identity: EPLAN only loads add-ins named "Eplan.EplAddin.*.dll", and action names with spaces
/// cannot be called from the ribbon or a script.
/// </summary>
public sealed class AddInInfoTests
{
    [Fact]
    public void The_add_in_file_has_the_name_EPLAN_loads() =>
        Assert.Matches(@"^Eplan\.EplAddin\.[A-Za-z0-9.]+\.dll$", AddInInfo.AddInFileName);

    [Fact]
    public void The_action_name_is_one_word() =>
        Assert.Matches("^[A-Za-z][A-Za-z0-9]+$", AddInInfo.ActionName);

    [Fact]
    public void The_names_are_not_empty()
    {
        Assert.False(string.IsNullOrWhiteSpace(AddInInfo.ProductName));
        Assert.False(string.IsNullOrWhiteSpace(AddInInfo.RibbonTabName));
        Assert.Matches("^[a-z0-9-]+$", AddInInfo.LogFilePrefix);
    }

    [Fact]
    public void Settings_and_logs_live_in_the_products_own_folders()
    {
        Assert.EndsWith(AddInInfo.ProductName, AddInInfo.SettingsDirectory, StringComparison.Ordinal);
        Assert.EndsWith(Path.Combine(AddInInfo.ProductName, "Logs"), AddInInfo.LogDirectory, StringComparison.Ordinal);
    }
}
