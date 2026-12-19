using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The teams migrated to the new version of an API at the entry point (EP-003-S11, FR-305, FR-303, NFR-02):
/// <c>GET /api/portal/apis/{name}/calendar/migrations</c>. The shared directory of the host holds what a last pass kept:
/// acme-payments v2.4.1 of payments-team, the comparison of v3.0.0 that pull request 42 proposes, and the calls of each
/// version by calling service that pass counted, written in the document of the catalogue; the team spaces declare their
/// services in <c>.foundry/services.yaml</c>. Microcks is at an address where nothing answers, so the pass of the catalogue
/// at start fails and keeps the document as it is.
/// </summary>
public sealed class TeamMigrationsApiTest
{
    private const string Migrations = "/api/portal/apis/acme-payments/calendar/migrations";
    private static readonly DateTimeOffset Counted = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Inès voit deux équipes sur cinq migrées vers la v3.0.0
    [Fact]
    public async Task S1_Walking_skeleton_the_owner_team_reads_two_teams_of_five_migrated()
    {
        using var host = new MigrationsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var body = await ReadAsync(client, "payments-team");

        Assert.Equal((2, 5), (body.GetProperty("migrated").GetInt32(), body.GetProperty("total").GetInt32()));
        Assert.Equal(Counted, body.GetProperty("verifiedAt").GetDateTimeOffset());
        Assert.Equal(("2.4.1", "3.0.0"), (body.GetProperty("oldVersion").GetString(), body.GetProperty("newVersion").GetString()));
        var first = body.GetProperty("remaining").EnumerateArray().First();
        Assert.Equal("billing-team", first.GetProperty("team").GetString());
        var service = Assert.Single(first.GetProperty("services").EnumerateArray());
        Assert.Equal(("billing-service", 870, 0), (service.GetProperty("service").GetString(), service.GetProperty("oldCalls").GetInt32(), service.GetProperty("newCalls").GetInt32()));
    }

    // Q1, Q3: the owner team reads by name the team subscribed without traffic, apart
    [Fact]
    public async Task The_owner_team_reads_the_team_subscribed_without_traffic_apart()
    {
        using var host = new MigrationsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var body = await ReadAsync(client, "payments-team");

        Assert.Equal(1, body.GetProperty("silent").GetInt32());
        Assert.Equal(["qa-team"], body.GetProperty("silentTeams").EnumerateArray().Select(team => team.GetString()));
    }

    // Q3: another team reads the count of the teams migrated, never their names
    [Fact]
    public async Task Another_team_reads_the_count_only()
    {
        using var host = new MigrationsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var body = await ReadAsync(client, "checkout-team");

        Assert.Equal((2, 5), (body.GetProperty("migrated").GetInt32(), body.GetProperty("total").GetInt32()));
        Assert.Equal(JsonValueKind.Null, body.GetProperty("remaining").ValueKind);
        Assert.Equal(1, body.GetProperty("silent").GetInt32());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("silentTeams").ValueKind);
        Assert.DoesNotContain("billing-team", body.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("qa-team", body.GetRawText(), StringComparison.Ordinal);
    }

    private static async Task<JsonElement> ReadAsync(HttpClient client, string team)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, Migrations, team);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ContractApiTest.Body(response)).Clone();
    }

    /// <summary>The host whose shared directory holds the document of the last pass and whose team spaces are its own.</summary>
    private sealed class MigrationsHost : FoundryHost
    {
        private static readonly (string Team, string Service, string Version, int Calls)[] Calls =
        [
            ("checkout-team", "checkout-service", "3.0.0", 1240),
            ("orders-team", "orders-service", "3.0.0", 310),
            ("billing-team", "billing-service", "2.4.1", 870),
            ("loyalty-team", "loyalty-batch", "2.4.1", 95),
            ("fraud-team", "fraud-service", "2.4.1", 42),
        ];

        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-team-migrations-");
        private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-team-migrations-teams-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var api = ApiIdentity.Of("acme-payments", "2.4.1");
            var comparison = new VersionComparison(
                new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
                    new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
                    new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
                new ComparisonOutcome(
                    new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                        new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
                    new ComparisonFindings(ComparisonState.ProposedAt(Counted), ChangedOperations.Of([]))));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
                [new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], []),
                new CataloguePass(Counted, VersionComparisons.Of([comparison]))), cancellationToken);
            var file = Path.Combine(decisions.FullName, ".catalogue", "internal.json");
            var document = JsonNode.Parse(await File.ReadAllTextAsync(file, cancellationToken))!.AsObject();
            document["calls"] = new JsonObject
            {
                ["countedAt"] = "2026-12-09T10:20:00Z",
                ["services"] = new JsonArray([.. Calls.Select(call => (JsonNode)new JsonObject
                {
                    ["api"] = "acme-payments",
                    ["version"] = call.Version,
                    ["service"] = call.Service,
                    ["calls"] = call.Calls,
                })]),
            };
            await File.WriteAllTextAsync(file, document.ToJsonString(), cancellationToken);
            foreach (var (team, service, _, _) in Calls)
            {
                var folder = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, team, ".foundry"));
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, "services.yaml"), $"services:\n  - {service}\n", cancellationToken);
            }

            // qa-team is subscribed to the API and declares no service seen calling it: « abonnée, pas de trafic vu ».
            var qa = Directory.CreateDirectory(Path.Combine(teamSpaces.FullName, "qa-team", ".foundry"));
            await File.WriteAllTextAsync(Path.Combine(qa.FullName, "subscriptions.yaml"), "subscriptions:\n  - api: acme-payments\n    declaredAt: 2026-12-09T08:00:00Z\n", cancellationToken);
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.team-spaces.directory"] = teamSpaces.FullName,
            ["foundry.microcks.url"] = NothingListening(),
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            foreach (var folder in new[] { decisions, teamSpaces }.Where(folder => disposing && Directory.Exists(folder.FullName)))
            {
                folder.Delete(recursive: true);
            }
        }

        private static string NothingListening()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }
    }
}
