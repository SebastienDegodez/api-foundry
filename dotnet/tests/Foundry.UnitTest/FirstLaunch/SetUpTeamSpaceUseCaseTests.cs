using Foundry.Application.FirstLaunch;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>
/// Ports SetUpTeamSpaceTest.java: the first launch beyond its scenarios (E5.6, §11 Isolation, §11 Audit): a space
/// configured in its repository is refused, Microcks recorded is shown, each run is journaled, and only a repository an
/// administrator bound to the team space is counted or chosen; any other is refused as unknown, whatever the state of the
/// first launch.
/// </summary>
public sealed class SetUpTeamSpaceUseCaseTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");
    private static readonly SetupAuthor Nadia = new("nadia");
    private static readonly PaymentsOwner PaymentsBinding = new();

    [Fact]
    public void ASpaceConfiguredInItsRepositoryIsRefusedAndNothingIsRecorded()
    {
        var setups = new Setups(SetupState.ConfiguredInRepository);
        var journal = new Journal();
        var useCase = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal);

        Assert.Throws<TeamSpaceConfiguredInRepositoryException>(
            () => useCase.SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null))));
        Assert.Empty(setups.Recorded);
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public void ASpaceSetUpByAFirstLaunchRunsItAgainAndShowsMicrocksRecorded()
    {
        var setups = new Setups(SetupState.SetUp);
        var journal = new Journal();
        var link = MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader");

        var overview = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal)
            .SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, link)));

        Assert.Equal([Setup(OrderApi, link)], setups.Recorded);
        Assert.Equal(["payments-team nadia payments/order-api"], journal.Entries);
        Assert.Equal("payments-team", overview.TeamSpace);
        Assert.False(overview.FirstLaunch);
        Assert.Equal("https://microcks.preprod.local", overview.MicrocksUrl);
        Assert.False(overview.WithoutMicrocks);
        Assert.True(overview.GitHubAppRequired);
        Assert.Equal("github", overview.Forge);
        Assert.Equal("none", overview.Ai);
    }

    [Fact]
    public void ARepositoryOutsideTheBindingIsRefusedAtTheFirstLaunchAndNothingIsRecordedNorJournaled()
    {
        var setups = new Setups(SetupState.FirstLaunch);
        var journal = new Journal();
        var useCase = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, journal);

        var refusal = Assert.Throws<RepositoryNotReachedException>(
            () => useCase.SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(ClaimsApi, null))));

        Assert.Equal(ClaimsApi, refusal.Repository);
        Assert.Empty(setups.Recorded);
        Assert.Empty(journal.Entries);
    }

    [Fact]
    public void ARunIsJournaledBeforeItIsWrittenAndAJournalThatFailsStopsIt()
    {
        var setups = new Setups(SetupState.FirstLaunch);
        var failing = new SetUpTeamSpaceUseCase(setups, PaymentsBinding, new UnwritableJournal());

        Assert.Throws<InvalidOperationException>(
            () => failing.SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null))));
        Assert.Empty(setups.Recorded);

        var journal = new Journal();
        var useCase = new SetUpTeamSpaceUseCase(new JournaledFirstSetups(journal), PaymentsBinding, journal);
        useCase.SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null)));
        Assert.Single(journal.Entries);
    }

    [Fact]
    public void ATeamSpaceBoundToNothingChoosesNoRepository()
    {
        var useCase = new SetUpTeamSpaceUseCase(new Setups(SetupState.FirstLaunch), new BoundToNothing(), new Journal());

        Assert.Throws<RepositoryNotReachedException>(
            () => useCase.SetUp(new SetUpTeamSpaceCommand(Payments, Nadia, Setup(OrderApi, null))));
    }

    [Fact]
    public void ARepositoryOutsideTheBindingIsRefusedAsUnknownEvenAtTheFirstLaunch()
    {
        var files = new AskedFiles(new RepositoryFiles(["openapi.yaml"], false));
        var finder = new FindRepositoryContractsUseCase(files, new RepositoryDeclaration(PaymentsBinding));

        var refusal = Assert.Throws<RepositoryNotReachedException>(() => finder.Find(Find(ClaimsApi)));

        Assert.Equal(ClaimsApi, refusal.Repository);
        Assert.Empty(files.Asked);
    }

    [Fact]
    public void ABoundRepositoryTheForgeDoesNotReachIsRefusedTheSameWay()
    {
        var finder = new FindRepositoryContractsUseCase(new AskedFiles(null), new RepositoryDeclaration(PaymentsBinding));

        Assert.Equal(OrderApi, Assert.Throws<RepositoryNotReachedException>(() => finder.Find(Find(OrderApi))).Repository);
    }

    private static FindRepositoryContractsQuery Find(RepositoryName repository) =>
        new(Payments, new RepositoryBranch(repository, new BranchName("main")), new ContractFilePattern("**/openapi.yaml"));

    private static TeamSetup Setup(RepositoryName repository, MicrocksLink? microcks) =>
        new(new ContractSource(repository, new ContractFilePattern("**/openapi.yaml")), new DeliveryPlan(DeliveryChannel.PullRequests, microcks));

    private sealed class PaymentsOwner : ITeamBindings
    {
        public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) =>
            Payments == teamSpaceId
                ? new BoundRepositories([new RepositoryScope(Forge.GitHub, "payments/*")])
                : BoundRepositories.None();
    }

    private sealed class BoundToNothing : ITeamBindings
    {
        public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) => BoundRepositories.None();
    }

    private sealed class AskedFiles(RepositoryFiles? answer) : IRepositoryContractFilesGateway
    {
        public List<RepositoryBranch> Asked { get; } = [];

        public RepositoryFiles? FilesOn(RepositoryBranch branch)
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
    }

    private sealed class UnwritableJournal : ISetupJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) =>
            throw new InvalidOperationException("journal unwritable");
    }

    private class Setups(SetupState state) : ITeamSetupsGateway
    {
        public List<TeamSetup> Recorded { get; } = [];

        public SetupState State(TeamSpaceId teamSpaceId) => state;

        public TeamSetup? Setup(TeamSpaceId teamSpaceId) => null;

        public virtual void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => Recorded.Add(setup);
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
