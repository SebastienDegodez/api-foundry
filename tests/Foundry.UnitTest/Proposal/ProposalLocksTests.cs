using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The locks of the proposals (E4.3), which no scenario counts: kept only while held, released after a failure, one work
/// of a proposal at a time while the other proposals never wait.
/// </summary>
public sealed class ProposalLocksTests
{
    private static readonly ProposalId Proposal = new("7f3a9c2e");
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task TwoInstancesDoNotShareTheReentrancyOfAFlow()
    {
        ProposalLocks first = new();
        ProposalLocks second = new();
        CancellationToken token = TestContext.Current.CancellationToken;

        int heldBySecond = await first.UnderAsync(Proposal, Payments,
            () => second.UnderAsync(Proposal, Payments, () => Task.FromResult(second.Held()), token), token);

        Assert.Equal(1, heldBySecond);
        Assert.Equal(0, first.Held());
        Assert.Equal(0, second.Held());
    }

    // A work under the lock takes it again without asking the replicas again: it would wait for itself.
    [Fact]
    public async Task HoldsTheProposalAgainstTheOtherReplicasOnceUntilTheWorkEnds()
    {
        CountedLocks locks = new();
        CancellationToken token = TestContext.Current.CancellationToken;

        int during = await locks.UnderAsync(Proposal, Payments, () => locks.UnderAsync(Proposal, Payments, () => Task.FromResult(locks.Now), token), token);

        Assert.Equal((1, 1, 0), (during, locks.Taken, locks.Now));
    }

    [Fact]
    public async Task ReleasesTheProposalWhenTheOtherReplicasCannotBeAsked()
    {
        CountedLocks locks = new() { Unreachable = true };
        CancellationToken token = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<IOException>(() => locks.RunAsync(Proposal, Payments, () => Task.CompletedTask, token));
        locks.Unreachable = false;
        await locks.RunAsync(Proposal, Payments, () => Task.CompletedTask, token).WaitAsync(TimeSpan.FromSeconds(5), token);

        Assert.Equal((1, 0, 0), (locks.Taken, locks.Now, locks.Held()));
    }

    [Fact]
    public async Task RunsTheWorksOfOneProposalOneAfterTheOtherThenForgetsIt()
    {
        ProposalLocks locks = new();
        CancellationToken token = TestContext.Current.CancellationToken;
        TaskCompletionSource holding = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int together = 0;
        int most = 0;
        Task Work()
        {
            int now = Interlocked.Increment(ref together);
            int seen;
            do
            {
                seen = Volatile.Read(ref most);
            }
            while (now > seen && Interlocked.CompareExchange(ref most, now, seen) != seen);
            Interlocked.Decrement(ref together);
            return Task.CompletedTask;
        }

        Task first = locks.RunAsync(Proposal, Payments, async () =>
        {
            await Work();
            holding.SetResult();
            await release.Task;
        }, token);
        await holding.Task;
        Task second = locks.RunAsync(Proposal, Payments, Work, token);
        Task other = locks.RunAsync(new ProposalId("other"), Payments, Work, token);
        await other.WaitAsync(TimeSpan.FromSeconds(5), token);
        await Task.Delay(100, token);
        bool secondWaits = !second.IsCompleted;
        release.SetResult();
        await Task.WhenAll(first, second);

        Assert.True(other.IsCompletedSuccessfully);
        Assert.True(secondWaits);
        Assert.Equal(1, most);
        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public async Task KeepsTheLockOfAnAsynchronousWorkOnlyWhileItIsHeld()
    {
        ProposalLocks locks = new();

        int inside = await locks.UnderAsync(Proposal, Payments, () => Task.FromResult(locks.Held()), TestContext.Current.CancellationToken);

        Assert.Equal(1, inside);
        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public async Task AnAsynchronousWorkTakesTheLockItHoldsAgainWithoutWaiting()
    {
        ProposalLocks locks = new();

        int inside = await locks.UnderAsync(Proposal, Payments,
            () => locks.UnderAsync(Proposal, Payments, () => Task.FromResult(locks.Held()), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.Equal(1, inside);
        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public async Task ReleasesTheLockOfAnAsynchronousWorkThatFailed()
    {
        ProposalLocks locks = new();

        await Assert.ThrowsAsync<InvalidOperationException>(() => locks.RunAsync(Proposal, Payments,
            () => throw new InvalidOperationException("failed"), TestContext.Current.CancellationToken));

        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public async Task ReleasesTheLockOfAnAsynchronousWorkThatWaitedAndWasCancelled()
    {
        ProposalLocks locks = new();
        using CancellationTokenSource cancelled = new();
        TaskCompletionSource holding = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task first = locks.RunAsync(Proposal, Payments, async () =>
        {
            holding.SetResult();
            await release.Task;
        }, TestContext.Current.CancellationToken);
        await holding.Task;
        Task second = locks.RunAsync(Proposal, Payments, () => Task.CompletedTask, cancelled.Token);
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        release.SetResult();
        await first;

        Assert.Equal(0, locks.Held());
    }

    private sealed class CountedLocks : ProposalLocks, IAsyncDisposable
    {
        public bool Unreachable { get; set; }

        public int Taken { get; private set; }

        public int Now { get; private set; }

        protected override Task<IAsyncDisposable?> HoldAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
        {
            if (Unreachable)
            {
                throw new IOException("the state does not answer");
            }

            Taken++;
            Now++;
            return Task.FromResult<IAsyncDisposable?>(this);
        }

        public ValueTask DisposeAsync()
        {
            Now--;
            return ValueTask.CompletedTask;
        }
    }
}
