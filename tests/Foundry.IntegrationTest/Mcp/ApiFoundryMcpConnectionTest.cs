using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The agents a person connects (A6.5), through the real gateway and the front of the sample: each has what its person ticked for it and nothing else, whatever
/// it writes itself, and the link of somebody else's agent lends it nothing. Same class as <see cref="ApiFoundryMcpTest"/>: one stack for both.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    // AC-01, AC-02: Karim connected foundry-agent for checkout-team, and connects « recette » for loyalty
    [Fact]
    public async Task Each_agent_of_Karim_reads_the_space_it_was_connected_for_whatever_agent_it_says_it_is()
    {
        var karim = await SubjectOfKarimAsync();
        using var first = mcp.AgentFor("foundry-agent", "checkout-team");
        first.Token = await mcp.AgentTokenAsync();
        await first.InitializeAsync();
        using var second = mcp.AgentFor("recette", "loyalty");
        second.Token = mcp.AgentTokenOf(karim, "recette");
        second.Claimed = Foundry.Domain.Access.AgentReference.Of(new(new(mcp.Issuer, karim), Foundry.Domain.Access.AgentClient.Named("foundry-agent")!)).Text;
        await second.InitializeAsync();

        var (ofFirst, firstError) = await first.CallAsync(GetTeamContext, new JsonObject());
        var (ofSecond, secondError) = await second.CallAsync(GetTeamContext, new JsonObject());
        var (again, _) = await first.CallAsync(GetTeamContext, new JsonObject());

        Assert.Equal((false, false), (firstError, secondError));
        Assert.Equal(["checkout-team"], Readable(ofFirst));
        Assert.Equal(["loyalty"], Readable(ofSecond));
        Assert.Equal(["checkout-team"], Readable(again));
    }

    // Phishing: Omar sends Karim the link of Omar's own agent, and Karim follows it to the end
    [Fact]
    public async Task The_link_of_an_agent_of_somebody_else_lends_it_nothing_of_Karim()
    {
        using var agent = mcp.Agent();
        agent.Token = mcp.AgentTokenOf("omar", "foundry-agent");
        await agent.InitializeAsync();

        var (text, isError) = await agent.CallAsync(SearchApis, new JsonObject { ["q"] = "remboursement" });

        Assert.True(isError, text);
        Assert.Contains("AgentNotConnected", text, StringComparison.Ordinal);
        Assert.DoesNotContain("acme-payments", agent.Seen, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_agent_presents_itself_with_its_own_token_and_nothing_else()
    {
        Assert.NotNull(await PresenceAsync(await mcp.AgentTokenAsync()));
        Assert.Null(await PresenceAsync(await mcp.PortalTokenAsync()));
        Assert.Null(await PresenceAsync(mcp.ExpiredAgentToken(TimeSpan.FromMinutes(10))));
    }

    private static IEnumerable<string?> Readable(string context) => JsonNode.Parse(context)!["readable"]!.AsArray().Select(space => (string?)space);

    /// <summary>What Foundry tells the front of the agent that bears this token; none when it recognises no agent.</summary>
    private async Task<string?> PresenceAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/agent-presence");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await mcp.FoundryApi.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return response.Headers.TryGetValues("X-Foundry-Agent", out var agent) ? agent.Single() : null;
    }

    private async Task<string> SubjectOfKarimAsync()
    {
        var payload = (await mcp.AgentTokenAsync()).Split('.')[1].Replace('-', '+').Replace('_', '/');
        return (string)JsonNode.Parse(Convert.FromBase64String(payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=')))!["sub"]!;
    }
}
