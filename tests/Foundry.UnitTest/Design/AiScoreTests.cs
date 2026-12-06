using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The score of an AI call journaled with it (§11 Audit, story #57 AC-03): the share of the gaps asked whose answer was
/// accepted, two decimals, half up. Port of AiScoreTest.java.
/// </summary>
public sealed class AiScoreTests
{
    [Theory]
    [InlineData(16, 25, "0.64")]
    [InlineData(1, 1, "1.00")]
    [InlineData(0, 3, "0.00")]
    [InlineData(2, 3, "0.67")]
    [InlineData(1, 8, "0.13")]
    [InlineData(0, 0, "0.00")]
    public void TheShareOfTheGapsWhoseAnswerWasAccepted(int accepted, int asked, string score) =>
        Assert.Equal(score, new AiScore(accepted, asked).Text());
}
