using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// One lock per proposal of a team space (E4.3): the automatic merge of a proposal and the cancellation of one of its
/// automatic acceptances run one after the other, never interleaved, so that no merge goes out once an acceptance is
/// cancelled; the proposals of other teams and the other proposals never wait on it. Shared by the use cases that take
/// it. A lock is kept only while someone holds or awaits it: the proposals done with leave nothing behind.
/// </summary>
/// <remarks>
/// Reentrancy follows the flow of execution (an <see cref="AsyncLocal{T}"/>). Work under the lock must not spawn
/// proposal operations on child tasks (<c>Task.Run</c>, <c>Task.WhenAll</c> over started tasks, a thread) without
/// <see cref="ExecutionContext.SuppressFlow"/>: a child inherits the holding flow, takes the lock again without waiting
/// and runs beside its parent instead of after it.
/// </remarks>
public sealed class ProposalLocks
{
    /// <summary>
    /// The proposals the current flow of execution holds the lock of in this instance, which it takes again without
    /// waiting: per instance, as the locks are, so that two instances never share a reentrancy.
    /// </summary>
    private readonly AsyncLocal<IReadOnlyList<string>?> holding = new();

    private readonly Dictionary<string, HeldLock> locks = [];

    /// <summary>
    /// Runs this under the lock of that proposal of that team space. The flow that holds the lock takes it again without
    /// waiting, as a monitor does, whether it runs synchronously or awaits.
    /// </summary>
    public T Under<T>(ProposalId proposal, TeamSpaceId teamSpace, Func<T> work)
    {
        string key = KeyOf(proposal, teamSpace);
        if (HeldByThisFlow(key))
        {
            return work();
        }

        HeldLock held = Taken(key);
        held.Gate.Wait();
        return Worked(key, held, work);
    }

    /// <summary>
    /// Runs this under the lock of that proposal of that team space, awaiting the lock and the work: the same lock as
    /// <see cref="Under{T}"/>, so a synchronous and an asynchronous holder never interleave.
    /// </summary>
    public async Task<T> UnderAsync<T>(ProposalId proposal, TeamSpaceId teamSpace, Func<Task<T>> work, CancellationToken cancellationToken)
    {
        string key = KeyOf(proposal, teamSpace);
        if (HeldByThisFlow(key))
        {
            return await work();
        }

        HeldLock held = Taken(key);
        try
        {
            await held.Gate.WaitAsync(cancellationToken);
        }
        catch
        {
            Released(key, held);
            throw;
        }

        return await WorkedAsync(key, held, work);
    }

    private T Worked<T>(string key, HeldLock held, Func<T> work)
    {
        IReadOnlyList<string> before = holding.Value ?? [];
        holding.Value = [.. before, key];
        try
        {
            return work();
        }
        finally
        {
            holding.Value = before;
            held.Gate.Release();
            Released(key, held);
        }
    }

    private async Task<T> WorkedAsync<T>(string key, HeldLock held, Func<Task<T>> work)
    {
        IReadOnlyList<string> before = holding.Value ?? [];
        holding.Value = [.. before, key];
        try
        {
            return await work();
        }
        finally
        {
            holding.Value = before;
            held.Gate.Release();
            Released(key, held);
        }
    }

    /// <summary>Runs this under the lock of that proposal of that team space, awaiting it.</summary>
    public async Task RunAsync(ProposalId proposal, TeamSpaceId teamSpace, Func<Task> work, CancellationToken cancellationToken)
    {
        await UnderAsync(proposal, teamSpace, async () =>
        {
            await work();
            // Stryker disable once Boolean : RunAsync ignores the value UnderAsync returns
            return true;
        }, cancellationToken);
    }

    private static string KeyOf(ProposalId proposal, TeamSpaceId teamSpace) => teamSpace.Value + "\n" + proposal.Value;

    private bool HeldByThisFlow(string key) => holding.Value?.Contains(key) == true;

    /// <summary>Runs this under the lock of that proposal of that team space.</summary>
    public void Run(ProposalId proposal, TeamSpaceId teamSpace, Action work)
    {
        Under(proposal, teamSpace, () =>
        {
            work();
            // Stryker disable once Boolean : Run ignores the value Under returns
            return true;
        });
    }

    /// <summary>How many proposals keep a lock now: those held or awaited.</summary>
    internal int Held()
    {
        lock (locks)
        {
            return locks.Count;
        }
    }

    private HeldLock Taken(string key)
    {
        lock (locks)
        {
            if (!locks.TryGetValue(key, out HeldLock? held))
            {
                held = locks[key] = new HeldLock();
            }

            held.Holders++;
            return held;
        }
    }

    private void Released(string key, HeldLock held)
    {
        lock (locks)
        {
            held.Holders--;
            if (held.Holders == 0)
            {
                locks.Remove(key);
            }
        }
    }

    /// <summary>A lock and how many hold or await it, changed only under the map's own lock.</summary>
    private sealed class HeldLock
    {
        public int Holders { get; set; }

        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
