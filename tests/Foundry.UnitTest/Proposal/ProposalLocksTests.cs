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
    public void KeepsALockOnlyWhileItIsHeld()
    {
        ProposalLocks locks = new();

        int inside = locks.Under(Proposal, Payments, () => locks.Under(Proposal, Payments, locks.Held));

        Assert.Equal(1, inside);
        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public void TwoInstancesDoNotShareTheReentrancyOfAFlow()
    {
        ProposalLocks first = new();
        ProposalLocks second = new();

        int heldBySecond = first.Under(Proposal, Payments, () => second.Under(Proposal, Payments, second.Held));

        Assert.Equal(1, heldBySecond);
        Assert.Equal(0, first.Held());
        Assert.Equal(0, second.Held());
    }

    [Fact]
    public void ReleasesTheLockOfAWorkThatFailed()
    {
        ProposalLocks locks = new();

        Assert.Throws<InvalidOperationException>(() => locks.Run(Proposal, Payments, () => throw new InvalidOperationException("failed")));

        Assert.Equal(0, locks.Held());
    }

    [Fact]
    public void RunsTheWorksOfOneProposalOneAfterTheOtherThenForgetsIt()
    {
        ProposalLocks locks = new();
        using ManualResetEventSlim holding = new();
        using ManualResetEventSlim release = new();
        int together = 0;
        int most = 0;
        void Work()
        {
            int now = Interlocked.Increment(ref together);
            int seen;
            do
            {
                seen = Volatile.Read(ref most);
            }
            while (now > seen && Interlocked.CompareExchange(ref most, now, seen) != seen);
            Interlocked.Decrement(ref together);
        }

        Thread first = Started(() => locks.Run(Proposal, Payments, () =>
        {
            Work();
            holding.Set();
            release.Wait(TimeSpan.FromSeconds(5));
        }));
        holding.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Thread second = Started(() => locks.Run(Proposal, Payments, Work));
        Thread other = Started(() => locks.Run(new ProposalId("other"), Payments, Work));
        other.Join(5000);
        bool otherWaited = other.IsAlive;
        bool secondWaits = second.IsAlive;
        release.Set();
        first.Join(5000);
        second.Join(5000);

        Assert.False(otherWaited);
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
            () => Task.FromResult(locks.Under(Proposal, Payments, locks.Held)), TestContext.Current.CancellationToken);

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

    [Fact]
    public async Task AnAsynchronousWorkWaitsForASynchronousOneOfTheSameProposal()
    {
        ProposalLocks locks = new();
        using ManualResetEventSlim holding = new();
        using ManualResetEventSlim release = new();
        Thread first = Started(() => locks.Run(Proposal, Payments, () =>
        {
            holding.Set();
            release.Wait(TimeSpan.FromSeconds(5));
        }));
        holding.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        bool ran = false;
        Task second = locks.RunAsync(Proposal, Payments, () =>
        {
            ran = true;
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
        await Task.Delay(100, TestContext.Current.CancellationToken);
        bool ranWhileHeld = ran;
        release.Set();
        await second;
        first.Join(5000);

        Assert.False(ranWhileHeld);
        Assert.True(ran);
        Assert.Equal(0, locks.Held());
    }

    private static Thread Started(Action work)
    {
        Thread thread = new(() => work());
        thread.Start();
        return thread;
    }
}
