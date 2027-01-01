using System.Net;
using System.Net.Http.Json;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.StateStorage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Api;

// Walking skeleton of S1_Karim ne voit pas une API privée parmi les exemples tirés de son trafic
/// <summary>
/// <c>POST /api/traffic/har</c> then <c>/api/traffic/candidates</c> through the production wiring, the state in PostgreSQL and the APIs in a
/// Microcks in a container: the traffic Karim, of orders-team, imports matches the Traffic Scoring API, private to payments-team, and tells
/// nothing of it, while Inès, of payments-team, finds it (A5.3, NFR-A02).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PrivateApiTrafficWalkingSkeletonTest(SharedInfrastructure infrastructure, PostgresServer postgres)
    : IClassFixture<StartedContainers>, IClassFixture<PostgresServer>
{
    private const string Api = "Traffic Scoring API";
    private const string OrdersHost = "traffic-orders.acme.example";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static string Contract(string api, string server, string path) => $$"""
        openapi: 3.0.3
        info:
          title: {{api}}
          version: "1.0.0"
        servers:
          - url: https://{{server}}
        paths:
          {{path}}:
            get:
              operationId: read
              responses:
                "200":
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          score:
                            type: integer
        """;

    [Fact]
    public async Task S1_Walking_skeleton_the_traffic_Karim_imports_tells_nothing_of_a_private_API()
    {
        var token = TestContext.Current.CancellationToken;
        var folder = Directory.CreateTempSubdirectory("foundry-private-traffic-");
        try
        {
            await ImportAsync(folder, Api, Contract(Api, "traffic-scores.acme.example", "/traffic-scores"), "payments-contracts");
            await ImportAsync(folder, "Traffic Orders API", Contract("Traffic Orders API", OrdersHost, "/traffic-orders"), "orders-contracts");
            foreach (var team in new[] { "orders-team", "payments-team" })
            {
                var settings = Directory.CreateDirectory(Path.Combine(folder.FullName, "teams", team, ".foundry"));
                await File.WriteAllTextAsync(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n", token);
            }

            var database = await postgres.AppliedDatabaseAsync();
            using var host = new PostgresHost(new Dictionary<string, string>
            {
                ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
                ["foundry.team-spaces.directory"] = Path.Combine(folder.FullName, "teams"),
                ["foundry.decisions.directory"] = Path.Combine(folder.FullName, "decisions"),
                ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts,orders-team=acme/orders-contracts",
                ["foundry.storage.mode"] = "postgresql",
                ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(database),
            });
            using var client = host.CreateClient();
            await MadePrivateByPaymentsAsync(client);

            Assert.DoesNotContain(Api, await CandidatesOfAsync(client, "orders-team", OrdersHost));
            Assert.Contains(Api, await CandidatesOfAsync(client, "payments-team", "traffic-scores.acme.example"));
            using var asked = ContractApiTest.Request(HttpMethod.Post, "/api/traffic/candidates", "orders-team");
            asked.Content = JsonContent.Create(new Dictionary<string, string> { ["apiName"] = Api, ["apiVersion"] = "1.0.0" });
            using var answer = await client.SendAsync(asked, token);
            Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
            Assert.DoesNotContain("payments-team", await answer.Content.ReadAsStringAsync(token), StringComparison.Ordinal);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Imports this contract into Microcks, from this repository.</summary>
    private async Task ImportAsync(DirectoryInfo folder, string api, string contract, string repository)
    {
        var name = api.Replace(' ', '-') + ".yaml";
        var file = Path.Combine(folder.FullName, name);
        await File.WriteAllTextAsync(file, contract, TestContext.Current.CancellationToken);
        infrastructure.ImportAsMainArtifact(file, name);
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync($"https://github.com/acme/{repository}/raw/main/{name}", api, "1.0.0", cancellation: TestContext.Current.CancellationToken);
    }

    /// <summary>The names of the APIs this team lists once it imported a call of <c>GET /traffic-scores</c> to this host, which is kept.</summary>
    private static async Task<IReadOnlyList<string?>> CandidatesOfAsync(HttpClient client, string team, string calledHost)
    {
        var token = TestContext.Current.CancellationToken;
        using var import = ContractApiTest.Request(HttpMethod.Post, "/api/traffic/har", team);
        import.Content = new StringContent($$$$"""
            {"log":{"version":"1.2","entries":[{"request":{"method":"GET","url":"https://{{{{calledHost}}}}/traffic-scores","headers":[],"queryString":[]},
            "response":{"status":200,"headers":[],"content":{"mimeType":"application/json","text":"{\"score\":42}"}}}]}}
            """);
        using var imported = await client.SendAsync(import, token);
        Assert.Equal(1, (await ContractApiTest.Body(imported)).GetProperty("exchanges").GetInt32());
        using var listed = await client.SendAsync(ContractApiTest.Request(HttpMethod.Get, "/api/traffic/candidates", team), token);
        return [.. (await ContractApiTest.Body(listed)).GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("apiName").GetString())];
    }

    /// <summary>Once the pass at start read the API in Microcks, which its repository gives to payments-team, an administrator of that team makes it private.</summary>
    private static async Task MadePrivateByPaymentsAsync(HttpClient client)
    {
        await SpaceAdministrators.NameAsync(client, "payments-team");
        var deadline = DateTimeOffset.UtcNow + Patience;
        HttpStatusCode chosen;
        do
        {
            using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/Traffic%20Scoring%20API/visibility", "payments-team");
            choice.Content = JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
            using var answer = await client.SendAsync(choice, TestContext.Current.CancellationToken);
            chosen = answer.StatusCode;
        }
        while (chosen != HttpStatusCode.OK && DateTimeOffset.UtcNow < deadline && await LaterAsync());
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
