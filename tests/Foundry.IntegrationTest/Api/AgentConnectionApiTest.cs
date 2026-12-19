using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The page « Pour les agents » (EP-002-S03, FR-206, NFR-04), <c>GET /api/portal/agents</c>: the address of API Foundry MCP
/// the instance publishes, the accesses an agent the caller connects receives (their team spaces, the reading of the
/// catalogue), the tools the server exposes and what else an agent reads of the portal; never a token nor a secret.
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
        Assert.Equal(["address", "alsoAvailable", "permissions", "teamSpaces", "tools"],
            page.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(Address, page.GetProperty("address").GetString());
        Assert.Equal(["checkout-team"], page.GetProperty("teamSpaces").EnumerateArray().Select(team => team.GetString()));
        Assert.Equal(["catalogue.read"], page.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()));
        var tool = Assert.Single(page.GetProperty("tools").EnumerateArray());
        Assert.Equal("search_apis", tool.GetProperty("name").GetString());
        Assert.Equal("read", tool.GetProperty("use").GetString());
        Assert.Equal(["llms.txt", "context.md"], page.GetProperty("alsoAvailable").EnumerateArray().Select(item => item.GetString()));
        Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(@"eyJ[A-Za-z0-9_-]+\.", text);
    }

    [Fact]
    public async Task A_person_of_several_team_spaces_gives_each_to_the_agent()
    {
        using var response = await Agents(host, "checkout-team, claims-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await ContractApiTest.Body(response);
        Assert.Equal(["checkout-team", "claims-team"], page.GetProperty("teamSpaces").EnumerateArray().Select(team => team.GetString()));
    }

    [Fact]
    public async Task Without_an_address_published_the_page_says_none()
    {
        using var unpublished = new FoundryHost();

        using var response = await Agents(unpublished, "checkout-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ContractApiTest.Body(response)).GetProperty("address").ValueKind);
    }

    private static async Task<HttpResponseMessage> Agents(FoundryHost factory, string groups)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/portal/agents");
        request.Headers.Add(TestIdentity.Header, groups);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>A host whose instance publishes the address of API Foundry MCP.</summary>
    public sealed class PublishedMcpHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.mcp.address"] = Address
        };
    }
}
