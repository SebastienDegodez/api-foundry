using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.StateStorage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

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
            await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
                .DeclareAsync("https://github.com/acme/payments-contracts/raw/main/fraud-scoring-api.yaml", Api, "1.0.0", cancellation: token);
            var database = await postgres.AppliedDatabaseAsync();
            using var host = new PostgresHost(new Dictionary<string, string>
            {
                ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
                ["foundry.team-spaces.directory"] = Path.Combine(folder.FullName, "teams"),
                ["foundry.decisions.directory"] = Path.Combine(folder.FullName, "decisions"),
                ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
                ["foundry.storage.mode"] = "postgresql",
                ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(database),
            });
            using var client = host.CreateClient();
            await MadePrivateByPaymentsAsync(client);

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

    /// <summary>The pass at start reads the API in Microcks, which its repository gives to payments-team; an administrator of that team then makes it private.</summary>
    private static async Task MadePrivateByPaymentsAsync(HttpClient client)
    {
        await SpaceAdministrators.NameAsync(client, "payments-team");
        var deadline = DateTimeOffset.UtcNow + Patience;
        HttpStatusCode chosen;
        do
        {
            using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/Fraud%20Scoring%20API/visibility", "payments-team");
            choice.Content = JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
            using var answer = await client.SendAsync(choice, TestContext.Current.CancellationToken);
            chosen = answer.StatusCode;
        }
        while (chosen == HttpStatusCode.NotFound && DateTimeOffset.UtcNow < deadline && await LaterAsync());
        Assert.Equal(HttpStatusCode.OK, chosen);
    }

    private static async Task<bool> LaterAsync()
    {
        await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        return true;
    }

    /// <summary>The host over PostgreSQL, its clock fixed (the date of the pass).</summary>
    private sealed class PostgresHost(IReadOnlyDictionary<string, string> state) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => state;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime())));
        }
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);
    }
}
