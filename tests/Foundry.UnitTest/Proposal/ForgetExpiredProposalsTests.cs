using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Proposal;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// Each team space forgets the proposals first submitted before its own retention (EP-008-S06 AC-03, PRD §11 Données,
/// H3): the proposals kept in memory, a clock the test moves, the retention of each team space read as the traffic's.
/// </summary>
public sealed class ForgetExpiredProposalsTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-05T09:00:00Z", CultureInfo.InvariantCulture);
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly TeamSpaceId Lonely = new("lonely-team");

    private readonly MovingClock clock = new(Now);
    private readonly InMemoryProposalStore store;
    private readonly TeamRetentions retentions = new();
    private readonly List<string> logged = [];

    public ForgetExpiredProposalsTests() => store = new InMemoryProposalStore(clock);

    [Fact]
    public async Task AProposalOlderThanTheRetentionIsForgottenAndARecentOneIsKept()
    {
        SubmitAt("old", Payments, Now.AddDays(-8));
        SubmitAt("recent", Payments, Now.AddDays(-6));

        await Forget();

        Assert.Null(store.Find(new ProposalId("old"), Payments));
        Assert.NotNull(store.Find(new ProposalId("recent"), Payments));
    }

    [Fact]
    public async Task AProposalSubmittedExactlyAtTheCutoffIsKeptAndOneASecondBeforeIsForgotten()
    {
        SubmitAt("at-cutoff", Payments, Now.AddDays(-7));
        SubmitAt("just-before", Payments, Now.AddDays(-7).AddSeconds(-1));

        await Forget();

        Assert.NotNull(store.Find(new ProposalId("at-cutoff"), Payments));
        Assert.Null(store.Find(new ProposalId("just-before"), Payments));
    }

    [Fact]
    public async Task EachTeamSpaceForgetsWhatIsOlderThanItsOwnRetention()
    {
        retentions.Set(Payments, 7);
        retentions.Set(Claims, 2);
        SubmitAt("p-3-days", Payments, Now.AddDays(-3));
        SubmitAt("c-3-days", Claims, Now.AddDays(-3));
        SubmitAt("p-8-days", Payments, Now.AddDays(-8));

        await Forget();

        Assert.NotNull(store.Find(new ProposalId("p-3-days"), Payments));
        Assert.Null(store.Find(new ProposalId("c-3-days"), Claims));
        Assert.Null(store.Find(new ProposalId("p-8-days"), Payments));
    }

    [Fact]
    public async Task ATeamSpaceWithoutSettingsKeepsItsProposalsSevenDays()
    {
        SubmitAt("six-days", Lonely, Now.AddDays(-6));
        SubmitAt("eight-days", Lonely, Now.AddDays(-8));

        await Forget();

        Assert.Equal([new ProposalId("six-days")], IdsOf(Lonely));
    }

    [Fact]
    public async Task ASavedAgainProposalKeepsItsFirstSubmissionSoItsRetentionDoesNotRestart()
    {
        SubmitAt("old", Payments, Now.AddDays(-8));
        clock.Set(Now);
        store.Save(store.Find(new ProposalId("old"), Payments)!);

        await Forget();

        Assert.Null(store.Find(new ProposalId("old"), Payments));
    }

    [Fact]
    public async Task ATeamSpaceWhoseRetentionCannotBeReadDoesNotKeepTheOthersFromForgetting()
    {
        retentions.Unreadable(Claims);
        SubmitAt("c-old", Claims, Now.AddDays(-30));
        SubmitAt("p-old", Payments, Now.AddDays(-30));

        await Forget();

        Assert.NotNull(store.Find(new ProposalId("c-old"), Claims));
        Assert.Null(store.Find(new ProposalId("p-old"), Payments));
        Assert.Equal(["claims-team: unreadable .foundry/config.yaml"], logged);
    }

    [Fact]
    public async Task AFailureIsLoggedOnOneLineWhateverItsMessageHolds()
    {
        retentions.Unreadable(Claims, "line one\nforged line");
        SubmitAt("c-old", Claims, Now.AddDays(-30));

        await Forget();

        Assert.Equal(["claims-team: line one\\u000aforged line"], logged);
    }

    [Fact]
    public async Task NothingIsForgottenWhenNoTeamSpaceHoldsProposals()
    {
        await Forget();

        Assert.Empty(store.TeamSpaces());
        Assert.Empty(logged);
    }

    [Fact]
    public async Task ATeamSpaceWhoseProposalsAreAllForgottenHoldsNoneAnyMore()
    {
        SubmitAt("old", Payments, Now.AddDays(-9));

        await Forget();

        Assert.Empty(store.TeamSpaces());
    }

    private async Task Forget()
    {
        clock.Set(Now);
        await new ForgetExpiredProposalsUseCase(retentions, store, clock, new CollectedLog(logged))
            .HandleAsync(new ForgetExpiredProposalsCommand(), TestContext.Current.CancellationToken);
    }

    private void SubmitAt(string id, TeamSpaceId teamSpace, DateTimeOffset submittedAt)
    {
        clock.Set(submittedAt);
        store.Save(Submitted(id, teamSpace));
    }

    private List<ProposalId> IdsOf(TeamSpaceId teamSpace) =>
        [.. store.AllIn(teamSpace).Select(proposal => IdentityOf(proposal))];

    private static ProposalId IdentityOf(Aggregate proposal)
    {
        var recording = new IdentityRecording();
        proposal.RecordTo(recording);
        return recording.Id!;
    }

    private static Aggregate Submitted(string id, TeamSpaceId teamSpace) =>
        Aggregate.Submit(
            new ProposalId(id),
            teamSpace,
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
                new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))],
            [],
            []);

    private sealed class MovingClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset time) => current = time;

        public override DateTimeOffset GetUtcNow() => current;
    }

    private sealed class TeamRetentions : ITeamTrafficSettingsGateway
    {
        public ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(SettingsOf(teamSpaceId));

        public ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReceptionOf(teamSpaceId));

        private readonly Dictionary<TeamSpaceId, int> days = [];
        private readonly Dictionary<TeamSpaceId, string> unreadable = [];

        public void Set(TeamSpaceId teamSpace, int retentionDays) => days[teamSpace] = retentionDays;

        public void Unreadable(TeamSpaceId teamSpace, string message = "unreadable .foundry/config.yaml") =>
            unreadable[teamSpace] = message;

        public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId)
        {
            if (unreadable.TryGetValue(teamSpaceId, out var message))
            {
                throw new InvalidOperationException(message);
            }

            return days.TryGetValue(teamSpaceId, out var kept)
                ? new TrafficSettings(BodyAttributes.Standard(), RetentionPeriod.OfDays(kept))
                : TrafficSettings.Standard();
        }

        public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;
    }

    private sealed class CollectedLog(List<string> lines) : IProposalRetentionLog
    {
        public void NotForgotten(string teamSpaceId, string failure) => lines.Add(teamSpaceId + ": " + failure);
    }

    private sealed class IdentityRecording : IProposalRecording
    {
        public ProposalId? Id { get; private set; }

        public void Identity(ProposalId id, TeamSpaceId teamSpaceId) => Id = id;

        public void Delivery(ProposedDelivery proposed)
        {
        }

        public void Edited(PullRequestText text)
        {
        }

        public void Approved(DeliveryContent content)
        {
        }

        public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision)
        {
        }

        public void Notes(IReadOnlyList<ProposalNote> notes)
        {
        }

        public void Notices(IReadOnlyList<Notice> notices)
        {
        }
    }
}
