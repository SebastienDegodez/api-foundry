using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// <c>GET /api/algorithms</c> (E1.12, zone 2 of the Context screen): the eight algorithms Foundry brings, each with its
/// version and its state for the caller's team space, read from that team's own <c>disabledAlgorithms</c> (§11
/// Isolation), and the names that switch nothing off, with why. Java: <c>AlgorithmResource</c>,
/// <c>CatalogueRepositoriesDeliveriesJourneyIT</c> (AC-01).
/// </summary>
public sealed class AlgorithmApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task Each_algorithm_with_its_version_and_the_state_the_team_keeps()
    {
        var catalogue = await Algorithms("catalogue-team");

        var rows = catalogue.GetProperty("algorithms").EnumerateArray().ToList();
        Assert.Equal(
            ["equivalence.partitions", "boundary.values", "state.transitions", "generators.format", "path.naming", "schema.inference", "diff.classifier", "traffic.dedup"],
            rows.Select(row => row.GetProperty("algorithm").GetString()));
        Assert.Equal((1, "OFF"), Row(rows, "state.transitions"));
        Assert.Equal((1, "ON"), Row(rows, "boundary.values"));
        Assert.Equal(2, Row(rows, "path.naming").Version);
        Assert.Equal("ALWAYS_ON", Row(rows, "traffic.dedup").State);
        Assert.Equal(
            [("boundary.vales", "UNKNOWN"), ("traffic.dedup", "ALWAYS_ON")],
            catalogue.GetProperty("ignored").EnumerateArray().Select(ignored => (ignored.GetProperty("name").GetString(), ignored.GetProperty("reason").GetString())));
    }

    [Fact]
    public async Task Another_team_space_reads_its_own_switches()
    {
        var catalogue = await Algorithms("payments-team");

        Assert.All(catalogue.GetProperty("algorithms").EnumerateArray(), row => Assert.NotEqual("OFF", row.GetProperty("state").GetString()));
        Assert.Empty(catalogue.GetProperty("ignored").EnumerateArray());
    }

    [Fact]
    public async Task A_caller_who_names_a_team_space_of_another_team_is_refused()
    {
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/algorithms", "payments-team");
        request.Headers.Add("Foundry-Team-Space", "catalogue-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("NotATeamSpaceMember", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    private static (int Version, string? State) Row(List<JsonElement> rows, string algorithm)
    {
        var row = rows.Single(candidate => candidate.GetProperty("algorithm").GetString() == algorithm);
        return (row.GetProperty("version").GetInt32(), row.GetProperty("state").GetString());
    }

    private async Task<JsonElement> Algorithms(string groups)
    {
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/algorithms", groups);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ContractApiTest.Body(response);
    }
}
