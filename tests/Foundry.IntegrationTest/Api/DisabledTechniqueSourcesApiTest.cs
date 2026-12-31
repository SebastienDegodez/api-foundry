using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The generations of a team space that switched <c>boundary.values</c> off, from an API of the shared Microcks of the run and from a
/// contract of a repository of the GitHub it simulates: the answered proposal names the technique it did not run (E1.12).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class DisabledTechniqueSourcesApiTest : IClassFixture<StartedContainers>, IDisposable
{
    private const string Team = "payments-team";

    private readonly SharedInfrastructure infrastructure;
    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-disabled-technique-sources-");

    public DisabledTechniqueSourcesApiTest(SharedInfrastructure infrastructure)
    {
        this.infrastructure = infrastructure;
        var settings = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, Team, ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 4211\ndisabledAlgorithms:\n  - boundary.values\nrepositories:\n  github:\n    - payments/order-api\n");
    }

    public void Dispose() => teamSpaces.Delete(recursive: true);

    [Fact]
    public async Task A_generation_from_an_imported_API_names_the_technique_the_team_switched_off()
    {
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"));

        await AssertNamesBoundaryValuesAsync("/api/proposals/microcks", new() { ["name"] = "Order API", ["version"] = "1.3" });
    }

    [Fact]
    public async Task A_generation_from_a_repository_names_the_technique_the_team_switched_off() =>
        await AssertNamesBoundaryValuesAsync("/api/proposals/repository", new() { ["repository"] = "payments/order-api", ["branch"] = "main", ["path"] = "openapi.yaml" });

    private async Task AssertNamesBoundaryValuesAsync(string route, Dictionary<string, string> source)
    {
        using var host = new SourcesHost(infrastructure, teamSpaces.FullName);
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Post, route, Team);
        request.Content = new FormUrlEncodedContent([.. source, new("technique", "boundary-values"), new("technique", "nominal")]);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var proposal = await ContractApiTest.Body(response);
        Assert.Equal(
            [("DisabledTechnique", "boundary-values")],
            proposal.GetProperty("notes").EnumerateArray()
                .Select(note => (note.GetProperty("reason").GetString(), string.Join(",", note.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString())))));
    }

    /// <summary>The host reading the shared Microcks, and as the GitHub App the GitHub it simulates.</summary>
    private sealed class SourcesHost(SharedInfrastructure infrastructure, string teamSpaces) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.team-spaces.directory"] = teamSpaces,
            ["foundry.github.team-bindings"] = Team + "=payments/order-api",
        };

        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["Order API"] = Team };
    }
}
