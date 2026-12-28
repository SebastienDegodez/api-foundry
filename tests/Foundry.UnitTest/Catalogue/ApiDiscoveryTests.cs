using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// What a person discovers from the command line (FR-501), for the shapes the scenarios of api-discovery.feature do not
/// have: an argument that is optional, an owner Foundry cannot tell, an API of another protocol, operations in no group.
/// </summary>
public sealed class ApiDiscoveryTests
{
    private static readonly ApiOwner Checkout = ApiOwner.Of([new TeamSpaceId("checkout-team")]);

    [Fact]
    public void The_arguments_are_the_parameters_of_the_path_then_the_fields_a_person_fills_in_the_order_of_the_contract()
    {
        var signature = Signature("PUT /payments/{paymentId}/refunds/{refundId}",
            Field(CallPlace.Path, "refundId", true), Field(CallPlace.Query, "dryRun", false), Field(CallPlace.Header, "Idempotency-Key", true),
            Field(CallPlace.Header, "Authorization", true), Field(CallPlace.Cookie, "session", false),
            Field(CallPlace.Body, "billing", false), Field(CallPlace.Body, "billing.city", true),
            Field(CallPlace.Body, "owner", true), Field(CallPlace.Body, "owner.name", true), Field(CallPlace.Body, "items", true), Field(CallPlace.Body, "items[].sku", true));

        Assert.Equal(
            [
                Argument(CallPlace.Path, "paymentId", true), Argument(CallPlace.Path, "refundId", true), Argument(CallPlace.Query, "dryRun", false),
                Argument(CallPlace.Header, "Idempotency-Key", true), Argument(CallPlace.Body, "billing.city", false),
                Argument(CallPlace.Body, "owner.name", true), Argument(CallPlace.Body, "items", true),
            ],
            signature.Arguments());
        Assert.Empty(Signature("GET /payments").Arguments());
    }

    [Theory]
    [InlineData(CallPlace.Cookie, true, false)]
    [InlineData(CallPlace.Cookie, false, true)]
    [InlineData(CallPlace.Query, true, true)]
    public void An_operation_is_callable_unless_it_requires_what_no_call_sends(CallPlace place, bool required, bool callable)
    {
        var fields = new CallableFields([Field(place, "sid", required), Field(CallPlace.Body, "amount", true)]);

        Assert.Equal(callable, new OperationSignature(new OperationName(new OperationKey("GET /carts"), new OperationId("carts.list")), fields).IsCallable());
        Assert.False(new OperationSignature(new OperationName(new OperationKey("GET /carts"), null), fields).IsCallable());
    }

    [Fact]
    public async Task An_api_shows_its_divergences_and_its_status_only_when_a_team_owns_it()
    {
        var divergences = new DiscoveredDivergencesViewModel(1, 2, 3, DateTimeOffset.UnixEpoch);
        var score = new DiscoveredScoreViewModel(new(84, "agent-ready", null), new(62, "almost-ready", null));
        DiscoveredApiViewModel[] served =
        [
            new(ApiIdentity.Of("checkout-api", "1.8.0"), new CataloguedApi(Checkout, ApiProtocol.Events), null, divergences),
            new(ApiIdentity.Of("geo-referential", "1.3.0"), new CataloguedApi(ApiOwner.Common(), ApiProtocol.Rest), null, divergences),
            new(ApiIdentity.Of("legacy-orders", "0.9.0"), new CataloguedApi(ApiOwner.Unknown(), ApiProtocol.Rest), null, divergences),
        ];
        var instance = new Instance { Apis = new DiscoveredApisViewModel(DateTimeOffset.UnixEpoch, served), Scores = served.ToDictionary(api => api.Api.Name, _ => score) };

        var discovered = await new DiscoverApisUseCase(instance, instance).HandleAsync(new DiscoverApisQuery(CatalogueScopeChoice.Common), TestContext.Current.CancellationToken);

        Assert.Equal((CatalogueScopeChoice.Common, DateTimeOffset.UnixEpoch), (instance.Asked!.Value, discovered.ReadAt!.Value));
        Assert.Equal([served[0] with { Score = score }, served[1] with { Divergences = null }, served[2] with { Divergences = null }], discovered.Apis);
    }

    [Fact]
    public async Task The_operations_are_grouped_where_the_contract_first_names_the_group_and_those_in_none_keep_no_name()
    {
        var instance = new Instance
        {
            Operations = new ServedSignatures(new ApiVersion("1.8.0"), new CataloguedApi(Checkout, ApiProtocol.Rest),
            [
                new("carts", Signature("GET /carts")), new(null, Signature("GET /health")), new("carts", new OperationSignature(new(new OperationKey("POST /carts"), new OperationId("carts.create")), new CallableFields([])))
            ]),
        };

        var listed = await new ListCallableOperationsUseCase(instance).HandleAsync(new ListCallableOperationsQuery(new ApiName("checkout-api")), TestContext.Current.CancellationToken);

        Assert.Equal(["carts", null], listed.Groups.Select(group => group.Name));
        Assert.Equal([(null, "GET /carts"), ("carts.create", "POST /carts")], listed.Groups[0].Operations.Select(operation => (operation.Operation?.Text, operation.Key.Value)));
        // FR-506: what a call writes is told by the verb.
        Assert.Equal([false, true], listed.Groups[0].Operations.Select(operation => operation.Writes));
        Assert.Equal("1.8.0", listed.Version.Value);
    }

    [Fact]
    public async Task An_api_no_command_calls_lists_no_operation()
    {
        var api = new ApiName("legacy-orders");

        var events = await Assert.ThrowsAsync<ProtocolNotCallableException>(() => Refused(Checkout, ApiProtocol.Events, api));
        var unknown = await Assert.ThrowsAsync<ApiWithoutOwnerException>(() => Refused(ApiOwner.Unknown(), ApiProtocol.Events, api));

        Assert.Equal((api, ApiProtocol.Events, "ProtocolNotCallable"), (events.Api, events.Protocol, events.Message));
        Assert.Equal(api, unknown.Api);
        Assert.Equal((api, "OperationFieldsNotServed"), (new OperationFieldsNotServedException(api).Api, new OperationFieldsNotServedException(api).Message));
    }

    // AC-04: the page of the command line names each team space of the person, even one that owns no API.
    [Fact]
    public async Task The_catalogue_names_the_team_spaces_of_the_person_who_reads_it()
    {
        var reading = new ReadCatalogueUseCase(new KeptCatalogue(), new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System, SignedInUser.MemberOf("checkout-team", "loyalty-team"));

        var catalogue = await reading.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);

        Assert.Equal(["checkout-team", "loyalty-team"], catalogue.MyTeams.Select(team => team.Value));
    }

    private static Task<CallableOperationsViewModel> Refused(ApiOwner owner, ApiProtocol protocol, ApiName api) =>
        new ListCallableOperationsUseCase(new Instance { Operations = new ServedSignatures(new ApiVersion("1"), new CataloguedApi(owner, protocol), []) })
            .HandleAsync(new ListCallableOperationsQuery(api), TestContext.Current.CancellationToken);

    private static OperationSignature Signature(string key, params CallableField[] fields) => new(new OperationName(new OperationKey(key), null), new CallableFields(fields));

    private static OperationArgument Argument(CallPlace place, string name, bool required) => new(new CallableSpot(place, name), required);

    private static CallableField Field(CallPlace place, string name, bool required) => new(
        new CallableSpot(place, name),
        new CallableRule(required, new CallableType(new CallableKind(null, null), new CallableValues([], new CallableRange(null, null)))));

    private sealed class Instance : IDiscoverableApisGateway, IDiscoverableScoresGateway, IOperationSignaturesGateway
    {
        public DiscoveredApisViewModel? Apis { get; init; }

        public IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel> Scores { get; init; } = new Dictionary<ApiName, DiscoveredScoreViewModel>();

        public ServedSignatures? Operations { get; init; }

        public CatalogueScopeChoice? Asked { get; private set; }

        public Task<DiscoveredApisViewModel> ServedAsync(CatalogueScopeChoice scope, CancellationToken cancellationToken)
        {
            Asked = scope;
            return Task.FromResult(Apis!);
        }

        public Task<IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel>> ServedAsync(CancellationToken cancellationToken) => Task.FromResult(Scores);

        public Task<ServedSignatures> ServedAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(Operations!);
    }
}
