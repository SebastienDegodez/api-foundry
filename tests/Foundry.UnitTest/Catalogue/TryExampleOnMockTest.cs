using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The refusals of the trial of an operation on its mock (EP-001-S08, FR-104, FR-105: « aucune autre adresse acceptée »): the
/// server tries only an example the page offers for the trial, a reviewed example whose request the last pass kept, and
/// whose request stays under the mock; it tries nothing when Foundry knows no Microcks, and refuses an API or an operation
/// the catalogue does not hold as the page does.
/// </summary>
public sealed class TryExampleOnMockTest
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey RefundsCreate = new("POST /refunds");
    private static readonly DateTimeOffset PassedAt = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly Uri Microcks = new("https://microcks.acme.internal");

    private readonly CatalogueSources operations = new();
    private readonly MocksOfMicrocks mocks = new();

    [Theory]
    [InlineData("remboursement-inconnu")]
    [InlineData("remboursement-partiel")]
    [InlineData("devise-inconnue")]
    [InlineData("remboursement-ailleurs")]
    public async Task Only_an_example_the_page_offers_for_the_trial_is_tried(string example)
    {
        await KeptAsync();

        var refusal = await Assert.ThrowsAsync<ExampleNotTryableException>(() => Trial(Microcks).HandleAsync(
            new TryExampleOnMockQuery(new ApiName("acme-payments"), "refunds.create", example), TestContext.Current.CancellationToken));

        Assert.Equal(("acme-payments", "refunds.create", example, ExampleNotTryableException.Reason), (refusal.Api.Value, refusal.Operation, refusal.Example, refusal.Message));
    }

    [Fact]
    public async Task Nothing_is_tried_when_Foundry_knows_no_Microcks()
    {
        await KeptAsync();

        var refusal = await Assert.ThrowsAsync<MockAddressUnknownException>(() => Trial(null).HandleAsync(
            new TryExampleOnMockQuery(new ApiName("acme-payments"), "refunds.create", "remboursement-nominal"), TestContext.Current.CancellationToken));

        Assert.Equal(("acme-payments", MockAddressUnknownException.Reason), (refusal.Api.Value, refusal.Message));
    }

    [Fact]
    public async Task An_API_or_an_operation_the_catalogue_does_not_hold_is_refused_as_on_the_page()
    {
        await KeptAsync();

        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => Trial(Microcks).HandleAsync(
            new TryExampleOnMockQuery(new ApiName("legacy-invoices"), "refunds.create", "remboursement-nominal"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<OperationNotFoundException>(() => Trial(Microcks).HandleAsync(
            new TryExampleOnMockQuery(new ApiName("acme-payments"), "refunds.cancel", "remboursement-nominal"), TestContext.Current.CancellationToken));
    }

    private TryExampleOnMockUseCase Trial(Uri? microcks) => new(Catalogue(), operations, microcks, mocks);

    /// <summary>
    /// What the last pass kept of refunds.create: the requests of « remboursement-nominal », of « remboursement-partiel », which
    /// the team's rule accepted, and of « remboursement-ailleurs », whose path leaves the mock; none of « devise-inconnue ».
    /// </summary>
    private Task KeptAsync() => operations.WriteAsync(Payments, new CatalogueOperationDescription([new CatalogueOperation(RefundsCreate.Value, "refunds.create", null, [])]),
        new OperationsTraffic(PassedAt, []),
        ExampleRequests.Of([Request("remboursement-nominal", "/refunds"), Request("remboursement-partiel", "/refunds"), Request("remboursement-ailleurs", "//recette.acme.internal/refunds")]),
        TestContext.Current.CancellationToken);

    /// <summary>The catalogue of the last pass: acme-payments and the examples of refunds.create a merged pull request delivered.</summary>
    private static KeptCatalogue Catalogue() => new(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null))).ExaminedAs(ApiExamples.Of(
            [
                Delivered("remboursement-nominal", "Inès"), Delivered("remboursement-partiel", null), Delivered("devise-inconnue", "Inès"),
                Delivered("remboursement-ailleurs", "Inès"),
            ])),
        ],
        PassedAt));

    private static DeliveredApiExample Delivered(string example, string? reviewer) => new(
        new ExampleOfOperation(RefundsCreate, example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
            new ExampleEndorsement(reviewer is null ? null : new ExampleReviewer(reviewer, PassedAt.AddDays(-1)), PassedAt.AddHours(-2))));

    private static RequestOfExample Request(string example, string path) => new(
        new ExampleOfOperation(RefundsCreate, example),
        new ExampleRequest(new ExampleTarget("POST", new RequestAddress(path, string.Empty)), new ExampleMessage([], "{\"amount\":4990}")));
}
