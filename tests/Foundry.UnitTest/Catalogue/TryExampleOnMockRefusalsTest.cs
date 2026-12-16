using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The refusals of the trial on the mock (EP-001-S08, « aucune autre adresse acceptée »): only an example the page of the
/// operation offers is tried, a reviewed one whose request the last pass kept, on a route under the mock; never without
/// Microcks, never for an API or an operation the catalogue does not hold. No refused trial reaches a mock.
/// </summary>
public sealed class TryExampleOnMockRefusalsTest
{
    private const string Operation = "refunds.create";

    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly Uri Microcks = new("https://microcks.acme.internal");
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly CatalogueSources sources = new();
    private readonly MocksOfMicrocks mocks = new();

    [Theory]
    [InlineData("remboursement-inconnu", "remboursement-nominal", "/refunds")]
    [InlineData("remboursement-partiel", "remboursement-partiel", "/refunds")]
    [InlineData("remboursement-nominal", "devise-inconnue", "/refunds")]
    [InlineData("remboursement-nominal", "remboursement-nominal", "/../../acme-ledger/1.0.0/entries")]
    public async Task An_example_the_operation_does_not_offer_is_refused(string tried, string kept, string path)
    {
        await Keep(Request(kept, path));

        var refusal = await Assert.ThrowsAsync<ExampleNotTryableException>(() => Trying(Microcks).HandleAsync(Query(tried), TestContext.Current.CancellationToken));

        Assert.Equal(("acme-payments", Operation, tried, ExampleNotTryableException.Reason), (refusal.Api.Value, refusal.Operation, refusal.Example, refusal.Message));
    }

    [Fact]
    public async Task Without_an_address_of_Microcks_no_trial_is_sent()
    {
        await Keep(Request("remboursement-nominal", "/refunds"));

        await Assert.ThrowsAsync<MockAddressUnknownException>(() => Trying(null).HandleAsync(Query("remboursement-nominal"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_API_the_catalogue_does_not_hold_and_an_operation_its_version_does_not_hold_are_refused_as_on_the_page()
    {
        await Keep(Request("remboursement-nominal", "/refunds"));

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => Trying(Microcks).HandleAsync(
            new TryExampleOnMockQuery(new ApiName("legacy-invoices"), Operation, "remboursement-nominal"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<OperationNotFoundException>(() => Trying(Microcks).HandleAsync(
            new TryExampleOnMockQuery(Payments.Name, "refunds.cancel", "remboursement-nominal"), TestContext.Current.CancellationToken));
    }

    private TryExampleOnMockUseCase Trying(Uri? microcks) => new(sources, sources, microcks, mocks);

    private static TryExampleOnMockQuery Query(string example) => new(Payments.Name, Operation, example);

    /// <summary>
    /// The last pass kept acme-payments, « remboursement-nominal » and « devise-inconnue » reviewed by Inès and
    /// « remboursement-partiel » accepted by the team's rule, its operation refunds.create, and this request kept.
    /// </summary>
    private async Task Keep(ImportedExampleRequest request)
    {
        var token = TestContext.Current.CancellationToken;
        await sources.WriteAsync(InternalCatalogue.Of(
            [
                new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null)))
                    .ExaminedAs(ApiExamples.Of([Delivered("remboursement-nominal", "Inès"), Delivered("devise-inconnue", "Inès"), Delivered("remboursement-partiel", null)])),
            ],
            Pass), token);
        await sources.WriteAsync(Payments, new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", Operation, null, [])]),
            new OperationsTraffic(Pass, []), [request], token);
    }

    private static DeliveredApiExample Delivered(string name, string? reviewer) => new(
        new ExampleOfOperation(new OperationKey("POST /refunds"), name),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), []),
            new ExampleEndorsement(reviewer is null ? null : new ExampleReviewer(reviewer, Pass), Pass)));

    private static ImportedExampleRequest Request(string example, string path) => new(
        "POST /refunds", example, "POST", path, string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{\"amount\":4990}");
}
