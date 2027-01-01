using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.DiscardedProposals;

/// <summary>What is written of a proposal taken back when something happens between two of its writes.</summary>
public sealed class DiscardProposalWritesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Cart = new("cart-api-1.0");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal kept = new();
    private readonly ProposalLocks locks = new();

    [Fact]
    public async Task A_stop_once_the_first_line_is_about_to_be_written_still_writes_all_and_removes_it()
    {
        await SubmittedAsync();
        using CancellationTokenSource stop = new();

        await DiscardAsync(stop.CancelAsync, stop.Token);

        Assert.Equal(2, kept.Decisions(Payments).Count);
        Assert.Empty(proposals.AllIn(Payments));
    }

    [Fact]
    public async Task A_journal_that_fails_keeps_the_proposal()
    {
        await SubmittedAsync();

        await Assert.ThrowsAsync<IOException>(() => DiscardAsync(() => throw new IOException("The journal failed."), TestContext.Current.CancellationToken));

        Assert.Single(proposals.AllIn(Payments));
    }

    [Fact]
    public async Task Asked_twice_at_once_it_is_told_once()
    {
        await SubmittedAsync();
        var token = TestContext.Current.CancellationToken;
        var other = Task.CompletedTask;

        await DiscardAsync(async () =>
        {
            using (ExecutionContext.SuppressFlow())
            {
                other = Task.Run(() => DiscardAsync(() => Task.CompletedTask, token), token);
            }

            await Task.WhenAny(other, Task.Delay(200, token));
        }, token);
        await other;

        Assert.Equal(2, kept.Decisions(Payments).Count);
    }

    private Task SubmittedAsync() => new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Cart, Payments, "cart-api", "1.0", Cart.Value,
        [new SubmittedFile("examples/cart-api-1.0.examples.yaml", "kind: APIExamples\n")],
        [new ReviewItemDraft(new OperationKey("GET /carts"), "nominal", "nominal"), new ReviewItemDraft(new OperationKey("GET /carts"), "empty cart", "nominal")]),
        TestContext.Current.CancellationToken);

    private Task DiscardAsync(Func<Task> beforeTheFirstLine, CancellationToken cancellationToken) =>
        new DiscardProposalUseCase(proposals.ToChange(), new InterruptedJournal(kept, beforeTheFirstLine), new FixedDecisionClock(), locks)
            .HandleAsync(new DiscardProposalCommand(Cart, Payments, new Reviewer("Claire")), cancellationToken);

    /// <summary>The journal, before whose first line something happens.</summary>
    private sealed class InterruptedJournal(InMemoryDecisionJournal kept, Func<Task> beforeTheFirstLine) : IDecisionJournalGateway
    {
        private Func<Task>? happens = beforeTheFirstLine;

        public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref happens, null) is { } once)
            {
                await once();
            }

            await kept.RecordAsync(teamSpaceId, decided, cancellationToken);
        }

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            kept.DecisionsAsync(teamSpaceId, cancellationToken);
    }
}
