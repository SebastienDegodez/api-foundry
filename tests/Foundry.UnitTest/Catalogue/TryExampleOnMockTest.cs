using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The guards of the trial of an example on the mock of its API (EP-001-S08, FR-104, FR-105) that no scenario reaches: the
/// trial is refused, and nothing is sent, for an example the page does not offer (none of that name, one the team's rule
/// accepted, one whose request the pass did not keep, one whose request would leave the mock), when Foundry knows no
/// Microcks, and for an API or an operation the catalogue does not hold; the page offers no trial without Microcks. What the
/// pass keeps of the requests is tested by <see cref="ApiOperationsProjectionTest"/>.
/// </summary>
public sealed class TryExampleOnMockTest
{
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly Uri Microcks = new("https://microcks.acme.internal");
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly string[] DictionaryOrigin = ["dictionary"];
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
        var refused = await Assert.ThrowsAsync<OperationNotFoundException>(() =>
            Trial(Microcks).HandleAsync(new TryExampleOnMockQuery(AcmePayments.Name, "refunds.cancel", "remboursement-nominal"), TestContext.Current.CancellationToken));
        Assert.Equal(["refunds.create"], refused.Known);
        Assert.Equal(0, mocks.Sent);
    }

    [Fact]
    public async Task Without_an_address_of_Microcks_the_page_of_an_operation_offers_no_trial()
    {
        await KeepAsync(Request("remboursement-nominal", "/refunds"));

        var page = await new ReadApiOperationUseCase(Catalogue(), kept, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), null, SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(AcmePayments.Name, "refunds.create"), TestContext.Current.CancellationToken);

        Assert.NotNull(page.Operation);
        Assert.Null(page.Operation.Trial);
    }

    private TryExampleOnMockUseCase Trial(Uri? microcks) => new(Catalogue(), kept, microcks, mocks, SignedInUser.MemberOf());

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
            new CatalogueEntry(new ServedApi(AcmePayments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))).ExaminedAs(ApiExamples.Of(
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
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), DictionaryOrigin.ToValueList()), new ExampleEndorsement(reviewer, PassedAt.AddHours(-12))));

    private static ImportedExampleRequest Request(string example, string path) => new(
        "POST /refunds", example, "POST", path, string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{}");

    /// <summary>The mocks of Microcks, counting what is sent to them.</summary>
    private sealed class Mocks : IMicrocksMocksGateway
    {
        public int Sent { get; private set; }

        public Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Sent++;
            return Task.FromResult(new MockAnswer(201, "application/json", "{}"));
        }
    }
}
