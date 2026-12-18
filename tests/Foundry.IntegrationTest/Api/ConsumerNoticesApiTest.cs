using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The notices to the consumers of a proposed version at the entry point (EP-003-S06, FR-303, NFR-02): the column
/// « Consommateurs vus dans le trafic » of <c>GET /api/portal/apis/{name}/changes</c>, and the notices of the team space
/// of the caller, <c>GET /api/consumer-notices</c>, which the projection at start of the host leaves. The shared directory
/// of the host holds what a last pass kept: acme-payments v2.4.1 of payments-team, the comparison of v3.0.0 that pull
/// request 42 proposes (customerId required in refunds.create, currency required in methods.list, both breaking), and the
/// traffic kept for v2.4.1: refunds.create called by checkout-service (412 calls) and billing-service (37 calls),
/// methods.list by nobody. checkout-team declares checkout-service in its .foundry folder; payments-team keeps a
/// dictionary, a memory, rules, a skill and the detail of its last audit, each holding a marker, declares a marked service
/// in its .foundry/services.yaml, and the request of an example kept beside the operations of v2.4.1 carries a marked
/// value and body: these two the adapters behind both routes read, so that a leak of either fails the test. Microcks is
/// at an address where nothing answers, so the pass of the catalogue fails and keeps the document as it is.
/// </summary>
public sealed partial class ConsumerNoticesApiTest
{
    private const string Changes = "/api/portal/apis/acme-payments/changes";
    private const string Notices = "/api/consumer-notices";
    private static readonly DateTimeOffset Opened = new(2026, 12, 9, 11, 5, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly string[] Markers =
    [
        "MARQUEUR-DICTIONNAIRE", "MARQUEUR-MEMOIRE", "MARQUEUR-REGLE", "MARQUEUR-SKILL", "MARQUEUR-AUDIT", "MARQUEUR-SERVICE", "MARQUEUR-VALEUR-CHAMP",
        "MARQUEUR-CORPS-REQUETE",
    ];

    // Walking skeleton of S1_Karim voit nommés checkout-service et billing-service dans la colonne « Consommateurs vus dans le trafic » de la ligne refunds.create
    [Fact]
    public async Task S1_Walking_skeleton_the_changes_page_names_the_services_seen_calling_each_changed_operation()
    {
        using var host = new NoticesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Changes, "checkout-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var operations = Assert.Single((await ContractApiTest.Body(response)).GetProperty("comparisons").EnumerateArray()).GetProperty("operations");
        Assert.Equal(["billing-service", "checkout-service"], Consumers(operations, "refunds.create"));
    }

    // S2_Karim trouve dans l'espace de checkout-team l'avis daté de la v3.0.0 avant la fusion de la PR qui la propose
    [Fact]
    public async Task The_team_space_of_checkout_team_holds_the_dated_notice_of_the_version_its_service_consumes()
    {
        using var host = new NoticesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var notice = Assert.Single((await NoticedAsync(client, "checkout-team")).EnumerateArray());

        Assert.Equal(("acme-payments", "2.4.1", "3.0.0", Opened),
            (notice.GetProperty("api").GetString(), notice.GetProperty("currentVersion").GetString(), notice.GetProperty("proposedVersion").GetString(), notice.GetProperty("noticedAt").GetDateTimeOffset()));
        var operation = Assert.Single(notice.GetProperty("operations").EnumerateArray());
        Assert.Equal("refunds.create", operation.GetProperty("operation").GetString());
        Assert.Equal(["checkout-service"], operation.GetProperty("services").EnumerateArray().Select(service => service.GetString()));
    }

    // S3_Karim ne voit dans l'avis et la colonne que les services appelants, rien du contexte de payments-team ni du trafic
    [Fact]
    public async Task Neither_the_notice_nor_the_column_shows_a_number_of_calls_a_value_or_the_private_context_of_the_owner_team()
    {
        using var host = new NoticesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var notices = (await NoticedAsync(client, "checkout-team")).GetRawText();
        using var changes = await Get(client, Changes, "checkout-team");
        var page = (await ContractApiTest.Body(changes)).GetRawText();

        Assert.Contains("checkout-service", notices, StringComparison.Ordinal);
        Assert.DoesNotMatch(Calls(), notices + page);
        Assert.All(Markers, marker => Assert.DoesNotContain(marker, notices + page, StringComparison.Ordinal));
    }

    // S4_Karim ne reçoit aucun avis pour methods.list, qu'aucun service n'appelle dans le trafic de recette
    [Fact]
    public async Task An_operation_no_service_calls_has_no_consumer_on_the_page_and_no_notice()
    {
        using var host = new NoticesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var notices = await NoticedAsync(client, "checkout-team");
        using var changes = await Get(client, Changes, "checkout-team");

        var operations = Assert.Single((await ContractApiTest.Body(changes)).GetProperty("comparisons").EnumerateArray()).GetProperty("operations");
        Assert.Empty(Consumers(operations, "methods.list"));
        Assert.NotEmpty(notices.EnumerateArray());
        Assert.DoesNotContain("methods.list", notices.GetRawText(), StringComparison.Ordinal);
    }

    /// <summary>The notices of the team space once the projection at start has left one, or as they are after the patience of the test.</summary>
    private static async Task<JsonElement> NoticedAsync(HttpClient client, string team)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var response = await Get(client, Notices, team);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var notices = (await ContractApiTest.Body(response)).GetProperty("notices").Clone();
            if (notices.GetArrayLength() > 0 || DateTimeOffset.UtcNow > deadline)
            {
                return notices;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken);
        }
    }

    private static List<string?> Consumers(JsonElement operations, string operation) =>
        [.. operations.EnumerateArray().Single(row => row.GetProperty("operation").GetString() == operation).GetProperty("consumers").EnumerateArray().Select(service => service.GetString())];

    private static async Task<HttpResponseMessage> Get(HttpClient client, string address, string team)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, team);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // A number of calls of the traffic kept: 412 or 37, alone.
    [GeneratedRegex(@"(?<![\d-])(412|37)(?![\d-])")]
    private static partial Regex Calls();

    /// <summary>The host whose shared directory holds the documents of the last pass and whose team spaces are its own.</summary>
    private sealed class NoticesHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-consumer-notices-");
        private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-consumer-notices-teams-");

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
                    new ComparisonFindings(ComparisonState.ProposedAt(Opened), ChangedOperations.Of(
                    [
                        Breaking("POST /refunds", "refunds.create", "request", ["body", "customerId"]),
                        Breaking("GET /methods", "methods.list", "query", ["currency"]),
                    ]))));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
                [new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], []),
                new CataloguePass(Opened, VersionComparisons.Of([comparison]))), cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(api,
                new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, []), new CatalogueOperation("GET /methods", "methods.list", null, [])]),
                new OperationsTraffic(Opened,
                [
                    new OperationTraffic("POST /refunds", 449, []) { Consumers = [new ConsumerTraffic("checkout-service", 412), new ConsumerTraffic("billing-service", 37)] },
                    new OperationTraffic("GET /methods", 0, []),
                ]),
                [
                    new ImportedExampleRequest("POST /refunds", "remboursement-nominal", "POST", "/refunds", string.Empty,
                        new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{\"customerId\":\"MARQUEUR-VALEUR-CHAMP\",\"note\":\"MARQUEUR-CORPS-REQUETE\"}"),
                ], cancellationToken);
            Write(Path.Combine(teamSpaces.FullName, "checkout-team", ".foundry", "services.yaml"), "services:\n  - checkout-service\n");
            var foundry = Path.Combine(teamSpaces.FullName, "payments-team", ".foundry");
            Write(Path.Combine(foundry, "services.yaml"), "services:\n  - MARQUEUR-SERVICE\n");
            Write(Path.Combine(foundry, "dictionaries", "remboursements.csv"), "value\nMARQUEUR-DICTIONNAIRE\nMARQUEUR-VALEUR-CHAMP\n");
            Write(Path.Combine(foundry, "rules", "audit.yaml"), "rules:\n  - id: MARQUEUR-REGLE\n");
            Write(Path.Combine(foundry, "skills", "remboursements", "SKILL.md"), "# MARQUEUR-SKILL\n");
            Write(Path.Combine(decisions.FullName, "payments-team", "memory.jsonl"), "{\"value\":\"MARQUEUR-MEMOIRE\",\"body\":\"MARQUEUR-CORPS-REQUETE\"}\n");
            Write(Path.Combine(decisions.FullName, "payments-team", "audits.json"), "{\"findings\":[{\"rule\":\"MARQUEUR-AUDIT\"}]}\n");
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

        private static ChangedOperation Breaking(string key, string id, string part, string[] location) => new(
            new OperationName(new OperationKey(key), new OperationId(id)),
            new OperationChanges([new OperationChange(
                new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
                new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))]));

        private static void Write(string file, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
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
