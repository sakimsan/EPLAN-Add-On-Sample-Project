using Consulting.Sample.Core.Localization;

namespace Consulting.Sample.Core.Tests;

public sealed class TextTests : IDisposable
{
    public void Dispose() => Text.Use("en_US");

    [Theory]
    [InlineData("de_DE")]
    [InlineData("de-AT")]
    [InlineData(" de_CH")]
    [InlineData("DE_de")]
    public void German_language_codes_select_German(string code)
    {
        Text.Use(code);

        Assert.True(Text.IsGerman);
        Assert.Equal("Seiten", Text.T("Pages", "Seiten"));
    }

    [Theory]
    [InlineData("en_US")]
    [InlineData("fr_FR")]
    [InlineData("")]
    [InlineData(null)]
    public void Every_other_language_selects_English(string? code)
    {
        Text.Use(code);

        Assert.False(Text.IsGerman);
        Assert.Equal("Pages", Text.T("Pages", "Seiten"));
    }
}
