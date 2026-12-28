using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.ContractAudits;

namespace Foundry.UnitTest.ApisWithoutOwner;

/// <summary>
/// Every use case that reads the detail of an API, or decides about it, refuses one no team owns in the same words before it reads
/// anything else (A4.2): the ports that hold the detail are absent, so that a read would fail. A private one stays unknown to a person it
/// is hidden from, and the reads that answer without refusing (contract of another module, SDK, notices) say nothing of it.
/// </summary>
public sealed class DetailOfAnApiWithoutOwnerTest
{
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly PartnerDecider By = new("Claire");
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly CatalogueFreshness Freshness = new(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System);

    /// <summary>A person of checkout who administers it: only the absence of an owner refuses them.</summary>
    private static readonly SignedInUser Claire = SignedInUser.ManagerOf("checkout");

    private static readonly Dictionary<string, Func<IKeptCatalogueGateway, Task>> Reads = new()
    {
        ["changes"] = kept => new ReadApiChangesUseCase(kept, null!, null!, Freshness, Claire).HandleAsync(new ReadApiChangesQuery(StockApi.Name), Token),
        ["client contract"] = kept => new ReadClientContractUseCase(kept, null!, null!, null, Claire).HandleAsync(new ReadClientContractQuery(StockApi.Name), Token),
        ["trial"] = kept => new TryExampleOnMockUseCase(kept, null!, new Uri("https://microcks.acme.internal"), null!, Claire).HandleAsync(new TryExampleOnMockQuery(StockApi.Name, StockApi.Reserve, "reservation-nominale"), Token),
        ["operation"] = kept => new ReadApiOperationUseCase(kept, null!, Freshness, null, Claire).HandleAsync(new ReadApiOperationQuery(StockApi.Name, StockApi.Reserve), Token),
        ["subscriptions"] = kept => new ReadApiSubscriptionsUseCase(kept, null!, null!, Claire).HandleAsync(new ReadApiSubscriptionsQuery(StockApi.Name, Checkout), Token),
        ["migrations"] = kept => new ReadTeamMigrationsUseCase(kept, null!, Claire).HandleAsync(new ReadTeamMigrationsQuery(StockApi.Name), Token),
        ["migration guides"] = kept => new ReadMigrationGuidesUseCase(kept, null!, Claire).HandleAsync(new ReadMigrationGuidesQuery(StockApi.Name), Token),
        ["partner mocks"] = kept => new ReadPartnerMocksUseCase(kept, null!, null!, null!, Claire).HandleAsync(new ReadPartnerMocksQuery(StockApi.Name), Token),
    };

    private static readonly Dictionary<string, Func<IKeptCatalogueGateway, Task>> Decisions = new()
    {
        ["review of the guides"] = kept => new ReviewMigrationGuidesUseCase(kept, null!, null!, Claire).HandleAsync(new ReviewMigrationGuidesQuery(StockApi.Name), Token),
        ["acceptance of a guide"] = kept => new AcceptMigrationGuideUseCase(kept, null!, null!, TimeProvider.System, Claire).HandleAsync(new AcceptMigrationGuideCommand(StockApi.Name, new MigrationGuideId("g1"), new GuideExplanation("x")), Token),
        ["rejection of a guide"] = kept => new RejectMigrationGuideUseCase(kept, null!, null!, TimeProvider.System, Claire).HandleAsync(new RejectMigrationGuideCommand(StockApi.Name, new MigrationGuideId("g1")), Token),
        ["visibility"] = kept => new ReadApiVisibilityUseCase(kept, null!, Claire).HandleAsync(new ReadApiVisibilityQuery(StockApi.Name), Token),
        ["choice of the visibility"] = kept => new ChooseApiVisibilityUseCase(kept, null!, TimeProvider.System, Claire).HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), StockApi.Name, ApiVisibility.Private, "Claire"), Token),
        ["recette"] = kept => new ReadApiRecetteUseCase(kept, null!, Claire).HandleAsync(new ReadApiRecetteQuery(StockApi.Name), Token),
        ["address of the recette"] = kept => new DecideApiRecetteUseCase(kept, null!, TimeProvider.System, Claire).HandleAsync(new DecideApiRecetteCommand(new RecetteDecisionId(Guid.NewGuid()), StockApi.Name, "https://recette.acme.internal", "Claire"), Token),
        ["calendar"] = kept => new ReadApiCalendarUseCase(kept, null!, Freshness.Threshold, TimeProvider.System, Claire).HandleAsync(new ReadApiCalendarQuery(StockApi.Name), Token),
        ["end of service"] = kept => new AnnounceServiceEndUseCase(kept, null!, TimeProvider.System, Claire).HandleAsync(new AnnounceServiceEndCommand(new AnnouncementId(Guid.NewGuid()), StockApi.Name, new ServiceEnd(new ApiVersion("1.4.0"), new DateOnly(2027, 6, 30))), Token),
        ["openings"] = kept => new ReadPartnerOpeningsUseCase(kept, null!, null!, null!, Claire).HandleAsync(new ReadPartnerOpeningsQuery(StockApi.Name), Token),
        ["opening to a partner"] = kept => new DecidePartnerOpeningUseCase(kept, null!, null!, TimeProvider.System, Claire).HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(Opening(), PartnerDecisionKind.Opening), By), Token),
        ["answer to a proposed opening"] = kept => new AnswerPartnerProposalUseCase(kept, null!, null!, TimeProvider.System, Claire).HandleAsync(new AnswerPartnerProposalCommand(new PartnerDecisionId(Guid.NewGuid()), Opening(), true, By), Token),
        ["maskable parts"] = kept => new ReadMaskablePartsUseCase(kept, null!, null!, Claire).HandleAsync(new ReadMaskablePartsQuery(StockApi.Name, new OperationKey("POST /stock/reservations")), Token),
        ["mask"] = kept => new DecidePartnerMaskUseCase(kept, null!, null!, TimeProvider.System, Claire).HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), StockApi.Name, new MaskedOperation(new OperationKey("POST /stock/reservations")), PartnerMaskKind.Masking, By), Token),
    };

    public static TheoryData<string> Refused => [.. Reads.Keys, .. Decisions.Keys];

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task The_detail_of_an_API_without_owner_and_every_decision_about_it_are_refused_before_anything_is_read(string asked)
    {
        var refused = await Assert.ThrowsAsync<ApiWithoutOwnerException>(() => Asked(asked)(Kept(ApiOwner.Common())));

        Assert.Equal((StockApi.Name, OwnerKnowledge.Known, "ApiWithoutOwner"), (refused.Api, refused.Knowledge, refused.Message));
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task A_private_API_without_owner_is_never_told_to_have_none(string asked)
    {
        var answered = await Record.ExceptionAsync(() => Asked(asked)(Kept(ApiOwner.Common(), hidden: true)));

        Assert.IsNotType<ApiWithoutOwnerException>(answered);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task An_API_of_an_unknown_owner_is_not_taken_for_one_without_owner(string asked)
    {
        var answered = await Record.ExceptionAsync(() => Asked(asked)(Kept(ApiOwner.Unknown())));

        Assert.IsNotType<ApiWithoutOwnerException>(answered);
    }

    [Fact]
    public async Task The_other_modules_read_neither_its_contract_nor_its_sdk()
    {
        var kept = Kept(ApiOwner.Common());

        var refused = await Assert.ThrowsAsync<NoContractInForceException>(() => new OwnedContracts(kept, null!, null!, null).ContractInForceAsync(StockApi.Name, [Checkout], Token));

        Assert.Equal(StockApi.Name, refused.Api);
        Assert.False(await new SeenApis(kept).SeesAsync(StockApi.Name, [Checkout], Token));
        Assert.True(await new SeenApis(Kept(ApiOwner.Of([Checkout]))).SeesAsync(StockApi.Name, [Checkout], Token));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Its_proposed_changes_are_noticed_to_no_team(bool owned, int noticed)
    {
        var notices = new Notices();

        await new NotifyConsumerTeamsUseCase(Kept(owned ? ApiOwner.Of([Checkout]) : ApiOwner.Common()), new NoKeptOperations(), new Subscribed(), notices).HandleAsync(new NotifyConsumerTeamsCommand(new PassId(Guid.NewGuid())), Token);

        Assert.Equal(noticed, notices.Kept.Count);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task A_notice_kept_before_it_lost_its_owner_is_no_longer_read(bool owned, int read)
    {
        var notices = new Notices();
        await new NotifyConsumerTeamsUseCase(Kept(ApiOwner.Of([Checkout])), new NoKeptOperations(), new Subscribed(), notices).HandleAsync(new NotifyConsumerTeamsCommand(new PassId(Guid.NewGuid())), Token);

        var answered = await Reading(notices, Kept(owned ? ApiOwner.Of([Checkout]) : ApiOwner.Common())).HandleAsync(new ReadConsumerNoticesQuery(Subscribed.Team), Token);

        Assert.Equal(read, answered.Notices.Count);
        Assert.Single((await Reading(notices, new KeptCatalogue()).HandleAsync(new ReadConsumerNoticesQuery(Subscribed.Team), Token)).Notices);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Func<IKeptCatalogueGateway, Task> Asked(string asked) => Reads.GetValueOrDefault(asked) ?? Decisions[asked];

    private static ReadConsumerNoticesUseCase Reading(Notices notices, IKeptCatalogueGateway kept) => new(new NoticesOfOwnedApis(notices, new UnownedApis(kept)), Contributor.OfTheTeam);

    private static PartnerOpening Opening() => new(StockApi.Name, new PartnerCompanyId("lumen-bank"));

    private static CatalogueOf Kept(ApiOwner owner, bool hidden = false)
    {
        var entry = StockApi.Detailed(new ServedApi(ApiIdentity.Of(StockApi.Name.Value, "1.4.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(Now)));
        var decided = VisibilityDecisions.Of([new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", Checkout), Now))]);
        return new(InternalCatalogue.Of(CatalogueEntries.Of([entry], []), new CataloguePass(Now, VersionComparisons.Of([StockApi.ProposedBreaking()]))), hidden ? PrivateApis.Of([new(StockApi.Name, decided)]) : PrivateApis.None);
    }

    private sealed class CatalogueOf(InternalCatalogue catalogue, PrivateApis hidden) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(hidden);
    }

    private sealed class Subscribed : IConsumerTeamsGateway
    {
        public static readonly TeamSpaceId Team = new("paiements");

        public Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) => Task.FromResult(ServiceTeams.None);

        public Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ApiSubscriptions.Of([new ApiSubscription(Team, new SubscriptionDeclaration(new SubscriptionTarget(StockApi.Name, null), Now))]));
    }

    private sealed class Notices : IConsumerNoticesGateway
    {
        public List<ConsumerNotice> Kept { get; } = [];

        public Task AddAsync(TeamSpaceId teamSpace, ConsumerNotice notice, CancellationToken cancellationToken)
        {
            Kept.Add(notice);
            return Task.CompletedTask;
        }

        public Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) => Task.FromResult(TeamNotices.Of(Kept));
    }
}
