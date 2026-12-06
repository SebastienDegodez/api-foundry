using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The confidence threshold: a decimal from 0 to 1 with at most two decimals, written with two (E4.3, E5.3).</summary>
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
    [InlineData("9E-1")]
    [InlineData("1E-40")]
    [InlineData("1E40")]
    [InlineData("beaucoup")]
    public void AnythingElseIsRefusedNamingTheText(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }

    [Theory]
    [InlineData("0.9", "0.90")]
    [InlineData(" 0.90 ", "0.90")]
    [InlineData("  0.9 ", "0.90")]
    [InlineData("1", "1.00")]
    [InlineData("0", "0.00")]
    [InlineData("-0", "0.00")]
    [InlineData(".5", "0.50")]
    [InlineData("0.9000000", "0.90")]
    public void AValidThresholdIsWrittenWithTwoDecimals(string typed, string expected)
    {
        Assert.Equal(expected, ConfidenceThreshold.Written(typed).Text());
    }

    [Fact]
    public void TheValueKeepsTwoDecimals()
    {
        Assert.Equal(ConfidenceThreshold.Written("0.9"), ConfidenceThreshold.Written("0.900"));
        Assert.Equal(2, ConfidenceThreshold.Written("1").Value.Scale);
    }

    [Fact]
    public void TheUnsetThresholdIsEighty()
    {
        Assert.Equal("0.80", ConfidenceThreshold.Unset().Text());
    }

    /// <summary>At most two decimals: a text a decimal would round in silence is refused, never read as a near value.</summary>
    [Theory]
    [InlineData("1.0000000000000000000000000000001")]
    [InlineData("0.80000000000000000000000000001")]
    [InlineData("0.0000000000000000000000000000000000000001")]
    public void AnExcessOfDigitsIsRefusedNamingTheText(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }
}
