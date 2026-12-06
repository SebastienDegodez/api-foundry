using System.Collections.Concurrent;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The automatic merges of the replica, in its memory (E4.3): one per proposal of a team space, the last one saved.</summary>
public sealed class InMemoryAutomaticMerges : IAutomaticMerges
{
    private readonly ConcurrentDictionary<(TeamSpaceId TeamSpace, ProposalId Proposal), AutomaticMerge> merges = new();

    public void Save(AutomaticMerge merge)
    {
        ArgumentNullException.ThrowIfNull(merge);
        merges[(merge.TeamSpaceId(), merge.ProposalId())] = merge;
    }

    public AutomaticMerge? Find(ProposalId proposal, TeamSpaceId teamSpace) => merges.GetValueOrDefault((teamSpace, proposal));

    public IReadOnlyList<AutomaticMerge> Awaiting() => [.. merges.Values.Where(merge => merge.IsAwaiting())];
}
