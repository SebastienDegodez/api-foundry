using System.Net;
using System.Net.Sockets;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The migration guide reviewed under each breaking change of the « Changements » page at the entry point (EP-003-S09,
/// FR-301, FR-304, NFR-03), and that page in Markdown for an agent (FR-201): <c>GET /api/portal/apis/{name}/changes</c> and
/// <c>GET /api/portal/apis/{name}/changes.md</c>, read by Karim of checkout-team. The catalogue is the document a last pass
/// kept in the host's shared directory: acme-orders v2.4.1 of orders-team and the comparison of the pull request n°7
/// proposing v3.0.0, where status loses PENDING in the answer of getOrder and customerId becomes required in createOrder;
/// the journal of the reviews of the guides holds the guide of the first, accepted by orders-team on 2026-12-08. Microcks
/// is stopped, so every pass of the host fails and writes nothing.
/// </summary>
public sealed class ChangesPageGuidesApiTest
{
    private const string GetOrder = "GET /orders/{id}";
    private const string CreateOrder = "POST /orders";
    private const string Before = "if (order.Status == OrderStatus.PENDING) ShowSpinner();";
    private const string After = "if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim lit sous « status perd la valeur PENDING » le guide publié, son avant / après et sa relecture datée
    [Fact]
    public async Task S1_Walking_skeleton_Karim_reads_under_the_breaking_change_of_status_the_guide_published_by_orders_team()
    {
        using var host = new ChangesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/acme-orders/changes", "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var operations = Assert.Single((await ContractApiTest.Body(response)).GetProperty("comparisons").EnumerateArray()).GetProperty("operations").EnumerateArray().ToList();
        var status = Assert.Single(operations.Single(operation => operation.GetProperty("key").GetString() == GetOrder).GetProperty("changes").EnumerateArray());
        var guide = status.GetProperty("guide");
        Assert.Equal(System.Text.Json.JsonValueKind.Object, guide.ValueKind);
        Assert.True(guide.GetProperty("published").GetBoolean());
        Assert.Equal("status sans PENDING", guide.GetProperty("explanation").GetString());
        Assert.Equal(After, guide.GetProperty("calls").GetProperty("after").GetString());
    }

    [Fact]
    public async Task S5_the_agent_of_Karim_reads_the_Changes_page_in_Markdown_with_the_published_guide_and_the_unpublished_one()
    {
        using var host = new ChangesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/acme-orders/changes.md", "checkout-team");
        request.Headers.AcceptLanguage.ParseAdd("fr");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/markdown", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var markdown = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("```text\nstatus sans PENDING\n```", markdown, StringComparison.Ordinal);
        Assert.Contains("```csharp\n" + Before + "\n```", markdown, StringComparison.Ordinal);
        // The host reads the real clock: the review may be « ancien » by now, its day stays written.
        Assert.Contains("\nrelu par orders-team le 2026-12-08", markdown, StringComparison.Ordinal);
        Assert.Contains("\nguide de migration non publié\n", markdown, StringComparison.Ordinal);
    }

    /// <summary>The host whose shared directory holds the document of the last pass and the journal of the reviews, Microcks at an address where nothing answers.</summary>
    private sealed class ChangesHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-changes-guides-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var comparison = Comparison();
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
            [
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-orders", "2.4.1"), ApiProtocol.Rest),
                    new ApiImport(ApiOwner.Of([new TeamSpaceId("orders-team")]), new ImportDate(LastPass.AddDays(-8)))),
            ], []), new CataloguePass(LastPass, VersionComparisons.Of([comparison]))), cancellationToken);
            var status = comparison.Outcome.Findings.Operations.Single(operation => operation.Name.Key.Value == GetOrder);
            await new FileMigrationGuideJournal(decisions.FullName).RecordAsync(new ApiName("acme-orders"), new MigrationGuideReview(
                MigrationGuideId.Of(comparison, new NamedChange(status.Name, status.Changes.Single())),
                new GuideVerdict(new GuideReviewer(new TeamSpaceId("orders-team"), new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero)),
                    new PublishedGuide(new GuideExplanation("status sans PENDING"), new MigrationCalls(new GuideExample("commande en attente", new GuideValues(false, ["contract"])), new CallPair(Before, After))))),
                cancellationToken);
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = NothingListening(),
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        /// <summary>The comparison of the pull request n°7 of acme/orders-contracts: status loses PENDING, customerId becomes required.</summary>
        private static VersionComparison Comparison() => new(
            new ComparisonSubject(new ApiName("acme-orders"), new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/orders-contracts"), new PullRequestNumber(7)),
                new PullRequestHead(new Uri("https://github.com/acme/orders-contracts/pull/7"), new CommitId("c0ffee1")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(LastPass), ChangedOperations.Of(
                [
                    Changed(GetOrder, "getOrder", "200", ["body", "status"], "enum-value", "PENDING", "removed"),
                    Changed(CreateOrder, "createOrder", "request", ["body", "customerId"], "required", string.Empty, "added"),
                ]))));

        private static ChangedOperation Changed(string key, string id, string part, string[] location, string kind, string value, string sign) =>
            new(new OperationName(new OperationKey(key), new OperationId(id)), new OperationChanges(
            [
                new OperationChange(
                    new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(value))),
                    new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict("breaking"))),
            ]));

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
