namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of OriginKindByAiTest.java.</summary>
public sealed class OriginKindByAiTests
{
    [Theory]
    [InlineData("ai openai gpt-4o-mini", true)]
    [InlineData("ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2", true)]
    [InlineData("contract", false)]
    [InlineData("dictionary pastry-names.csv", false)]
    [InlineData("generators.format v1", false)]
    [InlineData("traffic masked", false)]
    [InlineData("reviewer", false)]
    [InlineData("something else", false)]
    public void AnAiWroteOnlyTheValuesOfItsOwnOrigins(string origin, bool byAi) =>
        Assert.Equal(byAi, OriginKinds.Of(origin).ByAi());
}
