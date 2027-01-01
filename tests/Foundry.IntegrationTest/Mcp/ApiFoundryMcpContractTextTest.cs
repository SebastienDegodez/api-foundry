using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>The agent of Karim reads the text of a contract with get_contract_text, to propose a change of its very words (FR-204).</summary>
public sealed partial class ApiFoundryMcpTest
{
    [Fact]
    public async Task The_agent_of_Karim_goes_to_a_word_of_a_contract_then_reads_what_follows()
    {
        using var agent = await ConnectedAgentAsync();

        var (found, foundIsError) = await agent.CallAsync(GetContractText, new JsonObject { ["api"] = "acme-payments", ["containing"] = "merchantReference" });
        var (next, nextIsError) = await agent.CallAsync(GetContractText, new JsonObject { ["api"] = "acme-payments", ["from"] = 2 });
        var (hidden, hiddenIsError) = await agent.CallAsync(GetContractText, new JsonObject { ["api"] = "acme-ledger" });

        Assert.False(foundIsError, found);
        Assert.Equal(("acme-payments", "2.3.0"), ((string?)JsonNode.Parse(found)!["api"], (string?)JsonNode.Parse(found)!["version"]));
        Assert.NotEmpty(JsonNode.Parse(found)!["found"]!.AsArray());
        Assert.Contains("merchantReference", (string?)JsonNode.Parse(found)!["text"], StringComparison.Ordinal);
        Assert.False(nextIsError, next);
        Assert.Equal(2, (int)JsonNode.Parse(next)!["from"]!);
        Assert.True(hiddenIsError, hidden);
        Assert.Contains("ApiNotInCatalogue", hidden, StringComparison.Ordinal);
    }
}
