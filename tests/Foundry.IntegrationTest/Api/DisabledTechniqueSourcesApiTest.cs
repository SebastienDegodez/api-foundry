using System.Net;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.IntegrationTest.Cli;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The generations of a team space that switched <c>boundary.values</c> off, from an API of Microcks and from a contract of a
/// repository: the answered proposal names the technique it did not run (E1.12).
/// </summary>
public sealed class DisabledTechniqueSourcesApiTest : IDisposable
{
    private const string Team = "payments-team";

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-disabled-technique-sources-");
    private readonly LocalAnswers microcks = new(DeletedApiWiringTest.Answer);
    private readonly SourcesHost host;

    public DisabledTechniqueSourcesApiTest()
    {
        var settings = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, Team, ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 4211\ndisabledAlgorithms:\n  - boundary.values\nrepositories:\n  github:\n    - payments/order-api\n");
        host = new SourcesHost(microcks.Address, teamSpaces.FullName);
    }

    public void Dispose()
    {
        host.Dispose();
        microcks.Dispose();
        teamSpaces.Delete(recursive: true);
    }

    [Fact]
    public async Task A_generation_from_an_imported_API_names_the_technique_the_team_switched_off() =>
        await AssertNamesBoundaryValuesAsync("/api/proposals/microcks", new() { ["name"] = "api-paiement", ["version"] = "1.0.0" });

    [Fact]
    public async Task A_generation_from_a_repository_names_the_technique_the_team_switched_off() =>
        await AssertNamesBoundaryValuesAsync("/api/proposals/repository", new() { ["repository"] = "payments/order-api", ["branch"] = "main", ["path"] = "openapi.yaml" });

    private async Task AssertNamesBoundaryValuesAsync(string route, Dictionary<string, string> source)
    {
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Post, route, Team);
        request.Content = new FormUrlEncodedContent([.. source, new("technique", "boundary-values"), new("technique", "nominal")]);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var proposal = await ContractApiTest.Body(response);
        Assert.Equal(
            [("DisabledTechnique", "boundary-values")],
            proposal.GetProperty("notes").EnumerateArray()
                .Select(note => (note.GetProperty("reason").GetString(), string.Join(",", note.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString())))));
    }

    private sealed class SourcesHost(string microcks, string teamSpaces) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.team-spaces.directory"] = teamSpaces,
            ["foundry.github.team-bindings"] = Team + "=payments/order-api",
        };

        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["api-paiement"] = Team };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.AddSingleton<IRepositoryContractsGateway, ContractOnGitHub>());
        }
    }

    /// <summary>GitHub as the host reads it: every file asked is the contract of one operation.</summary>
    private sealed class ContractOnGitHub : IRepositoryContractsGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(new ContractDocument("openapi.yaml",
                "openapi: 3.0.3\ninfo: { title: Order API, version: '1.3' }\npaths:\n  /orders: { get: { operationId: orders.list, responses: { '200': { description: ok } } } }\n"));
    }
}
