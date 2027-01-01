using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.ContractCorrection;
using static Foundry.UnitTest.ContractCorrection.CorrectedContracts;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What contract-correction.feature does not reach (E1.13): a journal that cannot keep the opening of a correction's pull
/// request never undoes it, so the person still gets its address (E1.5).
/// </summary>
public sealed class OpenContractCorrectionPullRequestTests
{
    private const string File = "openapi.yaml";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public async Task AnOpeningTheJournalCannotKeepStillStandsAndIsPublished()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());
        var wiring = await CorrectionWiring.AuditedAsync(sources);
        var previewed = await wiring.Preview("git:" + File);
        FullJournal journal = new();
        PublishedEvents events = new();
        var openPullRequest = wiring.OpenPullRequest(new ContractChangeJournal(journal, new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), events));
        var correction = new ContractCorrectionId(previewed.Contract, previewed.Digest);

        await openPullRequest.HandleAsync(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, correction, new Reviewer("ines")), TestContext.Current.CancellationToken);

        var announced = new PullRequestOpened(PaymentsTeam, new PullRequestOrigin(PullRequestKind.ContractCorrection, null), RepositoryBranch.Of(Forge.GitHub, OrderRepository.Value, "main"),
            new OpenedPullRequest(new Uri("https://github.com/payments/order-api/pull/1"), new BranchName(previewed.Branch)));
        Assert.Equal(announced, Assert.Single(events.Published));
        Assert.Equal(1, journal.Asked);
        await Assert.ThrowsAsync<OpenedPullRequestNotFoundException>(() => CorrectionWiring.RetrieveOpened(journal)
            .HandleAsync(new RetrieveOpenedContractCorrectionQuery(PaymentsTeam, correction), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task ReadingTheOpeningBackNeverCorrectsTheContractAgain()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());
        var wiring = await CorrectionWiring.AuditedAsync(sources);
        var previewed = await wiring.Preview("git:" + File);
        InMemoryContractChangeJournal journal = new();
        var correction = new ContractCorrectionId(previewed.Contract, previewed.Digest);
        await wiring.OpenPullRequest(new ContractChangeJournal(journal, new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents()))
            .HandleAsync(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, correction, new Reviewer("ines")), TestContext.Current.CancellationToken);
        var corrected = wiring.Corrected;

        var opened = await CorrectionWiring.RetrieveOpened(journal).HandleAsync(new RetrieveOpenedContractCorrectionQuery(PaymentsTeam, correction), TestContext.Current.CancellationToken);

        Assert.Equal(corrected, wiring.Corrected);
        Assert.Equal(new OpenedPullRequest(new Uri("https://github.com/payments/order-api/pull/1"), new BranchName(previewed.Branch)), opened);
        await Assert.ThrowsAsync<OpenedPullRequestNotFoundException>(() => CorrectionWiring.RetrieveOpened(journal)
            .HandleAsync(new RetrieveOpenedContractCorrectionQuery(PaymentsTeam, correction with { Previewed = "another digest" }), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task AStopAfterTheForgeOpenedThePullRequestStillJournalsIt()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());
        var wiring = await CorrectionWiring.AuditedAsync(sources);
        var previewed = await wiring.Preview("git:" + File);
        using CancellationTokenSource stop = new();
        StoppingJournal journal = new();
        var openPullRequest = wiring.OpenPullRequest(new ContractChangeJournal(journal, new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents()),
            new StoppingForge(sources, stop));

        await openPullRequest.HandleAsync(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, new ContractCorrectionId(previewed.Contract, previewed.Digest), new Reviewer("ines")), stop.Token);

        Assert.True(stop.IsCancellationRequested);
        Assert.Equal(1, journal.Kept);
    }

    [Fact]
    public async Task ACorrectionThatChangesNoLineOpensNoPullRequest()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), Corrected(), Outline(0, Address, true));
        var wiring = await CorrectionWiring.AuditedAsync(sources);
        var previewed = await wiring.Preview("git:" + File);
        var openPullRequest = wiring.OpenPullRequest(new ContractChangeJournal(new InMemoryContractChangeJournal(), new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents()));

        Assert.Equal("git:" + File, (await Assert.ThrowsAsync<ContractCorrectionEmptyException>(() => openPullRequest.HandleAsync(
            new OpenContractCorrectionPullRequestCommand(PaymentsTeam, new ContractCorrectionId(previewed.Contract, previewed.Digest), new Reviewer("ines")),
            TestContext.Current.CancellationToken))).Contract);
    }

    private sealed class StoppingForge(IPullRequestForgeGateway forge, CancellationTokenSource stop) : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public async ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            var opened = await forge.OpenAsync(delivery, cancellationToken);
            await stop.CancelAsync();
            return opened;
        }
    }

    private sealed class StoppingJournal : IContractChangeJournalGateway
    {
        public int Kept { get; private set; }

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Kept++;
            return ValueTask.CompletedTask;
        }

        public ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ContractChangeDelivered>>([]);
    }

    private sealed class FullJournal : IContractChangeJournalGateway
    {
        public int Asked { get; private set; }

        public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
        {
            Asked++;
            throw new InvalidOperationException("journal full");
        }

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, delivered);
            return ValueTask.CompletedTask;
        }

        public ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ContractChangeDelivered>>([]);
    }
}
