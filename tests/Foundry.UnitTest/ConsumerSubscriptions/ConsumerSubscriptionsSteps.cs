// Bindings of consumer-subscriptions.feature: the subscriptions a team declares to an API or to one of its operations, at
// the use-case level (EP-003-S07, FR-303, NFR-03). The internal view of the catalogue holds acme-payments v2.4.1, owned by
// payments-team, and the comparison a pass keeps once a pull request proposes a new version; the traffic the last pass kept
// for v2.4.1 names the services seen calling each operation. Each team space is a folder of a temporary directory: its
// .foundry/services.yaml and .foundry/subscriptions.yaml are read and written by the real adapters of Team context, the
// subscription declared through DeclareSubscriptionUseCase at the moment of a fake clock; the notices are kept by the real
// file store in a temporary decisions directory. The pass runs NotifyConsumerTeamsUseCase; Karim reads the « Changements »
// page (ReadApiChangesUseCase beside ReadApiSubscriptionsUseCase) and the notices of a team space
// (ReadConsumerNoticesUseCase), asserted on their read models. The dates are read in UTC.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

namespace Foundry.UnitTest.ConsumerSubscriptions;

[Binding]
[Scope(Tag = "consumer-subscriptions")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ConsumerSubscriptionsSteps(UserRefusal refusal) : IDisposable
{
    private const string Api = "acme-payments";
    private const string Owner = "payments-team";

    // The team space of « l'équipe fidélité ».
    private const string Loyalty = "fidelite";

    // « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, à laquelle checkout-team est abonnée, est touchée · 2026-12-10 09:30 ».
    private const string SubscribedNotice = @"(\S+) v(\S+) → v(\S+) proposée : (\S+), à laquelle (\S+) est abonnée, est touchée · (\d{4}-\d{2}-\d{2} \d{2}:\d{2})";

    // « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par loyalty-service, est touchée · 2026-12-10 09:30 ».
    private const string CalledNotice = @"(\S+) v(\S+) → v(\S+) proposée : (\S+), appelée par (\S+), est touchée · (\d{4}-\d{2}-\d{2} \d{2}:\d{2})";

    private static readonly Dictionary<string, string> Keys = new(StringComparer.Ordinal)
    {
        ["refunds.create"] = "POST /refunds",
        ["payments.capture"] = "POST /payments/{id}/capture",
    };

    private static readonly DateTimeOffset Opened = new(2026, 12, 10, 9, 30, 0, TimeSpan.Zero);

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-consumer-subscriptions-teams-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-consumer-subscriptions-decisions-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero));
    private readonly KeptCatalogue catalogue = new();
    private readonly KeptOperations operations = new();
    private readonly List<ChangedOperation> changes = [];
    private readonly List<OperationTraffic> traffic = [];
    private string inForce = "2.4.1";
    private string operation = string.Empty;
    private ConsumerNoticeViewModel? opened;

    public void Dispose()
    {
        teamSpaces.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    [Given(@"^acme-payments v(\S+) en vigueur, propriété de payments-team$")]
    public void TheVersionInForce(string version) => inForce = version;

    [Given(@"^l'équipe fidélité déclare (\S+) dans le dossier \.foundry de son espace, et (\S+) y déclare (\S+)$")]
    public void TheTeamsDeclareTheirServices(string loyaltyService, string team, string service)
    {
        DeclareService(Loyalty, loyaltyService);
        DeclareService(team, service);
    }

    [Given(@"^le service checkout de (\S+) absent du trafic de recette d'acme-payments, et (\S+) de l'équipe fidélité vu dans ce trafic sur (\S+)$")]
    public void OnlyTheLoyaltyServiceIsSeen(string team, string service, string called)
    {
        traffic.Add(Called(called, service));
        Assert.DoesNotContain(traffic.SelectMany(counted => counted.Consumers), seen => File.ReadAllText(ServicesFile(team)).Contains(seen.Service, StringComparison.Ordinal));
    }

    [Given(@"^acme-payments 3\.0\.0 proposée, qui touche (\S+)$")]
    public async Task TheProposedVersionTouches(string touched)
    {
        changes.Add(Breaking(touched, ["body", "reason"]));
        await ProposedAsync("3.0.0", Opened);
    }

    [When(@"^Karim, membre de (\S+), déclare pour (\S+) un abonnement à (\S+)$")]
    public async Task KarimDeclaresForAnotherTeam(string member, string team, string subscribed) =>
        refusal.Refused = await Record.ExceptionAsync(() => new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(member))
            .HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(Api, subscribed)!), TestContext.Current.CancellationToken));

    [When(@"^Karim, membre de (\S+), retire l'abonnement de (\S+) à (\S+)$")]
    public async Task KarimWithdrawsForAnotherTeam(string member, string team, string subscribed) =>
        refusal.Refused = await Record.ExceptionAsync(() => new WithdrawSubscriptionUseCase(Subscriptions(), SignedInUser.MemberOf(member))
            .HandleAsync(new WithdrawSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(Api, subscribed)!), TestContext.Current.CancellationToken));

    [Given(@"^(\S+) abonnée à (\S+), que le catalogue n'a plus$")]
    public Task SubscribedToAGoneApi(string team, string api) => new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(team))
        .HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(api, null)!), TestContext.Current.CancellationToken);

    [When(@"^Karim, membre de (\S+), veut retirer un abonnement à (\S+)$")]
    public Task KarimWantsToWithdraw(string team, string api) => KarimWantsToWithdrawFor(team, team, api);

    [When(@"^Karim, membre de (\S+), veut retirer pour (\S+) un abonnement à (\S+)$")]
    public async Task KarimWantsToWithdrawFor(string member, string team, string api) =>
        refusal.Refused = await Record.ExceptionAsync(() => new CheckApiFollowedUseCase(catalogue, Teams(), SignedInUser.MemberOf(member))
            .HandleAsync(new CheckApiFollowedQuery(new ApiName(api), new TeamSpaceId(team)), TestContext.Current.CancellationToken));

    [Then(@"^rien ne l'en empêche$")]
    public void NothingStopsThem() => Assert.Null(refusal.Refused);

    [Then(@"^il est refusé car aucune API de ce nom n'est au catalogue$")]
    public void RefusedAsUnknown() => Assert.IsType<ApiNotInCatalogueException>(refusal.Refused);

    [When(@"^Karim, membre de (\S+), lit les abonnements de (\S+) à (\S+)$")]
    public async Task KarimReadsTheSubscriptionsOfAnotherTeam(string member, string team, string api) =>
        refusal.Refused = await Record.ExceptionAsync(() => new ReadApiSubscriptionsUseCase(catalogue, operations, Teams(), SignedInUser.MemberOf(member))
            .HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(api), new TeamSpaceId(team)), TestContext.Current.CancellationToken));

    [When(@"^Karim, membre de (\S+), déclare pour son équipe un abonnement à (\S+) le (\d{4}-\d{2}-\d{2})$")]
    public async Task KarimDeclaresASubscription(string team, string subscribed, string day)
    {
        operation = subscribed;
        await DeclareAsync(team, subscribed, day);
    }

    [Then(@"^sur la page « Changements » d'acme-payments, la ligne de (\S+) montre « (\S+) · déclarée le (\d{4}-\d{2}-\d{2}) »$")]
    [Then(@"^la ligne de (\S+) sur la page « Changements » montre « (\S+) · déclarée le (\d{4}-\d{2}-\d{2}) »$")]
    public async Task TheRowShowsTheDeclaredTeam(string row, string team, string day)
    {
        var declared = Assert.Single((await SubscribersAsync(row)).Declared);
        Assert.Equal((team, day), (declared.Team, Day(declared.DeclaredAt)));
    }

    [Then(@"^à côté de « (\S+) · vu dans le trafic »$")]
    public async Task BesideTheServiceSeen(string service)
    {
        Assert.Equal([service], Row(await PageAsync(), operation).Consumers);
        Assert.Empty((await SubscribersAsync(operation)).Subscribed);
    }

    [Given(@"^checkout-team abonnée par déclaration à (\S+) et l'équipe fidélité vue dans le trafic sur la même opération$")]
    public async Task CheckoutTeamSubscribedBesideTheLoyaltyTeamSeen(string subscribed)
    {
        await DeclareAsync("checkout-team", subscribed, "2026-12-09");
        traffic.Add(Called(subscribed, File.ReadAllLines(ServicesFile(Loyalty))[1].TrimStart(' ', '-')));
    }

    [When(@"^payments-team ouvre le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) la PR qui propose la v3\.0\.0, qui rend « (\S+) » obligatoire dans (\S+)$")]
    public async Task PaymentsTeamOpensThePullRequest(string day, string time, string field, string touched)
    {
        changes.Add(Breaking(touched, ["body", field]));
        await ProposedAsync("3.0.0", At(day + " " + time));
    }

    [Then(@"^avant la fusion de cette PR, l'espace de (\S+) montre l'avis « " + SubscribedNotice + " »$")]
    public async Task TheTeamSpaceShowsTheSubscribedNotice(string team, string api, string current, string proposed, string touched, string subscriber, string at)
    {
        opened = Assert.Single((await NoticesAsync(team)).Notices);
        AssertHeading(opened, api, (current, proposed), at);
        var noticed = Assert.Single(opened.Operations);
        Assert.Equal((touched, subscriber), (noticed.Operation, noticed.SubscribedTeam));
        Assert.Empty(noticed.Services);
        Assert.Equal(VersionComparisonViewModel.Proposed, Assert.Single((await PageAsync()).Comparisons).State);
    }

    [Then(@"^l'avis renvoie à la page « Changements » d'acme-payments$")]
    public async Task TheNoticeLinksToTheChangesPage()
    {
        Assert.Equal(Api, opened!.Api);
        var comparison = Assert.Single((await PageAsync()).Comparisons);
        Assert.Equal((opened.CurrentVersion, opened.ProposedVersion), (comparison.CurrentVersion, comparison.ProposedVersion));
    }

    [Then(@"^l'espace de l'équipe fidélité montre son avis « " + CalledNotice + " »$")]
    public async Task TheLoyaltyTeamShowsItsNotice(string api, string current, string proposed, string touched, string service, string at)
    {
        var notice = Assert.Single((await NoticesAsync(Loyalty)).Notices);
        AssertHeading(notice, api, (current, proposed), at);
        var noticed = Assert.Single(notice.Operations);
        Assert.Equal((touched, null), (noticed.Operation, noticed.SubscribedTeam));
        Assert.Equal([service], noticed.Services);
    }

    [Given(@"^checkout-team abonnée par déclaration au seul (\S+)$")]
    public async Task CheckoutTeamSubscribedToOneOperation(string subscribed) => await DeclareAsync("checkout-team", subscribed, "2026-12-10");

    [When(@"^une version (\S+) qui ne change que (\S+) est proposée$")]
    public async Task AVersionChangingAnotherOperationIsProposed(string version, string changed)
    {
        changes.Add(Breaking(changed, ["body", "amount"]));
        await ProposedAsync(version, Opened);
    }

    [Then(@"^(\S+) ne reçoit aucun avis$")]
    public async Task TheTeamReceivesNoNotice(string team)
    {
        var comparison = Assert.Single((await PageAsync()).Comparisons);
        Assert.Equal(VersionComparisonViewModel.Proposed, comparison.State);
        Assert.Empty((await NoticesAsync(team)).Notices);
    }

    [Given(@"^l'équipe (\S+) abonnée à toute l'API acme-payments par un de ses développeurs depuis le (\d{4}-\d{2}-\d{2})$")]
    public async Task ATeamSubscribedToTheWholeApi(string team, string day) => await DeclareAsync(team, null, day);

    [When(@"^la v3\.0\.0 qui touche (\S+) est proposée$")]
    public async Task TheVersionTouchingIsProposed(string touched)
    {
        changes.Add(Breaking(touched, ["body", "reason"]));
        await ProposedAsync("3.0.0", Opened);
    }

    [Then(@"^l'équipe (\S+) reçoit l'avis avant la fusion$")]
    public async Task TheTeamReceivesTheNotice(string team)
    {
        var notice = Assert.Single((await NoticesAsync(team)).Notices);
        Assert.Equal((Api, inForce, "3.0.0"), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        var noticed = Assert.Single(notice.Operations);
        Assert.Equal(("refunds.create", team), (noticed.Operation, noticed.SubscribedTeam));
        Assert.Equal(VersionComparisonViewModel.Proposed, Assert.Single((await PageAsync()).Comparisons).State);
    }

    /// <summary>A member of this team declares, on this day at 08:00, its subscription to this operation, or to the whole API.</summary>
    private async Task DeclareAsync(string team, string? subscribed, string day)
    {
        clock.SetUtcNow(At(day + " 08:00"));
        await new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(team)).HandleAsync(
            new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(Api, subscribed)!), TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The pull request that proposes this version opened at this moment: the internal view a pass of the catalogue keeps then,
    /// its comparison with the changes of the steps, the traffic kept for the version in force, then the step of the notices.
    /// </summary>
    private async Task ProposedAsync(string proposed, DateTimeOffset at)
    {
        var repository = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion(inForce), new ApiVersion(proposed)),
                    new ComparisonPrint(new OperationsPrint("print-" + inForce), new OperationsPrint("print-" + proposed))),
                new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of(changes))));
        var entry = new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, inForce), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId(Owner)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero))));
        await catalogue.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of([entry], []), new CataloguePass(at, VersionComparisons.Of([comparison]))),
            TestContext.Current.CancellationToken);
        operations.Keep(ApiIdentity.Of(Api, inForce), new OperationsTraffic(at, [.. traffic]));
        await new NotifyConsumerTeamsUseCase(catalogue, operations, Teams(), Notices())
            .HandleAsync(new NotifyConsumerTeamsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private Task<ApiChangesViewModel> PageAsync() =>
        new ReadApiChangesUseCase(catalogue, operations, new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName(Api)), TestContext.Current.CancellationToken);

    /// <summary>The consumers by declaration of the row of this operation, as Karim, of checkout-team, reads the page.</summary>
    private async Task<OperationSubscribersViewModel> SubscribersAsync(string row)
    {
        var subscriptions = await new ReadApiSubscriptionsUseCase(catalogue, operations, Teams(), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(Api), new TeamSpaceId("checkout-team")), TestContext.Current.CancellationToken);
        return Assert.Single(subscriptions.Operations, operation => operation.Key == Keys[row]);
    }

    private Task<ConsumerNoticesViewModel> NoticesAsync(string team) =>
        new ReadConsumerNoticesUseCase(Notices(), Contributor.OfTheTeam).HandleAsync(new ReadConsumerNoticesQuery(new TeamSpaceId(team)), TestContext.Current.CancellationToken);

    private TeamContextConsumerTeams Teams() =>
        new(new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)), new TeamSpaceSubscriptions(Subscriptions()));

    private FileSystemTeamSubscriptions Subscriptions() => new(teamSpaces.FullName);

    private FileConsumerNotices Notices() => new(decisions.FullName);

    private void DeclareService(string team, string service)
    {
        var file = ServicesFile(team);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"services:\n  - {service}\n");
    }

    private string ServicesFile(string team) => Path.Combine(teamSpaces.FullName, team, ".foundry", "services.yaml");

    private static DateTimeOffset At(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A breaking change of this operation, as <c>diff.classifier v1</c> gives it: this field made required.</summary>
    private static ChangedOperation Breaking(string touched, string[] location) => new(
        new OperationName(new OperationKey(Keys[touched]), new OperationId(touched)),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), [.. location]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))]));

    /// <summary>The traffic of this operation the last pass kept: one call of this service.</summary>
    private static OperationTraffic Called(string called, string service) =>
        new(Keys[called], 1, []) { Consumers = ConsumerTraffic.Of([new ObservedCallerTraffic(service, 1)]) };

    /// <summary>The row of this operation in the one comparison of the page.</summary>
    private static OperationChangesViewModel Row(ApiChangesViewModel changes, string row) =>
        Assert.Single(Assert.Single(changes.Comparisons).Operations, shown => shown.Operation == row);

    /// <summary>The notice holds this API, these versions and this date (UTC, to the minute).</summary>
    private static void AssertHeading(ConsumerNoticeViewModel notice, string api, (string Current, string Proposed) versions, string at)
    {
        Assert.Equal((api, versions.Current, versions.Proposed), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        Assert.Equal(At(at), notice.NoticedAt);
    }

    /// <summary>The internal view of the catalogue, kept in memory.</summary>
    private sealed class KeptCatalogue : ICatalogueStoreGateway
    {
        private InternalCatalogue? kept;

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            kept = catalogue;
            return Task.CompletedTask;
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);
    }

    /// <summary>The traffic the last pass kept beside the operations of each API, in memory; no description and no request kept.</summary>
    private sealed class KeptOperations : IKeptApiOperationsGateway
    {
        private readonly Dictionary<ApiIdentity, OperationsTraffic> kept = [];

        public void Keep(ApiIdentity api, OperationsTraffic traffic) => kept[api] = traffic;

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<CatalogueOperationDescription?>(null);

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(api));

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
