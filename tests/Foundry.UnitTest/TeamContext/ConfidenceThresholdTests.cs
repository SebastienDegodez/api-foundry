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
    public void AnythingElseIsRefusedNamingTheText(string typed)
    {
        var refused = Assert.Throws<ConfidenceThresholdInvalidException>(() => ConfidenceThreshold.Written(typed));

        Assert.Equal(typed, refused.Text);
    }

    [Theory]
    [InlineData("1", "1.00")]
    [InlineData("0", "0.00")]
    [InlineData("-0", "0.00")]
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
