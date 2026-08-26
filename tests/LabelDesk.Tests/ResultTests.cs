using FluentAssertions;
using LabelDesk.Models;

namespace LabelDesk.Tests;

public class ResultTests
{
    [Fact]
    public void Success_exposes_value()
    {
        var result = Result.Success(42);
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_exposes_error_and_throws_on_value()
    {
        var result = Result.Failure<int>("nope");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("nope");
        var act = () => _ = result.Value;
        act.Should().Throw<InvalidOperationException>();
    }
}
