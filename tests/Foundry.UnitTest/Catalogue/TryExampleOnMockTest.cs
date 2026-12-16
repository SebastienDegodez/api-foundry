using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The guards of the trial of an example on the mock of its API (EP-001-S08, FR-104, FR-105) that no scenario reaches: the
/// trial is refused, and nothing is sent, for an example the page does not offer (none of that name, one the team's rule
/// accepted, one whose request the pass did not keep, one whose request would leave the mock), when Foundry knows no
/// Microcks, and for an API or an operation the catalogue does not hold; the page offers no trial without Microcks; the pass
/// keeps the requests of the reviewed examples only, and an API whose contract cannot be described keeps those of before.
/// </summary>
public sealed class TryExampleOnMockTest
{
    private const string RefundsContract = "openapi: 3.0.3\ninfo: {title: T, version: '1'}\npaths:\n  /refunds:\n    post: {operationId: refunds.create}\n";

    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly Uri Microcks = new("https://microcks.acme.internal");
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly string[] Dictionary = ["dictionary"];
    private static readonly DateTimeOffset PassedAt = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly CatalogueSources kept = new();
    private readonly Mocks mocks = new();

    [Theory]
    [InlineData("remboursement-inconnu")]
    [InlineData("remboursement-partiel")]
    [InlineData("remboursement-sans-requete")]
    [InlineData("remboursement-hors-mock")]
    public async Task An_example_the_page_does_not_offer_for_the_trial_is_refused_and_nothing_is_sent(string example)
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"), Request("remboursement-partiel", "/refunds"), Request("remboursement-hors-mock", "/../../api/services"));

        var refusal = await Assert.ThrowsAsync<ExampleNotTryableException>(() => Trial(Microcks).HandleAsync(Query(example), TestContext.Current.CancellationToken));

        Assert.Equal(("acme-payments", "refunds.create", example, ExampleNotTryableException.Reason), (refusal.Api.Value, refusal.Operation, refusal.Example, refusal.Message));
        Assert.Equal(0, mocks.Sent);
    }

    [Fact]
    public async Task Without_an_address_of_Microcks_the_trial_is_refused()
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"));

        await Assert.ThrowsAsync<MockAddressUnknownException>(() => Trial(null).HandleAsync(Query("remboursement-nominal"), TestContext.Current.CancellationToken));
        Assert.Equal(0, mocks.Sent);
    }

    [Fact]
    public async Task The_trial_of_an_API_or_an_operation_the_catalogue_does_not_hold_is_refused()
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"));

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() =>
            Trial(Microcks).HandleAsync(new TryExampleOnMockQuery(new ApiName("legacy-invoices"), "refunds.create", "remboursement-nominal"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<OperationNotFoundException>(() =>
            Trial(Microcks).HandleAsync(new TryExampleOnMockQuery(AcmePayments.Name, "refunds.cancel", "remboursement-nominal"), TestContext.Current.CancellationToken));
        Assert.Equal(0, mocks.Sent);
    }

    [Fact]
    public async Task Without_an_address_of_Microcks_the_page_of_an_operation_offers_no_trial()
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"));

        var page = await new ReadApiOperationUseCase(Catalogue(), kept, new StalenessThreshold(TimeSpan.FromDays(7)), null, TimeProvider.System)
            .HandleAsync(new ReadApiOperationQuery(AcmePayments.Name, "refunds.create"), TestContext.Current.CancellationToken);

        Assert.NotNull(page.Operation);
        Assert.Null(page.Operation.Trial);
    }

    [Fact]
    public async Task The_pass_keeps_the_requests_of_the_reviewed_examples_only()
    {
        kept.Hold(AcmePayments, new ContractDocument("acme-payments-2.3.0.yaml", RefundsContract));
        var imported = new ImportedExampleRequests();
        imported.Import(AcmePayments, Request("remboursement-nominal", "/refunds"));
        imported.Import(AcmePayments, Request("remboursement-partiel", "/refunds"));

        await Projection(imported).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal(["remboursement-nominal"], (await kept.ExampleRequestsOfAsync(AcmePayments, TestContext.Current.CancellationToken)).Select(request => request.Example));
    }

    [Fact]
    public async Task An_API_whose_contract_cannot_be_described_keeps_the_requests_kept_before()
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"));
        var imported = new ImportedExampleRequests();
        imported.Import(AcmePayments, Request("remboursement-nominal", "/refunds/elsewhere"));

        await Projection(imported).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal(["/refunds"], (await kept.ExampleRequestsOfAsync(AcmePayments, TestContext.Current.CancellationToken)).Select(request => request.Path));
    }

    private ProjectApiOperationsUseCase Projection(IExampleRequestsGateway imported) =>
        new(Catalogue(), new PublishedContractTexts(new ImportedContractTextsOfDesign(kept), new ContractOperationsDescriptions(new YamlContractDescriptions())),
            kept, kept, imported);

    private TryExampleOnMockUseCase Trial(Uri? microcks) => new(Catalogue(), kept, microcks, mocks);

    private Task KeepAsync(params ImportedExampleRequest[] requests) => kept.WriteAsync(AcmePayments,
        new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, [])]), new OperationsTraffic(PassedAt, []), requests,
        TestContext.Current.CancellationToken);

    private static TryExampleOnMockQuery Query(string example) => new(AcmePayments.Name, "refunds.create", example);

    /// <summary>
    /// The catalogue the pass kept: acme-payments, with « remboursement-nominal », « remboursement-sans-requete » and
    /// « remboursement-hors-mock » of refunds.create reviewed by Inès, and « remboursement-partiel » accepted by the team's rule.
    /// </summary>
    private static KeptCatalogue Catalogue() => new(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(AcmePayments, ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null))).ExaminedAs(ApiExamples.Of(
            [
                Delivered("remboursement-nominal", new ExampleReviewer("Inès", PassedAt.AddDays(-1))),
                Delivered("remboursement-sans-requete", new ExampleReviewer("Inès", PassedAt.AddDays(-1))),
                Delivered("remboursement-hors-mock", new ExampleReviewer("Inès", PassedAt.AddDays(-1))),
                Delivered("remboursement-partiel", null),
            ])),
        ],
        PassedAt));

    private static DeliveredApiExample Delivered(string example, ExampleReviewer? reviewer) => new(
        new ExampleOfOperation(Refunds, example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), Dictionary.ToValueList()), new ExampleEndorsement(reviewer, PassedAt.AddHours(-12))));

    private static ImportedExampleRequest Request(string example, string path) => new(
        "POST /refunds", example, "POST", path, string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{}");

    /// <summary>The mocks of Microcks, counting what is sent to them.</summary>
    private sealed class Mocks : IMicrocksMocksGateway
    {
        public int Sent { get; private set; }

        public Task<MockAnswer> SendAsync(MockCall call, ImportedExampleRequest request, CancellationToken cancellationToken)
        {
            Sent++;
            return Task.FromResult(new MockAnswer(201, "application/json", "{}"));
        }
    }
}
