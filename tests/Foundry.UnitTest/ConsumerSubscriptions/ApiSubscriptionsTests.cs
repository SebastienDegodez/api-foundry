using Foundry.UnitTest.Authorization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ConsumerSubscriptions;

/// <summary>
/// The consumers by declaration of an operation (#561, FR-303, NFR-03): a subscription covers the whole API or one operation,
/// named by its identifier or its verb and path; each team once, the traffic first (Q3); the subscriptions of a team to an
/// API; and the notices of a proposed version to the subscribed teams.
/// </summary>
public sealed class ApiSubscriptionsTests
{
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly DateTimeOffset Declared = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly OperationName Refunds = new(new OperationKey("POST /refunds"), new OperationId("refunds.create"));
    private static readonly OperationName Capture = new(new OperationKey("POST /payments/{id}/capture"), null);

    private static readonly ServiceTeams Teams = ServiceTeams.Of(
    [
        new ServiceDeclaration(new ServiceName("checkout-service"), new TeamSpaceId("checkout-team")),
        new ServiceDeclaration(new ServiceName("loyalty-service"), new TeamSpaceId("fidelite")),
    ]);

    [Theory]
    [InlineData("acme-payments", null, true)]
    [InlineData("acme-payments", "refunds.create", true)]
    [InlineData("acme-payments", "POST /refunds", true)]
    [InlineData("acme-payments", "payments.capture", false)]
    [InlineData("acme-orders", null, false)]
    [InlineData("acme-orders", "refunds.create", false)]
    public void A_subscription_covers_the_whole_api_or_its_operation_by_either_name(string api, string? operation, bool covers)
    {
        Assert.Equal(covers, new SubscriptionTarget(new ApiName(api), operation).Covers(Payments, Refunds));
    }

    [Fact]
    public void An_operation_without_identifier_is_covered_by_its_verb_and_path()
    {
        Assert.True(new SubscriptionTarget(Payments, "POST /payments/{id}/capture").Covers(Payments, Capture));
        Assert.False(new SubscriptionTarget(Payments, "refunds.create").Covers(Payments, Capture));
    }

    [Fact]
    public void Each_team_covering_the_operation_is_named_once_by_name_with_its_earliest_declaration()
    {
        var subscriptions = ApiSubscriptions.Of(
        [
            Subscription("facturation", null, Declared.AddDays(1)),
            Subscription("checkout-team", "refunds.create", Declared),
            Subscription("checkout-team", null, Declared.AddDays(-1)),
            Subscription("orders-team", "payments.capture", Declared),
        ]);

        var beside = subscriptions.Beside(Payments, Refunds, CallingServices.None, Teams);

        Assert.Equal([("checkout-team", Declared.AddDays(-1)), ("facturation", Declared.AddDays(1))],
            beside.Declared.Select(subscription => (subscription.Team.Value, subscription.DeclaredAt())));
        Assert.Empty(beside.Subscribed);
        Assert.Equal(["checkout-team", "facturation"], subscriptions.TeamsCovering(Payments, Refunds).Select(team => team.Value));
    }

    [Fact]
    public void A_team_seen_in_the_traffic_and_subscribed_is_named_once_by_its_service()
    {
        var subscriptions = ApiSubscriptions.Of([Subscription("checkout-team", "refunds.create", Declared), Subscription("facturation", null, Declared)]);
        var seen = CallingServices.Of([new ServiceName("loyalty-service"), new ServiceName("checkout-service"), new ServiceName("undeclared-service")]);

        var beside = subscriptions.Beside(Payments, Refunds, seen, Teams);

        Assert.Equal(["facturation"], beside.Declared.Select(subscription => subscription.Team.Value));
        Assert.Equal(["checkout-service"], beside.Subscribed.Select(service => service.Text));
    }

    [Fact]
    public async Task The_row_of_an_operation_names_the_services_of_the_subscribed_teams_seen_in_the_traffic_in_order()
    {
        var catalogue = new KeptCatalogue(InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of(Payments.Value, "2.4.1"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(Declared)))], []),
            new CataloguePass(Declared, VersionComparisons.Of([Comparison(Changed(Refunds))]))));
        var traffic = new OperationTraffic(Refunds.Key.Value, 2, [])
        {
            Consumers = ConsumerTraffic.Of([new ObservedCallerTraffic("loyalty-service", 1), new ObservedCallerTraffic("checkout-service", 1)]),
        };
        var subscribed = ApiSubscriptions.Of([Subscription("fidelite", null, Declared), Subscription("checkout-team", "refunds.create", Declared)]);

        var subscriptions = await new ReadApiSubscriptionsUseCase(catalogue, new KeptTraffic(new OperationsTraffic(Declared, [traffic])), new ConsumerTeams(Teams, subscribed), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiSubscriptionsQuery(Payments, new TeamSpaceId("checkout-team")), TestContext.Current.CancellationToken);

        var row = Assert.Single(subscriptions.Operations);
        Assert.Equal(["checkout-service", "loyalty-service"], row.Subscribed);
        Assert.Empty(row.Declared);
    }

    [Fact]
    public void Consumers_no_service_calls_and_no_team_subscribes_to_are_not_subscribed_only()
    {
        Assert.False(new NoticedConsumers(CallingServices.None, []).IsSubscribedOnly());
        Assert.True(new NoticedConsumers(CallingServices.None, [new TeamSpaceId("facturation")]).IsSubscribedOnly());
    }

    [Fact]
    public void The_subscriptions_of_a_team_to_an_api_are_its_own_in_their_order()
    {
        var subscriptions = ApiSubscriptions.Of(
        [
            Subscription("checkout-team", "refunds.create", Declared),
            Subscription("facturation", null, Declared),
            Subscription("checkout-team", null, Declared.AddDays(1)),
            new ApiSubscription(new TeamSpaceId("checkout-team"), new SubscriptionDeclaration(new SubscriptionTarget(new ApiName("acme-orders"), null), Declared)),
        ]);

        Assert.Equal(["refunds.create", null], subscriptions.OfTeam(new TeamSpaceId("checkout-team"), Payments).Select(subscription => subscription.Declaration.Target.Operation));
        Assert.Empty(ApiSubscriptions.None.OfTeam(new TeamSpaceId("checkout-team"), Payments));
    }

    [Fact]
    public void A_subscribed_team_is_noticed_of_each_operation_it_covers_by_subscription_and_a_team_seen_by_its_services()
    {
        var comparison = Comparison(Changed(Refunds), Changed(Capture));
        var consumers = OperationConsumers.Of([KeyValuePair.Create(Refunds.Key, CallingServices.Of([new ServiceName("loyalty-service"), new ServiceName("checkout-service")]))]);
        var subscriptions = ApiSubscriptions.Of([Subscription("checkout-team", null, Declared), Subscription("facturation", "refunds.create", Declared)]);

        var notices = ConsumerNoticing.NoticesOf(comparison, consumers, Teams, subscriptions);

        Assert.Equal(
            [
                "fidelite: refunds.create=loyalty-service",
                "checkout-team: refunds.create=checkout-service POST /payments/{id}/capture=subscribed",
                "facturation: refunds.create=subscribed",
            ],
            notices.Select(Text));
    }

    [Fact]
    public void A_subscription_to_another_operation_or_another_api_notices_nothing()
    {
        var subscriptions = ApiSubscriptions.Of(
        [
            Subscription("checkout-team", "refunds.create", Declared),
            new ApiSubscription(new TeamSpaceId("facturation"), new SubscriptionDeclaration(new SubscriptionTarget(new ApiName("acme-orders"), null), Declared)),
        ]);

        Assert.Empty(ConsumerNoticing.NoticesOf(Comparison(Changed(Capture)), OperationConsumers.None, Teams, subscriptions));
    }

    private static string Text(TeamNotice notice) => notice.Team.Value + ": " + string.Join(' ', notice.Notice.Operations.Select(operation =>
        operation.Operation.Shown() + "=" + (operation.IsSubscribedOnly() ? "subscribed" : string.Join(',', operation.Services.Select(service => service.Text)))));

    private static ApiSubscription Subscription(string team, string? operation, DateTimeOffset at) =>
        new(new TeamSpaceId(team), new SubscriptionDeclaration(new SubscriptionTarget(Payments, operation), at));

    private static ChangedOperation Changed(OperationName operation) => new(operation,
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))]));

    private static VersionComparison Comparison(params ChangedOperation[] changes) => new(
        new ComparisonSubject(Payments, new ProposingPullRequest(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(Declared), ChangedOperations.Of(changes))));

    private sealed class KeptCatalogue(InternalCatalogue kept) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(kept);
    }

    /// <summary>The traffic the last pass kept for every version, no description nor request kept.</summary>
    private sealed class KeptTraffic(OperationsTraffic traffic) : IKeptApiOperationsGateway
    {
        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<CatalogueOperationDescription?>(null);

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(traffic);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }

    private sealed class ConsumerTeams(ServiceTeams declared, ApiSubscriptions subscribed) : IConsumerTeamsGateway
    {
        public Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) => Task.FromResult(declared);

        public Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken) => Task.FromResult(subscribed);
    }
}
