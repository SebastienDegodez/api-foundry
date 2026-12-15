using System.Collections.Concurrent;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The automatic merges of the replica, in its memory (E4.3): one per proposal of a team space, the last one saved.</summary>
internal sealed class InMemoryAutomaticMerges : IAutomaticMerges
{
    private readonly ConcurrentDictionary<(TeamSpaceId TeamSpace, ProposalId Proposal), AutomaticMerge> merges = new();

    public ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merge);
        cancellationToken.ThrowIfCancellationRequested();
        merges[(merge.TeamSpaceId(), merge.ProposalId())] = merge;
        return ValueTask.CompletedTask;
    }

    public ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(merges.GetValueOrDefault((teamSpace, proposal)));
    }

    public ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<AutomaticMerge>>([.. merges.Values.Where(merge => merge.IsAwaiting())]);
    }
}
