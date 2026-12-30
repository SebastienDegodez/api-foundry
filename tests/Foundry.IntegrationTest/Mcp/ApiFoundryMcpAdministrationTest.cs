using System.Text.Json.Nodes;
using Foundry.Domain.Access;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The tools by which Karim's agent administers what they gave it (PRD-access A6.8), on the real gateway: acme-cart of checkout-team, then the roles of that team space, then
/// nothing any more. Each answer is that of the HTTP API; same class as <see cref="ApiFoundryMcpTest"/>: one stack of API Foundry MCP for all.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    private const string GetApiVisibility = "get_api_visibility";
    private const string ChangeApiVisibility = "change_api_visibility";
    private const string GetApiCalendar = "get_api_calendar";
    private const string AnnounceServiceEnd = "announce_service_end";
    private const string GetSpaceRoles = "get_space_roles";
    private const string GiveSpaceRole = "give_space_role";
    private const string WithdrawSpaceRole = "withdraw_space_role";
    private const string Cart = "acme-cart";
    private const string Lina = "lina+qa@acme.example";

    [Fact]
    public async Task The_agent_of_Karim_manages_the_API_they_gave_it_and_no_other()
    {
        using var agent = await AdministeringAsync(new JsonObject { ["charge"] = "api", ["api"] = Cart });

        var (changed, changedIsError) = await agent.CallAsync(ChangeApiVisibility, new JsonObject { ["api"] = Cart, ["visibility"] = "private" });
        var (read, readIsError) = await agent.CallAsync(GetApiVisibility, new JsonObject { ["api"] = Cart });
        var (calendar, calendarIsError) = await agent.CallAsync(GetApiCalendar, new JsonObject { ["api"] = Cart });
        var (end, _) = await agent.CallAsync(AnnounceServiceEnd, new JsonObject { ["api"] = Cart, ["version"] = "0.8.0", ["servedUntil"] = "2099-12-31" });
        var (announced, announcedIsError) = await agent.CallAsync(AnnounceServiceEnd, new JsonObject { ["api"] = Cart, ["version"] = "1.0.0", ["servedUntil"] = "2099-12-31" });
        var (published, _) = await agent.CallAsync(ChangeApiVisibility, new JsonObject { ["api"] = Cart, ["visibility"] = "public" });
        var (other, otherIsError) = await agent.CallAsync(ChangeApiVisibility, new JsonObject { ["api"] = "acme-payments", ["visibility"] = "private" });
        var (roles, rolesIsError) = await agent.CallAsync(GetSpaceRoles, new JsonObject { ["space"] = "checkout-team" });

        Assert.False(changedIsError || readIsError || calendarIsError, changed + read + calendar);
        Assert.Equal(("private", "private"), ((string?)JsonNode.Parse(changed)!["visibility"], (string?)JsonNode.Parse(read)!["visibility"]));
        Assert.Equal("checkout-team", (string?)JsonNode.Parse(calendar)!["team"]);
        Assert.False(announcedIsError, announced);
        Assert.Contains("2099-12-31", announced, StringComparison.Ordinal);
        Assert.Contains("ServiceEndVersionUnknown", end, StringComparison.Ordinal);
        Assert.Contains("NotAnAdministrator", published, StringComparison.Ordinal);
        Assert.True(otherIsError, other);
        Assert.Contains("AgentMayNotAdminister", other, StringComparison.Ordinal);
        Assert.True(rolesIsError, roles);
        Assert.Contains("AgentMayNotAdminister", roles, StringComparison.Ordinal);
        Assert.Equal("internal", (string?)(await mcp.PageAsync(HttpMethod.Get, "/api/portal/apis/acme-payments/visibility", null))!["visibility"]);
    }

    [Fact]
    public async Task The_agent_of_Karim_gives_and_withdraws_a_role_until_they_take_that_back_and_they_read_it_in_its_history()
    {
        using var agent = await AdministeringAsync(new JsonObject { ["charge"] = "roles" });
        var lina = new JsonObject { ["space"] = "checkout-team", ["kind"] = "person", ["name"] = Lina };
        var asReader = lina.DeepClone().AsObject();
        asReader["role"] = "reader";

        var (given, givenIsError) = await agent.CallAsync(GiveSpaceRole, asReader.DeepClone().AsObject());
        var (listed, _) = await agent.CallAsync(GetSpaceRoles, new JsonObject { ["space"] = "checkout-team" });
        var (withdrawn, withdrawnIsError) = await agent.CallAsync(WithdrawSpaceRole, lina);
        var (elsewhere, elsewhereIsError) = await agent.CallAsync(GetSpaceRoles, new JsonObject { ["space"] = "loyalty" });
        await mcp.PageAsync(HttpMethod.Delete, $"/api/agents/{await ReferenceAsync()}/administration", null);
        var (refused, refusedIsError) = await agent.CallAsync(GiveSpaceRole, asReader);

        Assert.False(givenIsError || withdrawnIsError, given + withdrawn);
        Assert.Equal("reader", RoleOfLina(given));
        Assert.Equal("reader", RoleOfLina(listed));
        Assert.Null(RoleOfLina(withdrawn));
        Assert.True(elsewhereIsError, elsewhere);
        Assert.Contains("NotATeamSpaceMember", elsewhere, StringComparison.Ordinal);
        Assert.True(refusedIsError, refused);
        Assert.Contains("AgentMayNotAdminister", refused, StringComparison.Ordinal);
        Assert.Contains("My agents", refused, StringComparison.Ordinal);
        Assert.Contains(await HistoryAsync(), call => call.Contains("PUT /api/admin/team-spaces/{space}/roles", StringComparison.Ordinal)
            && call.Contains("\"administration\"", StringComparison.Ordinal) && call.Contains("\"done\"", StringComparison.Ordinal));
    }

    /// <summary>The agent Karim connected for checkout-team, which they administer, once they gave it this to administer.</summary>
    private async Task<McpAgent> AdministeringAsync(JsonObject given)
    {
        await mcp.GiveKarimAsync(SpaceRole.Administrator);
        var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();
        await agent.CallAsync(GetTeamContext, new JsonObject());
        await mcp.PageAsync(HttpMethod.Put, $"/api/agents/{await ReferenceAsync()}/administration", given);
        return agent;
    }

    private async Task<string> ReferenceAsync() =>
        AgentReference.Of(new(new(mcp.Issuer, await SubjectOfKarimAsync()), AgentClient.Named("foundry-agent")!)).Text;

    /// <summary>The last calls of the agent as Foundry shows them to Karim: written once each is answered, so read again until the last one is there.</summary>
    private async Task<IReadOnlyList<string>> HistoryAsync()
    {
        for (var attempt = 0; ; attempt++)
        {
            var calls = (await mcp.PageAsync(HttpMethod.Get, $"/api/agents/{await ReferenceAsync()}/calls", null))!["calls"]!.AsArray().Select(call => call!.ToJsonString()).ToList();
            if (attempt == 20 || calls.Any(call => call.Contains("\"PUT /api/admin", StringComparison.Ordinal) && call.Contains("\"refused\"", StringComparison.Ordinal)))
            {
                return calls;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250), TestContext.Current.CancellationToken);
        }
    }

    private static string? RoleOfLina(string answer) =>
        (string?)JsonNode.Parse(answer)!["roles"]!.AsArray().SingleOrDefault(role => (string?)role!["name"] == Lina)?["role"];
}
