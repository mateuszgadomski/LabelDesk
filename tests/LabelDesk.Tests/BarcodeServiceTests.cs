using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class BarcodeServiceTests
{
    private readonly BarcodeService _sut = new();

    [Theory]
    [InlineData("5901234567893", true)]
    [InlineData("5901234567890", false)]
    [InlineData("123", false)]
    public void IsValidEan13_works(string value, bool expected)
    {
        _sut.IsValidEan13(value).Should().Be(expected);
    }

    [Fact]
    public void Normalize_accepts_valid_ean13()
    {
        var result = _sut.Normalize(" 5901234567893 ");
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("5901234567893");
        _sut.Detect(result.Value).Should().Be(BarcodeSymbology.Ean13);
    }

    [Fact]
    public void Normalize_accepts_code128()
    {
        var result = _sut.Normalize("ABC-12345");
        result.IsSuccess.Should().BeTrue();
        _sut.Detect(result.Value).Should().Be(BarcodeSymbology.Code128);
    }

    [Fact]
    public void Normalize_rejects_empty()
    {
        var result = _sut.Normalize("   ");
        result.IsFailure.Should().BeTrue();
    }
}
