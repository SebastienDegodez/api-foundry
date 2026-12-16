using Foundry.Application.Design.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The operations of the APIs described at each pass and read on the page of an API (EP-001-S04, FR-103, FR-105): an API
/// whose contract cannot be described keeps the operations described before, the others are described; the page of an API
/// the catalogue does not hold is refused, the page of an API lists its operations, with no address of mock when Foundry
/// knows no Microcks.
/// </summary>
public sealed class ApiOperationsProjectionTest
{
    private const string RefundsContract = "openapi: 3.0.3\ninfo: {title: T, version: '1'}\npaths:\n  /refunds:\n    post: {operationId: refunds.create, tags: [remboursements]}\n";

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);

    private readonly Contracts microcks = new();
    private readonly KeptOperations kept = new();

    [Theory]
    [InlineData("not described")]
    [InlineData("no longer in Microcks")]
    [InlineData("not readable")]
    [InlineData("not supported")]
    [InlineData("Microcks unavailable")]
    public async Task An_API_whose_contract_cannot_be_described_keeps_its_operations_and_the_others_are_described(string failure)
    {
        var before = new CatalogueOperationDescription([new CatalogueOperation("GET /payments", "payments.list", null, [])]);
        await kept.WriteAsync(ApiIdentity.Of("acme-payments", "2.3.0"), before, new OperationsTraffic(PassClock.Now, []), [], TestContext.Current.CancellationToken);
        microcks.Answer("acme-payments", failure);
        microcks.Answer("ledger-export", RefundsContract);

        await Projection(["acme-payments", "ledger-export"]).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Same(before, (await kept.ReadAsync(ApiIdentity.Of("acme-payments", "2.3.0"), TestContext.Current.CancellationToken)));
        Assert.Equal(["refunds.create"], (await kept.ReadAsync(ApiIdentity.Of("ledger-export", "2.3.0"), TestContext.Current.CancellationToken))?.Operations.Select(operation => operation.Name));
    }

    // EP-001-S16 (Q1): Microcks holds no OpenAPI contract of an Events or GraphQL API, so none is described, and the
    // REST APIs beside them still are.
    [Theory]
    [InlineData("EVENT")]
    [InlineData("GRAPHQL")]
    public async Task An_Events_or_GraphQL_API_of_the_catalogue_is_never_described(string protocol)
    {
        microcks.Answer("orders-events", RefundsContract);
        microcks.Answer("ledger-export", RefundsContract);
        var catalogue = new KeptCatalogue();
        await catalogue.WriteAsync(InternalCatalogue.Of(
            [
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("orders-events", "1.2.0"), new ApiProtocol(protocol)), new ApiImport(ApiOwner.Common(), new ImportDate(null))),
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("ledger-export", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null))),
            ],
            PassedAt), TestContext.Current.CancellationToken);

        await new ProjectApiOperationsUseCase(catalogue, new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks),
            new ContractOperationsDescriptions(new YamlContractDescriptions())), kept, kept, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(await kept.ReadAsync(ApiIdentity.Of("orders-events", "1.2.0"), TestContext.Current.CancellationToken));
        Assert.Equal(["refunds.create"], (await kept.ReadAsync(ApiIdentity.Of("ledger-export", "2.3.0"), TestContext.Current.CancellationToken))?.Operations.Select(operation => operation.Name));
    }

    [Fact]
    public async Task Before_the_first_pass_of_the_catalogue_no_operation_is_described()
    {
        microcks.Answer("acme-payments", RefundsContract);

        await new ProjectApiOperationsUseCase(new KeptCatalogue(), new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks),
            new ContractOperationsDescriptions(new YamlContractDescriptions())), kept, kept, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(await kept.ReadAsync(ApiIdentity.Of("acme-payments", "2.3.0"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_page_of_an_API_the_catalogue_does_not_hold_is_refused()
    {
        var refusal = await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => Page(["acme-payments"], null).HandleAsync(new ReadApiOperationQuery(new ApiName("legacy-invoices"), null), TestContext.Current.CancellationToken));

        Assert.Equal(("legacy-invoices", ApiNotInCatalogueException.Reason), (refusal.Api.Value, refusal.Message));
    }

    [Fact]
    public async Task The_page_of_an_API_lists_its_operations_asks_none_and_has_no_mock_when_Foundry_knows_no_Microcks()
    {
        await kept.WriteAsync(ApiIdentity.Of("acme-payments", "2.3.0"), new CatalogueOperationDescription(
        [
            new CatalogueOperation("POST /refunds", "refunds.create", "remboursements", []),
            new CatalogueOperation("GET /health", null, null, []),
        ]), new OperationsTraffic(PassClock.Now, []), [], TestContext.Current.CancellationToken);

        var page = await Page(["acme-payments"], null).HandleAsync(new ReadApiOperationQuery(new ApiName("acme-payments"), null), TestContext.Current.CancellationToken);

        Assert.Equal([("refunds.create", "POST /refunds", "remboursements"), ("GET /health", "GET /health", null)],
            page.Operations.Select(operation => (operation.Operation, operation.Key, operation.Group)));
        Assert.Equal((null, null, PassedAt), (page.Operation, page.MockAddress, page.VerifiedAt));
        Assert.Null(page.Traffic);
    }

    [Fact]
    public async Task The_page_of_an_operation_kept_before_the_counts_were_kept_shows_no_traffic()
    {
        await kept.WriteAsync(ApiIdentity.Of("acme-payments", "2.3.0"), new CatalogueOperationDescription(
        [
            new CatalogueOperation("POST /refunds", "refunds.create", "remboursements", []),
        ]), new OperationsTraffic(PassClock.Now, []), [], TestContext.Current.CancellationToken);

        var page = await Page(["acme-payments"], null).HandleAsync(new ReadApiOperationQuery(new ApiName("acme-payments"), "refunds.create"), TestContext.Current.CancellationToken);

        Assert.Equal("POST /refunds", page.Operation?.Key);
        Assert.Null(page.Operation?.Traffic);
        Assert.Null(page.Traffic);
    }

    [Fact]
    public async Task An_operation_of_an_API_whose_operations_were_never_described_is_not_found()
    {
        var refusal = await Assert.ThrowsAsync<OperationNotFoundException>(() =>
            Page(["acme-payments"], new Uri("https://microcks.acme.internal")).HandleAsync(new ReadApiOperationQuery(new ApiName("acme-payments"), "refunds.create"), TestContext.Current.CancellationToken));

        Assert.Equal(("acme-payments", "refunds.create", OperationNotFoundException.Reason), (refusal.Api.Value, refusal.Operation, refusal.Message));
    }

    // EP-001-S08: the pass keeps the request of each example a person reviewed, never one the team's rule accepted nor one
    // the catalogue does not list as delivered.
    [Fact]
    public async Task The_pass_keeps_the_requests_of_the_reviewed_examples_only()
    {
        microcks.Answer("acme-payments", RefundsContract);
        var requests = new ImportedExampleRequests();
        requests.Import(Payments, Request("remboursement-nominal"));
        requests.Import(Payments, Request("remboursement-partiel"));
        requests.Import(Payments, Request("remboursement-inconnu"));

        await new ProjectApiOperationsUseCase(new KeptCatalogue(Examined()), Texts(), kept, kept, requests)
            .HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal(["remboursement-nominal"], (await kept.RequestsOfAsync(Payments, TestContext.Current.CancellationToken)).Select(request => request.Example));
    }

    [Fact]
    public async Task An_API_whose_requests_cannot_be_read_keeps_its_operations_and_its_requests_of_before()
    {
        var before = new CatalogueOperationDescription([new CatalogueOperation("GET /payments", "payments.list", null, [])]);
        await kept.WriteAsync(Payments, before, new OperationsTraffic(PassClock.Now, []), [Request("remboursement-nominal")], TestContext.Current.CancellationToken);
        microcks.Answer("acme-payments", RefundsContract);

        await new ProjectApiOperationsUseCase(new KeptCatalogue(Examined()), Texts(), kept, kept, new UnreadableRequests())
            .HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Same(before, await kept.ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(["remboursement-nominal"], (await kept.RequestsOfAsync(Payments, TestContext.Current.CancellationToken)).Select(request => request.Example));
    }

    [Fact]
    public async Task The_page_of_an_operation_offers_no_trial_when_Foundry_knows_no_Microcks()
    {
        await kept.WriteAsync(Payments, new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, [])]),
            new OperationsTraffic(PassClock.Now, []), [Request("remboursement-nominal")], TestContext.Current.CancellationToken);

        var page = await new ReadApiOperationUseCase(new KeptCatalogue(Examined()), kept, new StalenessThreshold(TimeSpan.FromDays(7)), null, new PassClock())
            .HandleAsync(new ReadApiOperationQuery(new ApiName("acme-payments"), "refunds.create"), TestContext.Current.CancellationToken);

        Assert.Equal("POST /refunds", page.Operation?.Key);
        Assert.Null(page.Operation?.Trial);
    }

    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    /// <summary>The catalogue of acme-payments, with « remboursement-nominal » reviewed by Inès and « remboursement-partiel » accepted by the team's rule.</summary>
    private static InternalCatalogue Examined() => InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null)))
                .ExaminedAs(ApiExamples.Of([Delivered("remboursement-nominal", new ExampleReviewer("Inès", PassedAt)), Delivered("remboursement-partiel", null)])),
        ],
        PassedAt);

    private static DeliveredApiExample Delivered(string name, ExampleReviewer? reviewer) => new(
        new ExampleOfOperation(new OperationKey("POST /refunds"), name),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), []), new ExampleEndorsement(reviewer, PassedAt)));

    private static ImportedExampleRequest Request(string example) => new(
        "POST /refunds", example, "POST", "/refunds", string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{\"amount\":4990}");

    private PublishedContractTexts Texts() =>
        new(new ImportedContractTextsOfDesign(microcks), new ContractOperationsDescriptions(new YamlContractDescriptions()));

    /// <summary>The requests Microcks imported cannot be read now: Microcks does not answer.</summary>
    private sealed class UnreadableRequests : IExampleRequestsGateway
    {
        public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromException<IReadOnlyList<ImportedExampleRequest>>(new CatalogueContractUnavailableException());
    }

    private ProjectApiOperationsUseCase Projection(string[] names) =>
        new(Catalogue(names), new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks), new ContractOperationsDescriptions(new YamlContractDescriptions())), kept, kept, NoExampleRequests.Instance);

    private ReadApiOperationUseCase Page(string[] names, Uri? mocks) =>
        new(Catalogue(names), kept, new StalenessThreshold(TimeSpan.FromDays(7)), mocks, new PassClock());

    private static KeptCatalogue Catalogue(string[] names) => new(InternalCatalogue.Of(
        [.. names.Select(name => new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null))))],
        PassedAt));

    /// <summary>Microcks as each scenario makes it answer for the contract of an API: a text, none, or a failure.</summary>
    private sealed class Contracts : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>([]);

        private readonly Dictionary<string, string> answers = [];

        public void Answer(string name, string answer) => answers[name] = answer;

        public static IReadOnlyList<ImportedApi> ImportedApis() => [];


        public ContractDocument? ContractOf(ApiIdentity api) => answers[api.Name.Value] switch
        {
            "not described" => new ContractDocument(api.Name.Value + ".yaml", "asyncapi: 3.0.0\n"),
            "no longer in Microcks" => null,
            "not readable" => throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi),
            "not supported" => throw new ContractNotSupportedException(api.Name.Value + ".yaml"),
            "Microcks unavailable" => throw new MicrocksUnavailableException(),
            var text => new ContractDocument(api.Name.Value + ".yaml", text),
        };
    }

    /// <summary>The operations kept per API, as in a document written before the counts were kept: no call counted of any of them.</summary>
    private sealed class KeptOperations : IApiOperationsStoreGateway, IOperationTrafficGateway
    {
        private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> operations = [];
        private readonly Dictionary<ApiIdentity, IReadOnlyList<ImportedExampleRequest>> requests = [];

        public Task WriteAsync(ApiIdentity api, CatalogueOperationDescription described, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> kept, CancellationToken cancellationToken)
        {
            operations[api] = described;
            requests[api] = kept;
            return Task.CompletedTask;
        }

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(operations.GetValueOrDefault(api));

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

        public Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(requests.GetValueOrDefault(api) ?? []);

        public ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ObservedApiTraffic>>([]);
    }
}
