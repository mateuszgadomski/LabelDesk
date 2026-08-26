using FluentAssertions;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class LayoutGapPercentParsingTests
{
    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData("0,5", 0.5)]
    [InlineData("2", 2.0)]
    [InlineData(" 3,25 ", 3.25)]
    public void TryParseLayoutPercent_accepts_comma_and_period(string input, double expected)
    {
        LayoutPercentParsing.TryParseLayoutPercent(input, out var value).Should().BeTrue();
        value.Should().BeApproximately(expected, 0.0001);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("abc")]
    public void TryParseLayoutPercent_rejects_incomplete_or_invalid(string input)
    {
        LayoutPercentParsing.TryParseLayoutPercent(input, out _).Should().BeFalse();
    }

    [Fact]
    public void FormatLayoutPercent_keeps_one_decimal_when_needed()
    {
        LayoutPercentParsing.FormatLayoutPercent(1.5).Should().Contain("1");
        LayoutPercentParsing.FormatLayoutPercent(2.0).Should().Be(
            2.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture));
    }
}
