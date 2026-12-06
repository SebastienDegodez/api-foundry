using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Messages;

/// <summary>The choice format: the last limit the number reaches wins.</summary>
public sealed class MessagePatternTests
{
    [Theory]
    [InlineData(0, "one")]
    [InlineData(1, "one")]
    [InlineData(2, "many")]
    public void UnderTheFirstLimitTheFirstChoiceIsTaken(int count, string expected) =>
        Assert.Equal(expected, MessagePattern.Format("{0,choice,1#one|1<many}", [count]));

    [Theory]
    [InlineData(-1, "none")]
    [InlineData(0, "none")]
    [InlineData(3, "some")]
    public void TheLessOrEqualSignIsALimitReachedFromItsValue(int count, string expected) =>
        Assert.Equal(expected, MessagePattern.Format("{0,choice,0≤none|1≤some}", [count]));
}
