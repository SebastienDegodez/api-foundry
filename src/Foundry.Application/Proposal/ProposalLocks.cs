using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// One lock per proposal of a team space (E4.3): the automatic merge of a proposal and the cancellation of one of its
/// automatic acceptances run one after the other, never interleaved, so that no merge goes out once an acceptance is
/// cancelled; the proposals of other teams and the other proposals never wait on it. Shared by the use cases that take
/// it. A lock is kept only while someone holds or awaits it: the proposals done with leave nothing behind.
/// </summary>
public sealed class ProposalLocks
{
    private readonly Dictionary<string, HeldLock> locks = [];

    /// <summary>Runs this under the lock of that proposal of that team space.</summary>
    public T Under<T>(ProposalId proposal, TeamSpaceId teamSpace, Func<T> work)
    {
        string key = teamSpace.Value + "\n" + proposal.Value;
        HeldLock held = Taken(key);
        Monitor.Enter(held);
        try
        {
            return work();
        }
        finally
        {
            Monitor.Exit(held);
            Released(key, held);
        }
    }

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
    }
}
