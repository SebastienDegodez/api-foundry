using Foundry.Application.Design.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Catalogue;
using Foundry.UnitTest.Authorization;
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
/// knows no Microcks. Beside the operations, the pass keeps the requests of the reviewed examples only, for the trial on the
/// mock (EP-001-S08), and an API whose contract cannot be described keeps those of before.
/// </summary>
public sealed class ApiOperationsProjectionTest
{
    private const string RefundsContract = "openapi: 3.0.3\ninfo: {title: T, version: '1'}\npaths:\n  /refunds:\n    post: {operationId: refunds.create, tags: [remboursements]}\n";

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly string[] DictionaryOrigin = ["dictionary"];

    private readonly Contracts microcks = new();
    private readonly KeptOperations kept = new();
    private readonly CatalogueSources sources = new();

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
        // Its score must say that the last contract cannot be read: the text is kept apart when Microcks gave one.
        Assert.Equal(failure == "not described" ? [(AcmePayments, "asyncapi: 3.0.0\n")] : [], kept.Undescribed);
    }

    // EP-001-S16 (Q1): Microcks holds no OpenAPI contract of an Events, GraphQL or gRPC API, so none is described from a contract,
    // and the REST APIs beside them still are; an Events API Microcks serves no operation for keeps none (EP-001-S24).
    [Theory]
    [InlineData("EVENT")]
    [InlineData("GRAPHQL")]
    [InlineData("GRPC")]
    public async Task An_API_of_another_protocol_than_REST_of_the_catalogue_is_never_described(string protocol)
    {
        microcks.Answer("orders-events", RefundsContract);
        microcks.Answer("ledger-export", RefundsContract);
        var catalogue = new KeptCatalogue();
        await catalogue.WriteAsync(InternalCatalogue.Of(
            [
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("orders-events", "1.2.0"), new ApiProtocol(protocol)), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))),
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("ledger-export", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))),
            ],
            PassedAt), TestContext.Current.CancellationToken);

        await new ProjectApiOperationsUseCase(catalogue, new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks),
            new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), kept, kept, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(await kept.ReadAsync(ApiIdentity.Of("orders-events", "1.2.0"), TestContext.Current.CancellationToken));
        Assert.Equal(["refunds.create"], (await kept.ReadAsync(ApiIdentity.Of("ledger-export", "2.3.0"), TestContext.Current.CancellationToken))?.Operations.Select(operation => operation.Name));
    }

    // One team's text Foundry cannot read, whatever the reason, never leaves the APIs of the others without their operations.
    [Fact]
    public async Task Whatever_fails_for_one_API_the_others_are_kept_and_the_failure_names_it()
    {
        var stop = TestContext.Current.CancellationToken;
        CatalogueEntry Entry(string name, ApiProtocol protocol) =>
            new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), protocol), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));
        var catalogue = new KeptCatalogue(InternalCatalogue.Of(
            [Entry("a-broken", ApiProtocol.Rest), Entry("b-events", ApiProtocol.Events), Entry("c-broken", ApiProtocol.GraphQl), Entry("d-graph", ApiProtocol.GraphQl), Entry("e-grpc", ApiProtocol.Grpc), Entry("f-broken", ApiProtocol.Grpc), Entry("g-soap", new ApiProtocol("SOAP_HTTP"))], PassedAt));

        var failures = await Assert.ThrowsAsync<AggregateException>(() =>
            new ProjectApiOperationsUseCase(catalogue, new BrokenTexts(), kept, kept, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), stop));

        Assert.Equal(["The operations of a-broken could not be kept", "The operations of c-broken could not be kept", "The operations of f-broken could not be kept"], failures.InnerExceptions.Select(failure => failure.Message).Order(StringComparer.Ordinal));
        Assert.All(failures.InnerExceptions, failure => Assert.IsType<InvalidOperationException>(Assert.IsType<OperationsNotKeptException>(failure).InnerException));
        Assert.Equal("SUBSCRIBE b-events", (await kept.ReadAsync(ApiIdentity.Of("b-events", "1.0.0"), stop))!.Operations.Single().Key);
        Assert.Equal("QUERY d-graph", (await kept.ReadAsync(ApiIdentity.Of("d-graph", "1.0.0"), stop))!.Operations.Single().Key);
        Assert.Null(await kept.ReadAsync(ApiIdentity.Of("c-broken", "1.0.0"), stop));
        Assert.Equal("CALL e-grpc", (await kept.ReadAsync(ApiIdentity.Of("e-grpc", "1.0.0"), stop))!.Operations.Single().Key);
        Assert.Null(await kept.ReadAsync(ApiIdentity.Of("g-soap", "1.0.0"), stop));
    }

    /// <summary>Texts whose reading fails for any API named broken.</summary>
    private sealed class BrokenTexts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new InvalidOperationException(api.Name.Value);

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => throw new InvalidOperationException(content);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => Served("SUBSCRIBE", api);

        public ValueTask<CatalogueOperationDescription?> GraphQlOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => Served("QUERY", api);

        public ValueTask<CatalogueOperationDescription?> GrpcOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => Served("CALL", api);

        private static ValueTask<CatalogueOperationDescription?> Served(string verb, ApiIdentity api) => api.Name.Value.EndsWith("broken", StringComparison.Ordinal)
            ? throw new InvalidOperationException(api.Name.Value)
            : ValueTask.FromResult<CatalogueOperationDescription?>(new CatalogueOperationDescription([new CatalogueOperation(verb + " " + api.Name.Value, null, null, [])]));
    }

    // EP-001-S24: an Events API keeps the operations Microcks serves for it; Microcks not answering, it keeps those of before.
    [Fact]
    public async Task An_Events_API_keeps_the_operations_Microcks_serves_and_those_of_before_when_Microcks_does_not_answer()
    {
        var orders = ApiIdentity.Of("orders-events", "1.2.0");
        var catalogue = new KeptCatalogue(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(orders, ApiProtocol.Events), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], PassedAt));
        sources.Serve(orders, ["SUBSCRIBE orders/created"]);
        var projection = new ProjectApiOperationsUseCase(catalogue, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources),
            new ContractOperationsDescriptions(new YamlContractDescriptions()), new EventOperationsOfDesign(sources)), kept, kept, NoExampleRequests.Instance);

        await projection.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
        var listed = await kept.ReadAsync(orders, TestContext.Current.CancellationToken);
        sources.StopMicrocks();
        await projection.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal([("SUBSCRIBE orders/created", "SUBSCRIBE orders/created", (string?)null)], listed?.Operations.Select(operation => (operation.Name, operation.Key, operation.Group)));
        Assert.Equal([], listed?.Operations.SelectMany(operation => operation.Fields));
        Assert.Same(listed, await kept.ReadAsync(orders, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_parameters_whose_type_is_combined_are_kept_beside_the_fields_served_as_before()
    {
        microcks.Answer("acme-payments", """
            openapi: 3.1.0
            info: {title: acme-payments, version: 2.3.0}
            paths:
              /payments/{paymentId}/refunds/{refundId}:
                get:
                  operationId: refunds.get
                  parameters:
                    - {name: paymentId, in: path, required: true, schema: {allOf: [{type: integer}]}}
                    - {name: refundId, in: path, required: true, schema: {type: integer}}
                    - {name: since, in: query, schema: {type: [string, integer]}}
              /payments/{paymentId}:
                get:
                  operationId: payments.get
                  parameters:
                    - {name: paymentId, in: path, required: true, schema: {type: integer}}
            """);

        await Projection(["acme-payments"]).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        var described = await kept.ReadAsync(ApiIdentity.Of("acme-payments", "2.3.0"), TestContext.Current.CancellationToken);
        Assert.NotNull(described);
        Assert.Equal(["paymentId", "since"], described.Operations[0].CombinedParameters);
        Assert.Equal(new CatalogueFieldType("integer", null, null, null), described.Operations[0].Fields[0].Type);
        Assert.Null(described.Operations[1].CombinedParameters);
    }

    [Fact]
    public async Task Before_the_first_pass_of_the_catalogue_no_operation_is_described()
    {
        microcks.Answer("acme-payments", RefundsContract);

        await new ProjectApiOperationsUseCase(new KeptCatalogue(), new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks),
            new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), kept, kept, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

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

    [Fact]
    public async Task The_pass_keeps_the_requests_of_the_reviewed_examples_only()
    {
        sources.Hold(AcmePayments, new ContractDocument("acme-payments-2.3.0.yaml", RefundsContract));
        var imported = new ImportedExampleRequests();
        imported.Import(AcmePayments, Request("remboursement-nominal", "/refunds"));
        imported.Import(AcmePayments, Request("remboursement-partiel", "/refunds"));

        await ReviewedProjection(imported).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal(["remboursement-nominal"], (await sources.ExampleRequestsOfAsync(AcmePayments, TestContext.Current.CancellationToken)).Select(request => request.Example));
    }

    [Fact]
    public async Task An_API_whose_contract_cannot_be_described_keeps_the_requests_kept_before()
    {
        await sources.WriteAsync(AcmePayments,
            new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, [])]), new OperationsTraffic(PassedAt, []),
            [Request("remboursement-nominal", "/refunds")], TestContext.Current.CancellationToken);
        var imported = new ImportedExampleRequests();
        imported.Import(AcmePayments, Request("remboursement-nominal", "/refunds/elsewhere"));

        await ReviewedProjection(imported).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Equal(["/refunds"], (await sources.ExampleRequestsOfAsync(AcmePayments, TestContext.Current.CancellationToken)).Select(request => request.Path));
    }

    private ProjectApiOperationsUseCase Projection(string[] names) =>
        new(Catalogue(names), new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), kept, kept, NoExampleRequests.Instance);

    private ReadApiOperationUseCase Page(string[] names, Uri? mocks) =>
        new(Catalogue(names), kept, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), new PassClock()), mocks, SignedInUser.MemberOf());

    /// <summary>The pass over the contracts and the stores of <see cref="sources"/>, the catalogue holding <see cref="ReviewedCatalogue"/>.</summary>
    private ProjectApiOperationsUseCase ReviewedProjection(IExampleRequestsGateway imported) =>
        new(ReviewedCatalogue(), new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            sources, sources, imported);

    /// <summary>
    /// The catalogue the pass kept: acme-payments, with « remboursement-nominal » of refunds.create reviewed by Inès, and
    /// « remboursement-partiel » accepted by the team's rule.
    /// </summary>
    private static KeptCatalogue ReviewedCatalogue() => new(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(AcmePayments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))).ExaminedAs(ApiExamples.Of(
            [
                Delivered("remboursement-nominal", new ExampleReviewer("Inès", PassedAt.AddDays(-1))),
                Delivered("remboursement-partiel", null),
            ])),
        ],
        PassedAt));

    private static DeliveredApiExample Delivered(string example, ExampleReviewer? reviewer) => new(
        new ExampleOfOperation(new OperationKey("POST /refunds"), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), DictionaryOrigin.ToValueList()), new ExampleEndorsement(reviewer, PassedAt.AddHours(-12))));

    private static ImportedExampleRequest Request(string example, string path) => new(
        "POST /refunds", example, "POST", path, string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{}");

    private static KeptCatalogue Catalogue(string[] names) => new(InternalCatalogue.Of(
        [.. names.Select(name => new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))))],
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

        internal List<(ApiIdentity Api, string Text)> Undescribed { get; } = [];

        public Task KeepUndescribedAsync(ApiIdentity api, string text, CancellationToken cancellationToken)
        {
            Undescribed.Add((api, text));
            return Task.CompletedTask;
        }

        public Task WriteAsync(ApiIdentity api, CatalogueOperationDescription described, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests, CancellationToken cancellationToken)
        {
            operations[api] = described;
            return Task.CompletedTask;
        }

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(operations.GetValueOrDefault(api));

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);

        public ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ObservedApiTraffic>>([]);
    }
}
