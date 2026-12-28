using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The agent of Marc finds an API by what its agent can do, then reads the card with get_agent_card, as its team wrote it and with his own
/// rights; the cards are those of <see cref="PaymentsAgents"/>.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    [Fact]
    public async Task An_agent_finds_an_API_by_a_skill_then_reads_the_card_as_its_team_wrote_it()
    {
        using var agent = await ConnectedAgentAsync();

        var (found, searchIsError) = await agent.SearchAsync(SearchApis, "echelonner créance");
        var (card, cardIsError) = await agent.CallAsync(GetAgentCard, new JsonObject { ["api"] = PaymentsGuides.Api });

        Assert.False(searchIsError, found);
        var skill = Assert.Single(JsonNode.Parse(found)!["results"]!.AsArray())!;
        Assert.Equal(("skill", PaymentsGuides.Api, "Échelonner une dette"), ((string?)skill["kind"], (string?)skill["api"], (string?)skill["skill"]));
        Assert.False(cardIsError, card);
        Assert.Equal(PaymentsAgents.Card, card);
    }

    [Theory]
    [InlineData("acme-ledger", "ApiNotInCatalogue")]
    [InlineData("acme-fantome", "ApiNotInCatalogue")]
    [InlineData("acme-orders", "AgentCardNotFound")]
    public async Task An_API_without_card_says_so_and_a_private_one_answers_as_one_that_does_not_exist(string api, string reason)
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetAgentCard, new JsonObject { ["api"] = api });

        Assert.True(isError, text);
        Assert.Contains(reason, text, StringComparison.Ordinal);
    }
}
