using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.Core.Tests.PageDescriptions;

public sealed class MultiLanguageTextTests
{
    [Fact]
    public void The_storage_form_is_split_per_language_in_stored_order()
    {
        var texts = MultiLanguageText.Parse("de_DE@Steuerung;en_US@Control;");

        Assert.Equal([new LanguageText("de_DE", "Steuerung"), new LanguageText("en_US", "Control")], texts);
    }

    [Fact]
    public void A_semicolon_inside_a_text_is_kept()
    {
        var texts = MultiLanguageText.Parse("de_DE@Motor 1; Motor 2;en_US@Motor 1; motor 2;");

        Assert.Equal("Motor 1; Motor 2", texts[0].Text);
        Assert.Equal("Motor 1; motor 2", texts[1].Text);
    }

    [Fact]
    public void The_language_independent_text_is_recognised()
    {
        var text = Assert.Single(MultiLanguageText.Parse("??_??@-1-1;"));

        Assert.Equal(new LanguageText(MultiLanguageText.Neutral, "-1-1"), text);
    }

    [Fact]
    public void A_plain_string_is_one_language_independent_text() =>
        Assert.Equal([new LanguageText(MultiLanguageText.Neutral, "Plain text")], MultiLanguageText.Parse("Plain text"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void An_empty_value_has_no_texts(string? stored) =>
        Assert.Empty(MultiLanguageText.Parse(stored));

    [Theory]
    [InlineData("de_DE@Steuerung;en_US@Control;")]
    [InlineData("??_??@A;B;")]
    [InlineData("de_DE@Zeile 1\nZeile 2;")]
    [InlineData("de_DE@;en_US@Control;")]
    public void Formatting_the_parsed_texts_gives_the_stored_value_back(string stored) =>
        Assert.Equal(stored, MultiLanguageText.Format(MultiLanguageText.Parse(stored)));

    [Fact]
    public void No_texts_format_as_an_empty_value() =>
        Assert.Equal(string.Empty, MultiLanguageText.Format([]));

    [Theory]
    [InlineData("de_DE@Steuerung;en_US@Control;", "en_US", "Control")]
    [InlineData("de_DE@Steuerung;en_US@Control;", "de_DE", "Steuerung")]
    [InlineData("de_DE@Steuerung;??_??@Neutral;", "fr_FR", "Neutral")]
    [InlineData("de_DE@Steuerung;", "en_US", "Steuerung")]
    [InlineData("de_DE@ ;en_US@Control;", "de_DE", "Control")]
    [InlineData("", "de_DE", "")]
    public void Pick_prefers_the_language_then_the_neutral_text_then_any(string stored, string language, string expected) =>
        Assert.Equal(expected, MultiLanguageText.Pick(stored, language));
}
