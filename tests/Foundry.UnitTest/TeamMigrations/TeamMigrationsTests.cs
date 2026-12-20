using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;

// The rules of the teams migrated the scenarios of team-migrations.feature do not reach (EP-003-S11, FR-305, FR-303): the
// version a call names by the prefix of its path (Q4), the calls of another API or version left out, the calls of one
// service summed, a service two teams declare, the order of the teams remaining, the teams subscribed apart (Q1), and the
// projection and the reading before a pass or without comparison.
namespace Foundry.UnitTest.TeamMigrations;

public sealed class TeamMigrationsTests
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly ComparedVersions Versions = new(new ApiVersion("2.4.1"), new ApiVersion("3.0.0"));

    [Theory]
    [InlineData("POST /v3/refunds", "2.4.1", "3.0.0")]
    [InlineData("POST /v2/refunds", "3.0.0", "2.4.1")]
    [InlineData("GET /V3", "2.4.1", "3.0.0")]
    [InlineData("POST /v4/refunds", "2.4.1", "2.4.1")]
    [InlineData("POST /v30/refunds", "2.4.1", "2.4.1")]
    [InlineData("POST /v3refunds", "2.4.1", "2.4.1")]
    [InlineData("POST /refunds/v3/x", "2.4.1", "2.4.1")]
    [InlineData("POST /refunds", "3.0.0", "3.0.0")]
    public void A_call_is_of_the_version_the_prefix_of_its_path_names_else_of_the_version_it_was_counted_under(string operation, string counted, string called) =>
        Assert.Equal(new ApiVersion(called), Versions.Called(new OperationKey(operation), new ApiVersion(counted)));

    [Theory]
    [InlineData("v3", "3", true)]
    [InlineData("3.0.0", "3", true)]
    [InlineData("30.0.0", "3", false)]
    [InlineData("latest", "3", false)]
    public void A_version_has_the_major_its_first_digits_write(string version, string major, bool names) =>
        Assert.Equal(names, new VersionMajor(major).Names(new ApiVersion(version)));

    [Fact]
    public void A_comparison_compares_its_two_versions_of_its_api_only()
    {
        var comparison = Comparison("acme-payments");

        Assert.Equal(
            [true, true, false, false],
            new[] { ("acme-payments", "2.4.1"), ("acme-payments", "3.0.0"), ("acme-payments", "1.0.0"), ("acme-orders", "2.4.1") }
                .Select(version => comparison.Compares(ApiIdentity.Of(version.Item1, version.Item2))));
    }

    [Fact]
    public void The_latest_comparisons_keep_the_most_recent_of_each_api()
    {
        var older = Comparison("acme-payments", "2.0.0", "2.4.1", Pass.AddDays(-1));

        var latest = VersionComparisons.Of([older, Comparison("acme-payments"), Comparison("acme-orders")]).Latest();

        Assert.Equal(
            ["acme-orders 2.4.1 → 3.0.0", "acme-payments 2.4.1 → 3.0.0"],
            latest.Select(comparison => $"{comparison.Api().Value} {comparison.Versions().Current.Value} → {comparison.Versions().Proposed.Value}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_calls_of_one_service_of_one_version_are_summed()
    {
        var calls = VersionCalls.Counted(Pass, [Call("billing-service", "2.4.1", 800), Call("billing-service", "2.4.1", 70), Call("billing-service", "3.0.0", 5)]);

        Assert.Equal([Call("billing-service", "2.4.1", 870), Call("billing-service", "3.0.0", 5)], calls.ToList());
        Assert.Equal(Pass, calls.CountedAt);
        Assert.Null(VersionCalls.None.CountedAt);
    }

    [Fact]
    public void The_calls_of_another_api_or_of_another_version_make_no_team()
    {
        var migrations = Migrations([Call("billing-service", "1.0.0", 9), new VersionCall(ApiIdentity.Of("acme-orders", "2.4.1"), new ServiceName("orders-service"), 4)]);

        Assert.Equal((0, 0), (migrations.Migrated(), migrations.Total()));
    }

    [Fact]
    public void A_service_two_teams_declare_counts_for_each_and_a_team_with_one_service_left_on_the_old_version_is_not_migrated()
    {
        var teams = ServiceTeams.Of([Declared("shared-batch", "loyalty-team"), Declared("shared-batch", "fraud-team"), Declared("fraud-service", "fraud-team")]);

        var migrations = Migrations([Call("shared-batch", "3.0.0", 7), Call("fraud-service", "2.4.1", 3)], teams);

        Assert.Equal((1, 2), (migrations.Migrated(), migrations.Total()));
        var fraud = Assert.Single(migrations.Remaining());
        Assert.Equal(new ConsumingTeam("fraud-team"), fraud.Team);
        Assert.Equal(["fraud-service", "shared-batch"], fraud.Services.Select(service => service.Service.Text));
    }

    [Fact]
    public void The_teams_remaining_come_by_their_calls_of_the_old_version_the_most_first_then_by_name()
    {
        var migrations = Migrations([Call("c-service", "2.4.1", 5), Call("b-service", "2.4.1", 9), Call("a-service", "2.4.1", 5)]);

        Assert.Equal(["b-service", "a-service", "c-service"], migrations.Remaining().Select(team => team.Team.Name));
    }

    [Fact]
    public void A_team_subscribed_to_the_api_is_apart_only_while_none_of_its_services_is_seen()
    {
        var teams = ServiceTeams.Of([Declared("billing-service", "billing-team")]);
        var subscriptions = ApiSubscriptions.Of([
            Subscription("qa-team", "acme-payments"), Subscription("qa-team", "acme-payments"), Subscription("billing-team", "acme-payments"),
            Subscription("audit-team", "acme-payments", "refunds.create"), Subscription("orders-team", "acme-orders")]);

        var migrations = VersionCalls.Counted(Pass, [Call("billing-service", "2.4.1", 1)]).MigrationOf(Comparison("acme-payments"), teams, subscriptions);

        Assert.Equal(["audit-team", "qa-team"], migrations.Silent.Select(team => team.Value));
        Assert.Equal(1, migrations.Total());
    }

    [Fact]
    public async Task The_projection_writes_nothing_before_the_first_pass_of_the_catalogue()
    {
        var store = new KeptCatalogue(null);

        await new ProjectVersionCallsUseCase(store, new Counted([])).HandleAsync(new ProjectVersionCallsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(store.Written);
    }

    [Fact]
    public async Task The_projection_writes_nothing_while_the_catalogue_keeps_no_comparison()
    {
        var store = new KeptCatalogue(Catalogue(VersionComparisons.None));
        var counted = new Counted([Observed("acme-payments", "2.4.1", "POST /refunds", ("billing-service", 870))]);

        await new ProjectVersionCallsUseCase(store, counted).HandleAsync(new ProjectVersionCallsCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(store.Written);
        Assert.Null(counted.AskedUntil);
    }

    [Fact]
    public async Task The_projection_keeps_the_calls_of_the_two_versions_of_the_latest_comparison_dated_by_the_pass()
    {
        var store = new KeptCatalogue(Catalogue(VersionComparisons.Of([Comparison("acme-payments")])));
        var counted = new Counted([
            Observed("acme-payments", "2.4.1", "POST /refunds", ("billing-service", 870), ("fraud-service", 12)),
            Observed("acme-payments", "2.4.1", "POST /v3/refunds", ("fraud-service", 30)),
            Observed("acme-payments", "1.0.0", "POST /refunds", ("legacy-service", 4)),
            Observed("acme-orders", "2.4.1", "POST /orders", ("orders-service", 2))]);

        await new ProjectVersionCallsUseCase(store, counted).HandleAsync(new ProjectVersionCallsCommand(PassId.New()), TestContext.Current.CancellationToken);

        var written = store.Written!.VersionCalls;
        Assert.Equal(Pass, written.CountedAt);
        Assert.Equal([Call("billing-service", "2.4.1", 870), Call("fraud-service", "2.4.1", 12), Call("fraud-service", "3.0.0", 30)], written.ToList());
        Assert.Equal(Pass, counted.AskedUntil);
    }

    [Fact]
    public async Task A_pass_of_the_catalogue_keeps_the_calls_the_last_count_kept_with_their_date()
    {
        var sources = new ProposedVersionSources();
        var clock = new PassTime { Now = Pass };
        var repository = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        sources.Bind(new Domain.TeamContext.TeamBinding(new TeamSpaceId("payments-team"), new Domain.TeamContext.RepositoryScope(Forge.GitHub, repository.Value)));
        sources.Import(new ImportedApi(ApiIdentity.Of("acme-payments", "2.4.1"), [repository], []), TeamMigrationsSteps.Reference("acme-payments", "2.4.1"));
        var project = TeamMigrationsSteps.ProjectionOf(sources, clock);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        var calls = VersionCalls.Counted(Pass, [Call("billing-service", "2.4.1", 870)]);
        await sources.WriteAsync((await sources.ReadAsync(TestContext.Current.CancellationToken))!.WithVersionCalls(calls), TestContext.Current.CancellationToken);
        clock.Now = Pass.AddMinutes(10);

        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);

        var kept = (await sources.ReadAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal((Pass.AddMinutes(10), Pass), (kept.ProjectedAt, kept.VersionCalls.CountedAt));
        Assert.Equal(calls.ToList(), kept.VersionCalls.ToList());
    }

    [Fact]
    public async Task Reading_without_catalogue_or_without_comparison_of_the_api_answers_nothing()
    {
        var teams = new Teams();
        var user = SignedInUser.MemberOf("payments-team");

        Assert.Equal(TeamMigrationsViewModel.None,
            await new ReadTeamMigrationsUseCase(new KeptCatalogue(null), teams, user).HandleAsync(new ReadTeamMigrationsQuery(new ApiName("acme-payments")), TestContext.Current.CancellationToken));
        Assert.Equal(TeamMigrationsViewModel.None,
            await new ReadTeamMigrationsUseCase(new KeptCatalogue(Catalogue(VersionComparisons.Of([Comparison("acme-orders")]))), teams, user)
                .HandleAsync(new ReadTeamMigrationsQuery(new ApiName("acme-payments")), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Another_team_reads_how_many_teams_are_subscribed_without_traffic_never_their_names()
    {
        var migrations = VersionCalls.Counted(Pass, []).MigrationOf(Comparison("acme-payments"), ServiceTeams.None, ApiSubscriptions.Of([Subscription("qa-team", "acme-payments")]));

        var read = TeamMigrationsViewModel.Of(Versions, migrations, Pass, owner: false);

        Assert.Equal(new TeamMigrationsViewModel("2.4.1", "3.0.0", 0, 0) { VerifiedAt = Pass, Silent = 1 }, read);
    }

    private static Domain.Catalogue.TeamMigrations Migrations(IEnumerable<VersionCall> calls, ServiceTeams? teams = null) =>
        VersionCalls.Counted(Pass, calls).MigrationOf(Comparison("acme-payments"), teams ?? ServiceTeams.None, ApiSubscriptions.None);

    private static VersionCall Call(string service, string version, int calls) => new(ApiIdentity.Of("acme-payments", version), new ServiceName(service), calls);

    private static ServiceDeclaration Declared(string service, string team) => new(new ServiceName(service), new TeamSpaceId(team));

    private static ApiSubscription Subscription(string team, string api, string? operation = null) =>
        new(new TeamSpaceId(team), new SubscriptionDeclaration(new SubscriptionTarget(new ApiName(api), operation), Pass));

    private static ObservedApiTraffic Observed(string api, string version, string operation, params (string Service, int Calls)[] callers) =>
        new(ApiIdentity.Of(api, version), [new ObservedOperationTraffic(operation, callers.Sum(caller => caller.Calls), [])
        {
            Callers = [.. callers.Select(caller => new ObservedCallerTraffic(caller.Service, caller.Calls))],
        }]);

    private static InternalCatalogue Catalogue(VersionComparisons comparisons) =>
        InternalCatalogue.Of(CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.1"), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], []), new CataloguePass(Pass, comparisons));

    private static VersionComparison Comparison(string api, string current = "2.4.1", string proposed = "3.0.0", DateTimeOffset? proposedAt = null) => new(
        new ComparisonSubject(new ApiName(api), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)),
                new ComparisonPrint(new OperationsPrint("sha256:" + current), new OperationsPrint("sha256:" + proposed))),
            new ComparisonFindings(ComparisonState.ProposedAt(proposedAt ?? Pass), ChangedOperations.Of([]))));

    private sealed class KeptCatalogue(InternalCatalogue? kept) : ICatalogueStoreGateway
    {
        public InternalCatalogue? Written { get; private set; }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            Written = catalogue;
            return Task.CompletedTask;
        }
    }

    private sealed class Counted(IReadOnlyList<ObservedApiTraffic> counted) : IOperationTrafficGateway
    {
        public DateTimeOffset? AskedUntil { get; private set; }

        public ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken)
        {
            AskedUntil = pass;
            return ValueTask.FromResult(counted);
        }
    }

    private sealed class Teams : IConsumerTeamsGateway
    {
        public Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) => Task.FromResult(ServiceTeams.None);

        public Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken) => Task.FromResult(ApiSubscriptions.None);
    }
}
