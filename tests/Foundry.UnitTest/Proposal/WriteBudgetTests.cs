using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// A command finishes its writes once its first write is done (src/AGENTS.md): a stop that comes between a journal entry
/// and the commit that follows must leave the journal and the store in agreement, and a stop before the first write must
/// leave both untouched.
/// </summary>
public sealed class WriteBudgetTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Submitted = new("order-api-1.3");
    private static readonly OperationKey Operation = new("POST /orders");
    private static readonly ReviewItemKey First = new(Operation, new ItemName("first"));
    private static readonly ReviewItemKey Second = new(Operation, new ItemName("second"));

    [Fact]
    public async Task TheBudgetIsCancelledOnlyOnceItsDelayIsSpent()
    {
        using WriteBudget budget = new(TimeSpan.FromMilliseconds(50));

        Assert.False(budget.Token.IsCancellationRequested);
        await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);

        Assert.True(budget.Token.IsCancellationRequested);
    }

    [Fact]
    public void ABudgetStartsOnlyWhenTheStopTokenIsNotCancelled()
    {
        using CancellationTokenSource stop = new();
        stop.Cancel();

        Assert.Throws<OperationCanceledException>(() => WriteBudget.After(stop.Token));
        using WriteBudget started = WriteBudget.After(TestContext.Current.CancellationToken);
        Assert.False(started.Token.IsCancellationRequested);
    }

    [Fact]
    public async Task AStopAfterTheFirstAcceptanceIsJournaledStillJournalsTheOthersAndSavesAll()
    {
        Stand stand = Stand.Of(First, Second);
        using CancellationTokenSource stop = new();
        stand.Journal.StopsAfterTheFirstWrite = stop;

        await stand.Accept().HandleAsync(new AcceptAutomaticallyCommand(Submitted, Payments), stop.Token);

        Assert.True(stop.IsCancellationRequested);
        Assert.Equal(2, stand.Kept.Decisions(Payments).Count);
        Assert.Equal(0, stand.Proposals.Find(Submitted, Payments)!.PendingCount());
    }

    [Fact]
    public async Task AStopBeforeTheFirstAcceptanceIsJournaledWritesNothing()
    {
        Stand stand = Stand.Of(First, Second);
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => stand.Accept().HandleAsync(new AcceptAutomaticallyCommand(Submitted, Payments), stop.Token));

        Assert.Empty(stand.Kept.Decisions(Payments));
        Assert.Equal(2, stand.Proposals.Find(Submitted, Payments)!.PendingCount());
    }

    [Fact]
    public async Task AStopAfterTheCancellationIsJournaledStillSavesTheCancellation()
    {
        Stand stand = Stand.Of(First, Second);
        await stand.Accept().HandleAsync(new AcceptAutomaticallyCommand(Submitted, Payments), TestContext.Current.CancellationToken);
        using CancellationTokenSource stop = new();
        stand.Journal.StopsAfterTheFirstWrite = stop;

        await stand.Cancel().HandleAsync(new CancelAutomaticAcceptanceCommand(Submitted, Payments, First, new Reviewer("Karim"),
            new ProposalId("withdrawal")), stop.Token);

        Assert.Equal(VerdictKind.AcceptanceCancelled, stand.Kept.Decisions(Payments)[^1].Ruling.Verdict.Decision);
        Assert.Equal(1, stand.Proposals.Find(Submitted, Payments)!.PendingCount());
    }

    [Fact]
    public async Task AStopBeforeTheCancellationIsJournaledWritesNothing()
    {
        Stand stand = Stand.Of(First, Second);
        await stand.Accept().HandleAsync(new AcceptAutomaticallyCommand(Submitted, Payments), TestContext.Current.CancellationToken);
        int journaled = stand.Kept.Decisions(Payments).Count;
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stand.Cancel().HandleAsync(
            new CancelAutomaticAcceptanceCommand(Submitted, Payments, First, new Reviewer("Karim"), new ProposalId("withdrawal")), stop.Token));

        Assert.Equal(journaled, stand.Kept.Decisions(Payments).Count);
        Assert.Equal(0, stand.Proposals.Find(Submitted, Payments)!.PendingCount());
    }

    [Fact]
    public async Task TheProposalIsCommittedBeforeItsWithdrawalSoNoWithdrawalExistsWithoutIt()
    {
        Stand stand = Stand.Of(First, Second);
        await stand.Accept().HandleAsync(new AcceptAutomaticallyCommand(Submitted, Payments), TestContext.Current.CancellationToken);
        await new ApproveProposalUseCase(stand.Proposals, stand.Proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()))
            .HandleAsync(new ApproveProposalCommand(Submitted, Payments), TestContext.Current.CancellationToken);
        stand.Order.Clear();

        await stand.Cancel().HandleAsync(new CancelAutomaticAcceptanceCommand(Submitted, Payments, First, new Reviewer("Karim"),
            new ProposalId("withdrawal")), TestContext.Current.CancellationToken);

        Assert.Equal([Submitted.Value, "withdrawal"], stand.Order);
    }

    private sealed class Stand
    {
        private readonly ITeamAcceptanceRules rules = new Allowing();
        private readonly FixedDecisionClock clock = new();
        private readonly LineRejectionFilter filter = new();

        private Stand(RecordingJournal journal, InMemoryDecisionJournal kept, InMemoryProposalRepository proposals, List<string> order)
        {
            Journal = journal;
            Kept = kept;
            Proposals = proposals;
            Order = order;
        }

        public RecordingJournal Journal { get; }

        public InMemoryDecisionJournal Kept { get; }

        public InMemoryProposalRepository Proposals { get; }

        public List<string> Order { get; }

        public static Stand Of(params ReviewItemKey[] items)
        {
            InMemoryDecisionJournal kept = new();
            InMemoryProposalRepository proposals = new();
            new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Submitted.Value, Payments, "Order API", "1.3", "order-api-1.3",
                [new SubmittedFile("examples/order-api-1.3.examples.yaml",
                    string.Join("\n", items.Select(item => LineRejectionFilter.Line(item))))],
                [.. items.Select(item => new ReviewItemDraft(Operation, item.ItemName.Value, "nominal", null,
                    [.. Enumerable.Range(0, 4).Select(index => new ValueDraft("response.body.v" + index, "\"v" + index + "\"", "contract"))], []))]));
            return new Stand(new RecordingJournal(kept), kept, proposals, []);
        }

        public AcceptAutomaticallyUseCase Accept() =>
            new(Proposals, Proposals, Journal, clock, DeliveryGates.Sources(filter, new ScriptedDeliveryChecks()), rules);

        public CancelAutomaticAcceptanceUseCase Cancel() =>
            new(Proposals, new OrderedCommits(Proposals, Order), Journal, clock, filter);
    }

    private sealed class Allowing : ITeamAcceptanceRules
    {
        public AcceptanceSetting Of(TeamSpaceId teamSpaceId) => new(true, new ReviewThreshold(0.9m, true));

        public ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Of(teamSpaceId));
    }

    /// <summary>The journal, which refuses a write once the token is cancelled and cancels a stop after its first write.</summary>
    private sealed class RecordingJournal(InMemoryDecisionJournal kept) : IDecisionJournalGateway
    {
        public CancellationTokenSource? StopsAfterTheFirstWrite { get; set; }

        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) => kept.Record(teamSpaceId, decided);

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => kept.Decisions(teamSpaceId);

        public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
        {
            await kept.RecordAsync(teamSpaceId, decided, cancellationToken);
            if (StopsAfterTheFirstWrite is { } stop)
            {
                StopsAfterTheFirstWrite = null;
                await stop.CancelAsync();
            }
        }

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            kept.DecisionsAsync(teamSpaceId, cancellationToken);
    }

    /// <summary>The unit of work, which tells the proposal each commit is about, in order.</summary>
    private sealed class OrderedCommits(InMemoryProposalRepository proposals, List<string> order) : IUnitOfWork
    {
        public void Commit(Foundry.Domain.Proposal.Proposal proposal)
        {
            order.Add(Identifier(proposal));
            proposals.Commit(proposal);
        }

        public ValueTask CommitAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
        {
            order.Add(Identifier(proposal));
            return proposals.CommitAsync(proposal, cancellationToken);
        }

        private static string Identifier(Foundry.Domain.Proposal.Proposal proposal) =>
            proposal.IsIdentifiedBy(Submitted, Payments) ? Submitted.Value : "withdrawal";
    }
}
