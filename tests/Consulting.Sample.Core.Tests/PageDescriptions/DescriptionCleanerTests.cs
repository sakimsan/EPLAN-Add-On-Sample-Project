using Consulting.Sample.Core.PageDescriptions;

namespace Consulting.Sample.Core.Tests.PageDescriptions;

public sealed class DescriptionCleanerTests
{
    private static readonly CleanupOptions s_defaults = new();

    [Theory]
    [InlineData("  Motor control  ", "Motor control")]
    [InlineData("Motor   control", "Motor control")]
    [InlineData("Motor\tcontrol", "Motor control")]
    [InlineData("Motor \t control", "Motor control")]
    [InlineData("Line 1   \nLine 2", "Line 1\nLine 2")]
    [InlineData("Line 1\n   Line 2", "Line 1\nLine 2")]
    [InlineData("Line 1\r\n Line 2 ", "Line 1\r\nLine 2")]
    [InlineData("Already clean", "Already clean")]
    [InlineData("   ", "")]
    [InlineData("", "")]
    public void The_default_rules_remove_superfluous_spaces(string text, string expected) =>
        Assert.Equal(expected, DescriptionCleaner.Clean(text, s_defaults));

    [Fact]
    public void Line_breaks_stay_unless_lines_are_joined() =>
        Assert.Equal("Line 1\nLine 2", DescriptionCleaner.Clean("Line 1\nLine 2", s_defaults));

    [Theory]
    [InlineData("Line 1\nLine 2", "Line 1 Line 2")]
    [InlineData("Line 1 \r\n Line 2", "Line 1 Line 2")]
    [InlineData("Line 1\r\rLine 2\n", "Line 1 Line 2")]
    public void Joined_lines_become_one_line(string text, string expected) =>
        Assert.Equal(expected, DescriptionCleaner.Clean(text, s_defaults with { JoinLines = true }));

    [Fact]
    public void Each_rule_can_be_switched_off()
    {
        const string Text = "  Motor   control  ";

        Assert.Equal(" Motor control ", DescriptionCleaner.Clean(Text, new CleanupOptions(TrimEnds: false, CollapseSpaces: true)));
        Assert.Equal("Motor   control", DescriptionCleaner.Clean(Text, new CleanupOptions(TrimEnds: true, CollapseSpaces: false)));
        Assert.Equal(Text, DescriptionCleaner.Clean(Text, new CleanupOptions(TrimEnds: false, CollapseSpaces: false)));
    }

    [Fact]
    public void Options_without_any_rule_are_recognised()
    {
        Assert.True(s_defaults.Any);
        Assert.False(new CleanupOptions(false, false, false).Any);
    }

    [Fact]
    public void Visible_shows_ends_line_breaks_and_tabs() =>
        Assert.Equal("« A↵B→C »", DescriptionCleaner.Visible(" A\r\nB\tC "));
}
