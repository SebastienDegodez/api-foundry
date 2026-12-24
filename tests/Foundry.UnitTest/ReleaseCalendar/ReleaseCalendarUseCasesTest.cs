using Foundry.UnitTest.Authorization;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.ReleaseCalendar;

/// <summary>
/// The use cases of the calendar (FR-305) on what the criteria leave to the issue (Q2, Q4) and on the input: a version that
/// is not the old version of the most recent comparison, an API of no owner team, a date in the past, a date already
/// passed, the date in force again; the panel of an API without comparison, and of a caller of the owner team.
/// </summary>
public sealed class ReleaseCalendarUseCasesTest : IDisposable
{
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly DateTimeOffset Pass = new(2027, 1, 10, 9, 20, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-calendar-").FullName;
    private readonly Clock clock = new() { Now = new DateTimeOffset(2027, 3, 2, 9, 0, 0, TimeSpan.Zero) };

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task A_version_that_is_not_the_old_version_of_the_most_recent_comparison_is_refused()
    {
        var refused = await Assert.ThrowsAsync<ServiceEndVersionUnknownException>(() => Announce("3.0.0", "2027-06-30"));

        Assert.Equal((AcmePayments, new ApiVersion("3.0.0")), (refused.Api, refused.Version));
        await Assert.ThrowsAsync<ServiceEndVersionUnknownException>(() => Announce("2.4.1", "2027-06-30", Catalogue(ApiOwner.Of([PaymentsTeam]), withComparison: false)));
    }

    [Fact]
    public async Task A_common_API_has_no_owner_team_to_announce_its_calendar()
    {
        var refused = await Assert.ThrowsAsync<ServiceEndReservedToOwnerTeamException>(() => Announce("2.4.1", "2027-06-30", Catalogue(ApiOwner.Common())));

        Assert.Equal(AcmePayments, refused.Api);
    }

    [Fact]
    public async Task A_contributor_of_the_owner_team_of_a_private_API_is_told_the_right_they_miss_and_another_team_that_it_does_not_exist()
    {
        var hidden = VisibilityDecisions.Of([new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", PaymentsTeam), Pass))]);
        var catalogue = new Kept(Catalogue(ApiOwner.Of([PaymentsTeam])), PrivateApis.Of([new(AcmePayments, hidden)]));

        var member = await Assert.ThrowsAsync<ApiManagementMissingException>(() => Announce("2.4.1", "2027-06-30", catalogue, SignedInUser.MemberOf(PaymentsTeam.Value)));

        Assert.Equal(PaymentsTeam.Value, member.TeamSpace);
        await Assert.ThrowsAsync<ServiceEndVersionUnknownException>(() => Announce("2.4.1", "2027-06-30", catalogue, SignedInUser.ManagerOf("checkout-team")));
    }

    [Fact]
    public async Task A_date_before_the_day_it_is_announced_is_refused_and_nothing_is_recorded()
    {
        var refused = await Assert.ThrowsAsync<ServiceEndInThePastException>(() => Announce("2.4.1", "2027-03-01"));

        Assert.Equal((new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 2)), (refused.Until, refused.Today));
        Assert.Empty(await Journal().ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_date_already_passed_is_not_moved_any_more()
    {
        await Announce("2.4.1", "2027-03-02");
        clock.Now = clock.Now.AddDays(1);

        var refused = await Assert.ThrowsAsync<ServiceEndPassedException>(() => Announce("2.4.1", "2027-09-30"));

        Assert.Equal((new ApiVersion("2.4.1"), new DateOnly(2027, 3, 2)), (refused.Version, refused.Until));
    }

    [Fact]
    public async Task The_date_in_force_announced_again_records_nothing_and_a_moved_one_keeps_the_date_it_replaces()
    {
        await Announce("2.4.1", "2027-06-30");
        await Announce("2.4.1", "2027-06-30");
        await Announce("2.4.1", "2027-07-31");

        var recorded = (await Journal().ReadAsync(AcmePayments, TestContext.Current.CancellationToken)).ToList();
        Assert.Equal([null, new DateOnly(2027, 6, 30)], recorded.Select(announcement => announcement.Change.Previous));
        Assert.All(recorded, announcement => Assert.Equal(new AnnouncementTrace(PaymentsTeam, clock.Now), announcement.Trace));
    }

    [Fact]
    public async Task The_panel_of_the_owner_team_names_it_and_an_API_without_comparison_shows_no_version_dated_by_the_last_pass()
    {
        var owner = await Read(Catalogue(ApiOwner.Of([PaymentsTeam])), PaymentsTeam);
        var without = await Read(Catalogue(ApiOwner.Of([PaymentsTeam]), withComparison: false), new TeamSpaceId("checkout-team"));

        Assert.Equal(("payments-team", "3.0.0", "2.4.1"), (owner.Team, owner.NewVersion?.Version, owner.OldVersion?.Version));
        Assert.Equal((null, null, null, Pass, true), (without.Team, without.NewVersion, without.OldVersion, without.VerifiedAt, without.Stale));
    }

    [Fact]
    public async Task An_API_of_two_teams_is_managed_for_the_one_whose_space_the_person_administers()
    {
        var person = new SignedInUser([new TeamSpaceId("checkout-team"), PaymentsTeam], administrator: false) { ManagedOnly = PaymentsTeam };

        var panel = await Read(Catalogue(ApiOwner.Of([new TeamSpaceId("checkout-team"), PaymentsTeam])), person);

        Assert.Equal(("payments-team", null), (panel.Team, panel.MissingRightIn));
    }

    [Fact]
    public async Task The_panel_offers_a_reader_of_the_owner_team_no_date_to_change()
    {
        var reader = await new ReadApiCalendarUseCase(new Kept(Catalogue(ApiOwner.Of([PaymentsTeam]))), Journal(), new StalenessThreshold(TimeSpan.FromDays(7)), clock,
            SignedInUser.ReaderOf(PaymentsTeam.Value)).HandleAsync(new ReadApiCalendarQuery(AcmePayments), TestContext.Current.CancellationToken);

        Assert.Equal((null, "2.4.1"), (reader.Team, reader.OldVersion?.Version));
    }

    private Task Announce(string version, string until, InternalCatalogue? catalogue = null) =>
        Announce(version, until, new Kept(catalogue ?? Catalogue(ApiOwner.Of([PaymentsTeam]))), SignedInUser.ManagerOf(PaymentsTeam.Value));

    private Task Announce(string version, string until, Kept catalogue, SignedInUser person) =>
        new AnnounceServiceEndUseCase(catalogue, Journal(), clock, person).HandleAsync(
            new AnnounceServiceEndCommand(new AnnouncementId(Guid.NewGuid()), AcmePayments,
                new ServiceEnd(new ApiVersion(version), DateOnly.Parse(until, System.Globalization.CultureInfo.InvariantCulture))),
            TestContext.Current.CancellationToken);

    private Task<ApiCalendarViewModel> Read(InternalCatalogue catalogue, TeamSpaceId team) => Read(catalogue, SignedInUser.ManagerOf(team.Value));

    private Task<ApiCalendarViewModel> Read(InternalCatalogue catalogue, SignedInUser person) =>
        new ReadApiCalendarUseCase(new Kept(catalogue), Journal(), new StalenessThreshold(TimeSpan.FromDays(7)), clock, person)
            .HandleAsync(new ReadApiCalendarQuery(AcmePayments), TestContext.Current.CancellationToken);

    private FileServiceEndJournal Journal() => new(folder);

    private static InternalCatalogue Catalogue(ApiOwner owner, bool withComparison = true) => InternalCatalogue.Of(
        CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.1"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)))], []),
        new CataloguePass(Pass, withComparison ? VersionComparisons.Of([ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0")]) : VersionComparisons.None));

    private sealed class Kept(InternalCatalogue catalogue, PrivateApis? hidden = null) : IKeptCatalogueGateway
    {
        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(hidden ?? PrivateApis.None);

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
