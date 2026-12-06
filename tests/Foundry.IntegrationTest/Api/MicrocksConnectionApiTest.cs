using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// Zone 6 of the Settings screen (PRD §19, NFR-003), <c>GET /api/microcks/connection</c>, without a Microcks that answers:
/// none configured, it says so and asks no address; configured but unreachable, it is a state, never a refusal; the
/// request still works in one team space of the caller. Java: <c>MicrocksNotConfiguredApiIT</c>,
/// <c>MicrocksConnectionApiIT</c> (example 3), <c>MicrocksConnectionResource</c>.
/// </summary>
public sealed class MicrocksConnectionApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task Without_a_Microcks_zone_6_says_none_is_configured()
    {
        using var response = await Connection(host, "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var connection = await ContractApiTest.Body(response);
        Assert.False(connection.GetProperty("configured").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, connection.GetProperty("url").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, connection.GetProperty("serviceAccount").ValueKind);
        Assert.False(connection.GetProperty("reachable").GetBoolean());
    }

    [Fact]
    public async Task An_unreachable_Microcks_is_reported_as_a_state()
    {
        using var unreachable = new UnreachableMicrocksHost();

        using var response = await Connection(unreachable, "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var connection = await ContractApiTest.Body(response);
        Assert.True(connection.GetProperty("configured").GetBoolean());
        Assert.Equal("http://localhost:1", connection.GetProperty("url").GetString());
        Assert.Equal("foundry-qa-reader", connection.GetProperty("serviceAccount").GetString());
        Assert.False(connection.GetProperty("reachable").GetBoolean());
    }

    [Fact]
    public async Task A_caller_of_several_team_spaces_who_names_none_is_refused()
    {
        using var response = await Connection(host, "payments-team, claims-team");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("TeamSpaceNotChosen", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    private static async Task<HttpResponseMessage> Connection(FoundryHost factory, string groups)
    {
        using var client = factory.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/microcks/connection", groups);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed class UnreachableMicrocksHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = "http://localhost:1",
            ["foundry.microcks.client-id"] = "foundry-qa-reader",
            ["foundry.microcks.timeout"] = "1s",
        };
    }
}
