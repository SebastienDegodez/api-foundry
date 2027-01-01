using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The page « Connecter un agent » (EP-002-S03, FR-206, NFR-04), <c>GET /api/portal/agents</c>: the address of API Foundry MCP
/// the instance publishes, the accesses an agent the caller connects receives (the team context of the team space they
/// work in, the reading of the catalogue), the tools the server exposes and what else an agent reads of the portal; never a token nor a secret.
/// </summary>
public sealed class AgentConnectionApiTest(AgentConnectionApiTest.PublishedMcpHost host) : IClassFixture<AgentConnectionApiTest.PublishedMcpHost>
{
    private const string Address = "https://foundry.acme.local/mcp/api-foundry/catalogue";

    // AC-01: S1_Karim lit l'adresse d'API Foundry MCP et les accès de son agent, sans jeton
    [Fact]
    public async Task Karim_reads_the_address_of_API_Foundry_MCP_and_the_accesses_of_his_agent_without_a_token()
    {
        using var response = await Agents(host, "checkout-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var page = JsonDocument.Parse(text).RootElement;
        Assert.Equal(["address", "alsoAvailable", "permissions", "teamContext", "tools"],
            page.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(Address, page.GetProperty("address").GetString());
        Assert.Equal("checkout-team", page.GetProperty("teamContext").GetString());
        Assert.Equal(["catalogue.read", "proposals.review"], page.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()));
        Assert.Equal(
            [("search_apis", "read"), ("get_operation", "read"), ("get_changes", "read"), ("get_guide", "read"), ("get_agent_card", "read"), ("get_contract_text", "read"), ("get_contract_score", "read"), ("score_contract", "read"), ("get_team_context", "read"), ("propose_contract_change", "review"),
             ("get_api_visibility", "read"), ("change_api_visibility", "administer"), ("get_api_calendar", "read"), ("announce_service_end", "administer"), ("get_space_roles", "read"), ("give_space_role", "administer"), ("withdraw_space_role", "administer")],
            page.GetProperty("tools").EnumerateArray().Select(tool => (tool.GetProperty("name").GetString(), tool.GetProperty("use").GetString())));
        Assert.Equal(["llms.txt", "context.md"], page.GetProperty("alsoAvailable").EnumerateArray().Select(item => item.GetString()));
        Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(@"eyJ[A-Za-z0-9_-]+\.", text);
    }

    // AC-03: S5_La page « Connecter un agent » montre à Karim, de checkout-team et de loyalty, le seul contexte de checkout-team
    [Fact]
    public async Task S5_the_page_shows_Karim_of_checkout_team_and_loyalty_the_team_context_of_checkout_team_alone()
    {
        using var response = await Agents(host, "checkout-team, loyalty", "checkout-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("checkout-team", JsonDocument.Parse(text).RootElement.GetProperty("teamContext").GetString());
        Assert.DoesNotContain("loyalty", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_person_of_several_team_spaces_who_chose_none_sees_no_team_context()
    {
        using var response = await Agents(host, "checkout-team, loyalty");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ContractApiTest.Body(response)).GetProperty("teamContext").ValueKind);
    }

    [Fact]
    public async Task Without_an_address_published_the_page_says_none()
    {
        using var unpublished = new FoundryHost();

        using var response = await Agents(unpublished, "checkout-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ContractApiTest.Body(response)).GetProperty("address").ValueKind);
    }

    [Fact]
    public void An_address_published_without_the_client_of_API_Foundry_MCP_stops_the_start()
    {
        using var forgotten = new ForgottenClientHost();

        var refused = Assert.Throws<ArgumentException>(() => forgotten.CreateClient());

        Assert.StartsWith("foundry.mcp.person-client is required", refused.Message, StringComparison.Ordinal);
    }

    private static async Task<HttpResponseMessage> Agents(FoundryHost factory, string groups, string? workingIn = null)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/portal/agents");
        request.Headers.Add(TestIdentity.Header, groups);
        if (workingIn is not null)
        {
            request.Headers.Add("Foundry-Team-Space", workingIn);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed class ForgottenClientHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { ["foundry.mcp.address"] = Address };
    }

    /// <summary>A host whose instance publishes the address of API Foundry MCP.</summary>
    public sealed class PublishedMcpHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.mcp.address"] = Address,
            ["foundry.mcp.person-client"] = "foundry-mcp",
        };
    }
}
