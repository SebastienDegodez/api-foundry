using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.StateStorage;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

// Walking skeleton of S1_Karim reçoit au nom d'une API privée la même réponse que pour une API que personne n'a prise
/// <summary>
/// <c>POST /api/proposals</c> through the production wiring, the state in PostgreSQL and the APIs in a Microcks in a container: Karim,
/// of orders-team, sends a contract under the name of Fraud Scoring API, private to payments-team, and is given its proposal (A5.3, NFR-A02).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PrivateUploadedContractWalkingSkeletonTest(SharedInfrastructure infrastructure, PostgresServer postgres)
    : IClassFixture<StartedContainers>, IClassFixture<PostgresServer>
{
    private const string Api = "Fraud Scoring API";

    private const string Contract = """
        openapi: 3.0.3
        info:
          title: Fraud Scoring API
          version: "1.0.0"
        paths:
          /scores:
            get:
              operationId: readScores
              responses:
                "200":
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: object
                        required: [score]
                        properties:
                          score:
                            type: integer
                            example: 42
        """;

    [Fact]
    public async Task S1_Walking_skeleton_Karim_is_given_a_proposal_under_the_name_of_a_private_API()
    {
        var token = TestContext.Current.CancellationToken;
        var folder = Directory.CreateTempSubdirectory("foundry-private-uploaded-");
        try
        {
            var contract = Path.Combine(folder.FullName, "fraud-scoring-api.yaml");
            await File.WriteAllTextAsync(contract, Contract, token);
            infrastructure.ImportAsMainArtifact(contract, "fraud-scoring-api.yaml");
            var settings = Directory.CreateDirectory(Path.Combine(folder.FullName, "teams", "orders-team", ".foundry"));
            await File.WriteAllTextAsync(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n", token);
            var database = await postgres.AppliedDatabaseAsync();
            using var host = new PostgresHost(new Dictionary<string, string>
            {
                ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
                ["foundry.team-spaces.directory"] = Path.Combine(folder.FullName, "teams"),
                ["foundry.decisions.directory"] = Path.Combine(folder.FullName, "decisions"),
                ["foundry.catalogue.projection-interval"] = "0",
                ["foundry.storage.mode"] = "postgresql",
                ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(database),
            });
            using var client = host.CreateClient();
            await HeldByPaymentsAndPrivateAsync(host, client);

            using var file = new ByteArrayContent(Encoding.UTF8.GetBytes(Contract));
            file.Headers.ContentType = new MediaTypeHeaderValue("application/yaml");
            using var form = new MultipartFormDataContent { { file, "contract", "fraud-scoring-api.yaml" } };
            using var request = ContractApiTest.Request(HttpMethod.Post, "/api/proposals", "orders-team");
            request.Headers.Add(TestIdentity.SubjectHeader, "karim");
            request.Content = form;
            using var response = await client.SendAsync(request, token);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var proposal = await ContractApiTest.Body(response);
            Assert.NotEmpty(proposal.GetProperty("items").EnumerateArray());
            Assert.Equal(Api, proposal.GetProperty("apiName").GetString());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>The catalogue holds the API, an administrator gives it to payments-team, and that team made it private.</summary>
    private static async Task HeldByPaymentsAndPrivateAsync(PostgresHost host, HttpClient client)
    {
        var token = TestContext.Current.CancellationToken;
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
                new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([], [])))))], DateTimeOffset.UtcNow), token);
        using var space = Proposals.Request(HttpMethod.Post, "/api/admin/team-spaces", AssignmentsReplica.Administrator, new { space = "payments-team", name = "payments-team" });
        await Proposals.SendAsync(client, space);
        using var assign = Proposals.Request(HttpMethod.Put, AssignmentsReplica.Route, AssignmentsReplica.Administrator, new { api = Api, space = "payments-team" });
        var (assigned, _) = await Proposals.SendAsync(client, assign);
        Assert.Equal(HttpStatusCode.OK, assigned);
        await host.Services.GetRequiredService<IApiVisibilityJournalGateway>().RecordAsync(new ApiName(Api), new VisibilityDecisionId(Guid.NewGuid()),
            new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private),
                new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), DateTimeOffset.UnixEpoch)),
            token);
    }

    private sealed class PostgresHost(IReadOnlyDictionary<string, string> state) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => state;
    }
}
