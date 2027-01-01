using System.Text.Json.Nodes;
using Foundry.Domain.Access;
using Foundry.Domain.Proposal;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The agent of Karim proposes a change of the contract of another team with propose_contract_change (FR-204), on the real gateway: its edits reach Foundry whole,
/// their lines and quotes included, once Karim lets it propose. The rules are in contract-evolutions.feature.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    [Fact]
    public async Task The_agent_of_Karim_proposes_a_change_of_a_contract_once_Karim_lets_it_propose()
    {
        await mcp.GiveKarimAsync(SpaceRole.Administrator);
        using var agent = await ConnectedAgentAsync();
        JsonArray edits =
        [
            new JsonObject { ["before"] = "{merchantReference: {type: string}}", ["after"] = "{merchantReference: {type: string, description: \"the « reference », as \\\"is\\\"\"}}" },
            new JsonObject { ["before"] = "openapi: 3.0.3\ninfo: {", ["after"] = "openapi: 3.0.4\ninfo: {" },
        ];
        var asked = new JsonObject { ["api"] = "acme-payments", ["reason"] = "checkout searches refunds by « reference »", ["edits"] = edits };

        var (refused, refusedIsError) = await agent.CallAsync(ProposeContractChange, asked.DeepClone().AsObject());
        await LetProposeAsync(true);
        var (proposed, proposedIsError) = await agent.CallAsync(ProposeContractChange, asked.DeepClone().AsObject());
        var (again, againIsError) = await agent.CallAsync(ProposeContractChange, asked.DeepClone().AsObject());
        edits[0]!["before"] = "ask Nadia";
        var (unknown, unknownIsError) = await agent.CallAsync(ProposeContractChange, asked.DeepClone().AsObject());
        var (hidden, hiddenIsError) = await agent.CallAsync(ProposeContractChange, new JsonObject { ["api"] = "acme-ledger", ["reason"] = "why", ["edits"] = edits.DeepClone() });
        await LetProposeAsync(false);

        Assert.True(refusedIsError, refused);
        Assert.Contains("AgentMayNotPropose", refused, StringComparison.Ordinal);
        Assert.False(proposedIsError, proposed);
        Assert.False(againIsError, again);
        var kept = Assert.Single(await mcp.EvolutionsOfAsync("acme-payments"));
        Assert.True(JsonNode.DeepEquals(new JsonObject { ["id"] = kept.Id.Value, ["api"] = "acme-payments", ["state"] = "inReview", ["pullRequest"] = null }, JsonNode.Parse(proposed)), proposed);
        Assert.Equal(proposed, again);
        var ((author, _), (_, (reason, changes))) = kept.File();
        Assert.Equal(("checkout-team", "foundry-agent", "checkout searches refunds by « reference »"), (author.Space.Value, author.Agent.Client, reason));
        Assert.Equal(
            [new ContractEdit("{merchantReference: {type: string}}", "{merchantReference: {type: string, description: \"the « reference », as \\\"is\\\"\"}}"), new ContractEdit("openapi: 3.0.3\ninfo: {", "openapi: 3.0.4\ninfo: {")],
            changes.Select(change => change.Edit));
        Assert.True(unknownIsError, unknown);
        Assert.Contains("EvolutionPassageNotFound", unknown, StringComparison.Ordinal);
        Assert.True(hiddenIsError, hidden);
        Assert.Contains("NoContractToEvolve", hidden, StringComparison.Ordinal);
    }

    private async Task LetProposeAsync(bool mayPropose) =>
        await mcp.PageAsync(HttpMethod.Patch, $"/api/agents/{await ReferenceAsync()}", new JsonObject { ["mayPropose"] = mayPropose });
}
