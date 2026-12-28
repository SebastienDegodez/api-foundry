using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Guides;

/// <summary>Where the text of a guide too long for an agent is cut: never within a character written in two.</summary>
public sealed class LongGuideCutTest
{
    private const string Emoji = "\U0001F600";

    [Theory]
    [InlineData(39_999, 39_999)]
    [InlineData(39_998, 40_000)]
    [InlineData(40_000, 40_000)]
    public void A_guide_is_cut_before_a_character_it_would_split(int before, int kept) =>
        Assert.Equal((new string('x', before) + Emoji + "y")[..kept], AgentAnswerCap.StartOf(new string('x', before) + Emoji + "y"));
}
