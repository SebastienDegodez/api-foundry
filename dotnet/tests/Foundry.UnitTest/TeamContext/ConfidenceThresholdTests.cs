using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The confidence threshold: a decimal from 0 to 1 with at most two decimals, written with two (E4.3, E5.3). Port of ConfidenceThresholdTest.java.</summary>
public sealed class ConfidenceThresholdTests
{
    [Theory]
    [InlineData("1.5")]
    [InlineData("1.01")]
    [InlineData("-0.1")]
    [InlineData("0.905")]
    [InlineData("0.001")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("0,90")]
    public void AnythingElseIsRefusedNamingTheText(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }

    [Theory]
    [InlineData("0.9", "0.90")]
    [InlineData(" 0.90 ", "0.90")]
    [InlineData("1", "1.00")]
    [InlineData("0", "0.00")]
    [InlineData("-0", "0.00")]
    [InlineData("9E-1", "0.90")]
    [InlineData(".5", "0.50")]
    [InlineData("0.9000000", "0.90")]
    public void AValidThresholdIsWrittenWithTwoDecimals(string typed, string expected)
    {
        Assert.Equal(expected, ConfidenceThreshold.Written(typed).Text());
    }

    [Theory]
    [InlineData("1.0000000000000000000000000000001")]
    [InlineData("0.80000000000000000000000000001")]
    public void AnExcessOfDigitsIsRefusedNamingTheText(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }

    [Theory]
    [InlineData("1E-40", "0.0000000000000000000000000000000000000001")]
    [InlineData("1E40", "10000000000000000000000000000000000000000")]
    public void AnExponentIsRefusedNamingThePlainValue(string typed, string plain)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(plain, refused.Text);
    }

    [Theory]
    [InlineData("\u00A00.9")]
    [InlineData("0.9\u202F")]
    [InlineData("0.9\u2007")]
    public void OnlyJavaWhitespaceIsStrippedNotTheNoBreakSpaces(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }

    [Fact]
    public void AnEmSpaceIsStrippedAsJavaDoes()
    {
        Assert.Equal("0.90", ConfidenceThreshold.Written("\u2003 0.9\u2003").Text());
    }

    [Fact]
    public void TheValueKeepsTwoDecimalsSoEqualityComparesTheScale()
    {
        Assert.Equal(ConfidenceThreshold.Written("0.9"), ConfidenceThreshold.Written("9E-1"));
        Assert.Equal(2, ConfidenceThreshold.Written("1").Value.Scale);
    }

    [Fact]
    public void ANumberTooSmallForADecimalIsNotZero()
    {
        Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written("1E-40"));
    }

    [Fact]
    public void TheUnsetThresholdIsEighty()
    {
        Assert.Equal("0.80", ConfidenceThreshold.Unset().Text());
    }
}
