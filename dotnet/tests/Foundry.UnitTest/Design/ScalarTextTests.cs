using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>Two scalars an example writes: a number only as JSON writes one (E3.8). Port of ScalarTextTest.java.</summary>
public sealed class ScalarTextTests
{
    [Theory]
    [InlineData("PAID", "PAID", true)]
    [InlineData("PAID", "paid", false)]
    [InlineData("42.5", "42.50", true)]
    [InlineData("1000", "1e3", true)]
    [InlineData("-0.5", "-5E-1", true)]
    [InlineData("7", "007", false)]
    [InlineData("007", "7", false)]
    [InlineData("01234", "1234", false)]
    [InlineData("7", "+7", false)]
    [InlineData("7", "7.", false)]
    [InlineData("7", " 7", false)]
    [InlineData("007", "007", true)]
    public void ANumberIsTheSameHoweverJsonWritesItAnyOtherTextOnlyAsWritten(string expected, string answered, bool same) =>
        Assert.Equal(same, ScalarText.Same(expected, answered));
}
