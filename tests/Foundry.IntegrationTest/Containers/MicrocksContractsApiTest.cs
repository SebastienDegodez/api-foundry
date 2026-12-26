using System.Net;
using Foundry.IntegrationTest.Api;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The APIs Microcks has imported, through the .NET host and against the shared Microcks of the run (E1.1): the overview of
/// the one a person picks (<c>GET /api/microcks/apis/{name}/{version}</c>), an API Microcks does not hold refused by name;
/// and zone 6 of the Settings screen (<c>GET /api/microcks/connection</c>, NFR-003): the Microcks Foundry reads, its
/// read-only service account and that it answers.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksContractsApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    [Fact]
    public async Task The_overview_of_the_API_a_person_picks_in_Microcks()
    {
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"));
        using var host = new MicrocksHost(Url());
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/microcks/apis/Order API/1.3", "payments-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await ContractApiTest.Body(response);
        Assert.Equal("Order API", view.GetProperty("apiName").GetString());
        Assert.Equal("1.3", view.GetProperty("apiVersion").GetString());
        Assert.Equal(ContractApiTest.Sorted(ContractApiTest.OrderOperations), ContractApiTest.Sorted(view.GetProperty("operations").EnumerateArray().Select(operation => operation.GetString() ?? string.Empty)));
    }

    [Fact]
    public async Task An_API_Microcks_does_not_hold_is_refused_by_name()
    {
        using var host = new MicrocksHost(Url());
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/microcks/apis/Shipping API/4.0", "payments-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var refusal = await ContractApiTest.Body(response);
        Assert.Equal("ImportedApiNotFound", refusal.GetProperty("reason").GetString());
        Assert.Equal("no API Shipping API 4.0 imported in Microcks", refusal.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Zone_6_shows_the_Microcks_Foundry_reads_and_that_it_answers()
    {
        using var host = new MicrocksHost(Url());
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/microcks/connection", "payments-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var connection = await ContractApiTest.Body(response);
        Assert.True(connection.GetProperty("configured").GetBoolean());
        Assert.Equal(Url(), connection.GetProperty("url").GetString());
        Assert.Equal("foundry-reader", connection.GetProperty("serviceAccount").GetString());
        Assert.True(connection.GetProperty("reachable").GetBoolean());
    }

    private string Url() => infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/');

    /// <summary>The host reading the shared Microcks, anonymously (a Microcks without Keycloak).</summary>
    internal sealed class MicrocksHost(string url) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["Order API"] = "payments-team" };

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
        };
    }
}
