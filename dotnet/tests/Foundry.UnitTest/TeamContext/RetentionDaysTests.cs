using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The retention of a team space's traffic (§11 Données, H3): a whole number of days from 1 to 30, 7 by default, refused naming the bound it breaks. Port of RetentionDaysTest.java.</summary>
public sealed class RetentionDaysTests
{
    [Theory]
    [InlineData("1", "1")]
    [InlineData("14", "14")]
    [InlineData(" 30 ", "30")]
    [InlineData("000000014", "14")]
    public void AWholeNumberOfDaysWithinTheBoundsIsKept(string typed, string written)
    {
        Assert.Equal(written, RetentionDays.Written(typed).Text());
    }

    [Theory]
    [InlineData("0", "0", RetentionBound.Minimum)]
    [InlineData("-3", "-3", RetentionBound.Minimum)]
    [InlineData("31", "31", RetentionBound.Maximum)]
    [InlineData("45", "45", RetentionBound.Maximum)]
    [InlineData("9999999999", "9999999999", RetentionBound.Maximum)]
    [InlineData("-9999999999", "-9999999999", RetentionBound.Minimum)]
    [InlineData("99999999999999999999", "99999999999999999999", RetentionBound.Maximum)]
    [InlineData("-", "-", RetentionBound.Range)]
    [InlineData("-000000014", "-14", RetentionBound.Minimum)]
    [InlineData("two", "two", RetentionBound.Range)]
    [InlineData("1.5", "1.5", RetentionBound.Range)]
    [InlineData("", "", RetentionBound.Range)]
    [InlineData("+5", "+5", RetentionBound.Range)]
    public void AnythingElseIsRefusedNamingTheBoundItBreaks(string typed, string text, RetentionBound bound)
    {
        var refused = Assert.Throws<RetentionDaysInvalidException>(() => RetentionDays.Written(typed));

        Assert.Equal(text, refused.Text);
        Assert.Equal(bound, refused.Bound);
    }

    [Fact]
    public void SevenDaysByDefaultWithinOneToThirty()
    {
        Assert.Equal("7", RetentionDays.Standard().Text());
        Assert.Equal(1, RetentionDays.Minimum());
        Assert.Equal(30, RetentionDays.Maximum());
    }
}
