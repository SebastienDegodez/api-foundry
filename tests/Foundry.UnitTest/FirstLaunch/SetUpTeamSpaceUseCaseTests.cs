using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>
/// The first launch beyond its scenarios (E5.6, §11 Isolation, §11 Audit): a space configured in its repository is
/// refused, a Microcks link is recorded with the setup, each run is journaled, and only a repository an administrator bound to the team
/// space is counted or chosen; any other is refused as unknown, whatever the state of the first launch.
/// </summary>
public sealed class SetUpTeamSpaceUseCaseTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");
    private static readonly SetupAuthor Nadia = new("nadia");
    private static readonly PaymentsOwner PaymentsBinding = new();

    [Fact]
    public async Task ASpaceConfiguredInItsRepositoryIsRefusedAndNothingIsRecorded()
    {
        var setups = new Setups(SetupState.ConfiguredInRepository);
        var journal = new Journal();
        var useCase = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal, Contributor.OfTheTeam);

        await Assert.ThrowsAsync<TeamSpaceConfiguredInRepositoryException>(
            () => useCase.SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null)), TestContext.Current.CancellationToken));
        Assert.Empty(setups.Recorded);
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public async Task ASpaceSetUpByAFirstLaunchRunsItAgainAndRecordsItsMicrocksLink()
    {
        var setups = new Setups(SetupState.SetUp);
        var journal = new Journal();
        var link = MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader");

        await new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal, SignedInUser.ManagerOf(Payments.Value))
            .SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, link)), TestContext.Current.CancellationToken);

        Assert.Equal([Setup(OrderApi, link)], setups.Recorded);
        Assert.Equal(["payments-team nadia payments/order-api"], journal.Entries);
    }

    [Fact]
    public async Task AStopAfterTheRunIsJournaledStillRecordsTheSetup()
    {
        using var stop = new CancellationTokenSource();
        var setups = new TokenCheckingSetups();
        var journal = new StoppingJournal(stop);

        await new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal, Contributor.OfTheTeam)
            .SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null)), stop.Token);

        Assert.True(stop.IsCancellationRequested);
        Assert.Equal([Setup(OrderApi, null)], setups.Recorded);
    }

    [Fact]
    public async Task AStopBeforeTheRunIsJournaledWritesNothing()
    {
        using var stop = new CancellationTokenSource();
        await stop.CancelAsync();
        var setups = new Setups(SetupState.FirstLaunch);
        var journal = new Journal();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal, Contributor.OfTheTeam)
                .SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null)), stop.Token));

        Assert.Empty(setups.Recorded);
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public async Task ARepositoryOutsideTheBindingIsRefusedAtTheFirstLaunchAndNothingIsRecordedNorJournaled()
    {
        var setups = new Setups(SetupState.FirstLaunch);
        var journal = new Journal();
        var useCase = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal, Contributor.OfTheTeam);

        var refusal = await Assert.ThrowsAsync<RepositoryNotReachedException>(
            () => useCase.SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(ClaimsApi, null)), TestContext.Current.CancellationToken));

        Assert.Equal(ClaimsApi, refusal.Repository);
        Assert.Empty(setups.Recorded);
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public async Task ATeamSpaceBoundToNothingChoosesNoRepository()
    {
        var useCase = new SetUpTeamSpaceUseCase(new Setups(SetupState.FirstLaunch), new BoundToNothing(), new Journal(), Contributor.OfTheTeam);

        await Assert.ThrowsAsync<RepositoryNotReachedException>(
            () => useCase.SetUpAsync(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null)), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ARepositoryOutsideTheBindingIsRefusedAsUnknownEvenAtTheFirstLaunch()
    {
        var files = new AskedFiles(new BranchFiles(["openapi.yaml"], false));
        var finder = new FindRepositoryContractsUseCase(files, PaymentsBinding, Contributor.OfTheTeam);

        var refusal = await Assert.ThrowsAsync<RepositoryNotReachedException>(async () => await finder.FindAsync(Find(ClaimsApi), TestContext.Current.CancellationToken));

        Assert.Equal(ClaimsApi, refusal.Repository);
        Assert.Empty(files.Asked);
    }

    private static FindRepositoryContractsQuery Find(RepositoryName repository) =>
        new(Payments, new RepositoryBranch(repository, new BranchName("main")), new ContractFilePattern("**/openapi.yaml"));

    private static TeamSetup Setup(RepositoryName repository, MicrocksLink? microcks) =>
        new(new ContractSource(repository, new ContractFilePattern("**/openapi.yaml")), new DeliveryPlan(DeliveryChannel.PullRequests, microcks));

    private sealed class PaymentsOwner : ITeamBindings
    {
        public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Payments == teamSpaceId
                ? new BoundRepositories([new RepositoryScope(Forge.GitHub, "payments/*")])
                : BoundRepositories.None());
    }

    private sealed class BoundToNothing : ITeamBindings
    {
        public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(BoundRepositories.None());
    }

    private sealed class AskedFiles(BranchFiles? answer) : IBranchFiles
    {
        public ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult<BranchFiles?>(FilesOn(branch));

        public List<RepositoryBranch> Asked { get; } = [];

        public BranchFiles? FilesOn(RepositoryBranch branch)
        {
            Asked.Add(branch);
            return answer;
        }
    }

    private sealed class Journal : ISetupJournalGateway
    {
        public List<string> Entries { get; } = [];

        public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) =>
            Entries.Add($"{teamSpaceId.Value} {author.Name} {setup.Contracts.Repository.Value}");

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, author, setup);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>A journal whose entry is the first write: the stop comes just after it.</summary>
    private sealed class StoppingJournal(CancellationTokenSource stop) : ISetupJournalGateway
    {
        public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken) =>
            await stop.CancelAsync();
    }

    /// <summary>A team folder that refuses a write its token has already cancelled, as a store does.</summary>
    private sealed class TokenCheckingSetups() : Setups(SetupState.FirstLaunch)
    {
        public override ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return base.RecordAsync(teamSpaceId, setup, cancellationToken);
        }
    }

    private sealed class UnwritableJournal : ISetupJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("journal unwritable");
    }

    private class Setups(SetupState state) : ITeamSetupsGateway
    {
        public List<TeamSetup> Recorded { get; } = [];

        public SetupState State(TeamSpaceId teamSpaceId) => state;

        public TeamSetup? Setup(TeamSpaceId teamSpaceId) => Recorded.LastOrDefault();

        public virtual void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => Recorded.Add(setup);

        public ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(State(teamSpaceId));

        public ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Setup(teamSpaceId));

        public virtual ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, setup);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Team folders that check the journal already holds the run when the setup is written.</summary>
    private sealed class JournaledFirstSetups(Journal journal) : Setups(SetupState.FirstLaunch)
    {
        public override void Record(TeamSpaceId teamSpaceId, TeamSetup setup)
        {
            Assert.Single(journal.Entries);
            base.Record(teamSpaceId, setup);
        }
    }
}
