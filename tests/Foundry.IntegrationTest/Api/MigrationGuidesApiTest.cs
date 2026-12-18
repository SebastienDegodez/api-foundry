using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The migration guides of the breaking changes of an API at the entry point (EP-003-S08, FR-304, FR-410, NFR-02): the
/// review of the owner team (<c>GET /api/portal/apis/{name}/migration-guides/review</c>), the acceptance and the rejection
/// of a guide, and the guides published (<c>GET /api/portal/apis/{name}/migration-guides</c>). The catalogue is the
/// document a last pass kept in the host's shared directory: acme-payments v2.4.1 of payments-team, its verified example
/// « remboursement partiel » of refunds.create and its request kept beside the operations, and the comparison of the pull
/// request n°42 proposing v3.0.0, which makes « reason » required in the request of refunds.create; Microcks is stopped,
/// so every pass of the host fails and writes nothing.
/// </summary>
public sealed class MigrationGuidesApiTest
{
    private const string Review = "/api/portal/apis/acme-payments/migration-guides/review";
    private const string RefundsCreate = "POST /payments/{paymentId}/refunds";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Delivered = new(2026, 12, 2, 16, 0, 0, TimeSpan.Zero);

    // Walking skeleton of S1_payments-team trouve dans sa revue un guide avant / après en C# pour « reason » de refunds.create, aux seules valeurs de l'exemple vérifié
    [Fact]
    public async Task S1_Walking_skeleton_payments_team_finds_in_its_review_a_guide_whose_call_after_carries_the_reason_of_the_verified_example()
    {
        using var host = new MigrationGuidesHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Get, Review, "payments-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var review = await ContractApiTest.Body(response);
        Assert.Equal("payments-team", review.GetProperty("team").GetString());
        var guide = Assert.Single(review.GetProperty("guides").EnumerateArray());
        Assert.Equal(("refunds.create", "proposed"), (guide.GetProperty("operation").GetString(), guide.GetProperty("state").GetString()));
        Assert.Equal(JsonValueKind.Object, guide.GetProperty("calls").ValueKind);
        Assert.Contains("Reason = \"duplicate\"", guide.GetProperty("calls").GetProperty("after").GetString(), StringComparison.Ordinal);
    }

    /// <summary>The host whose shared directory holds the document of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class MigrationGuidesHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-migration-guides-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var api = ApiIdentity.Of("acme-payments", "2.4.1");
            var example = new DeliveredApiExample(new ExampleOfOperation(new OperationKey(RefundsCreate), "remboursement partiel"), new ExampleTrace(
                new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
                new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", Delivered.AddHours(-2)), Delivered), new ExampleReplay(ReplayOutcome.Passed, Delivered.AddHours(1)))));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
            [
                new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(Delivered.AddDays(-1))))
                    .ExaminedAs(ApiExamples.Of([example])),
            ], []), new CataloguePass(LastPass, VersionComparisons.Of([Comparison()]))), cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(api, new CatalogueOperationDescription([]), new OperationsTraffic(LastPass, []),
            [
                new ImportedExampleRequest(RefundsCreate, "remboursement partiel", "POST", "/payments/pay-7731/refunds", string.Empty,
                    new Dictionary<string, string> { ["Content-Type"] = "application/json" },
                    """{"amount":1250,"merchantReference":"CHK-20931","reason":"duplicate"}"""),
            ], cancellationToken);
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

        /// <summary>The comparison of the pull request n°42 of acme/payments-contracts: « reason » now required in the request of refunds.create.</summary>
        private static VersionComparison Comparison() => new(
            new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(LastPass), ChangedOperations.Of(
                [
                    new ChangedOperation(new OperationName(new OperationKey(RefundsCreate), new OperationId("refunds.create")), new OperationChanges(
                    [
                        new OperationChange(
                            new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
                            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking"))),
                    ])),
                ]))));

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
