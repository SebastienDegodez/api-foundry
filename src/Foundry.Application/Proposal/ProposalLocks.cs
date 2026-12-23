using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// One lock per proposal of a team space (E4.3): the automatic merge of a proposal and the cancellation of one of its
/// automatic acceptances run one after the other, never interleaved, so that no merge goes out once an acceptance is
/// cancelled; the proposals of other teams and the other proposals never wait on it. Shared by the use cases that take
/// it. A lock is kept only while someone holds or awaits it: the proposals done with leave nothing behind. It excludes the
/// works of this process; where replicas share the state, Infrastructure extends it to them (<see cref="HoldAsync"/>).
/// </summary>
/// <remarks>
/// Reentrancy follows the flow of execution (an <see cref="AsyncLocal{T}"/>). Work under the lock must not spawn
/// proposal operations on child tasks (<c>Task.Run</c>, <c>Task.WhenAll</c> over started tasks, a thread) without
/// <see cref="ExecutionContext.SuppressFlow"/>: a child inherits the holding flow, takes the lock again without waiting
/// and runs beside its parent instead of after it.
/// </remarks>
public class ProposalLocks
{
    /// <summary>
    /// How long a work waits for another replica, whose work may ask the forge several times: longer than such a work takes,
    /// bounded so that a storage that fails is told.
    /// </summary>
    protected static readonly TimeSpan ReplicaPatience = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The proposals the current flow of execution holds the lock of in this instance, which it takes again without
    /// waiting: per instance, as the locks are, so that two instances never share a reentrancy.
    /// </summary>
    private readonly AsyncLocal<IReadOnlyList<string>?> holding = new();

    private readonly Dictionary<string, HeldLock> locks = [];

    /// <summary>
    /// Runs this under the lock of that proposal of that team space, awaiting the lock and the work.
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

        try
        {
            await using IAsyncDisposable? hold = await HoldAsync(proposal, teamSpace, cancellationToken);
            return await WorkedAsync(key, work);
        }
        finally
        {
            held.Gate.Release();
            Released(key, held);
        }
    }

    /// <summary>
    /// Awaits the proposal and holds it against the other replicas until the result is disposed; nothing to hold here. Asked
    /// once per work, under the lock of this process; a replica that dies must hold nothing any more.
    /// </summary>
    protected virtual Task<IAsyncDisposable?> HoldAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        Task.FromResult<IAsyncDisposable?>(null);

    private async Task<T> WorkedAsync<T>(string key, Func<Task<T>> work)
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
