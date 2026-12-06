using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The locks of the proposals (E4.3), which no scenario counts: kept only while held, released after a failure, one work
/// of a proposal at a time while the other proposals never wait. Port of ProposalLocksTest.java.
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

    private static Thread Started(Action work)
    {
        Thread thread = new(() => work());
        thread.Start();
        return thread;
    }
}
