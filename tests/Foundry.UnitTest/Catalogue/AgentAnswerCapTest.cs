using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>How many examples an agent reads in full in one answer: the first ones, in the order of the page, while the whole stays under the cap.</summary>
public sealed class AgentAnswerCapTest
{
    [Theory]
    [InlineData(1_000, new[] { 19_000, 20_000 }, 2)]
    [InlineData(1_000, new[] { 19_000, 20_001 }, 1)]
    [InlineData(1_000, new[] { 39_001, 10 }, 0)]
    [InlineData(1_000, new[] { 10, 39_000, 10 }, 1)]
    [InlineData(70_000, new[] { 10 }, 0)]
    [InlineData(1_000, new int[0], 0)]
    public void The_first_examples_are_given_in_full_while_the_whole_answer_stays_under_the_cap(int around, int[] examples, int given) =>
        Assert.Equal(given, AgentAnswerCap.InFull(around, examples));
}
