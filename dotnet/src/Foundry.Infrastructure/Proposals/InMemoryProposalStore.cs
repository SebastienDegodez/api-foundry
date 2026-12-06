using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The proposals of every team space in the replica's memory: one per identity, the last one saved. The file store that
/// replicas share (<c>foundry.decisions.directory</c>, EP-008-S06) is not ported yet: a restart forgets the proposals.
/// </summary>
public sealed class InMemoryProposalStore : IProposalRepository
{
    private readonly Lock guard = new();
    private readonly List<DomainProposal> proposals = [];

    public DomainProposal? Find(ProposalId id, TeamSpaceId teamSpaceId)
    {
        lock (guard)
        {
            return proposals.Find(proposal => proposal.IsIdentifiedBy(id, teamSpaceId));
        }
    }

    public void Save(DomainProposal proposal)
    {
        lock (guard)
        {
            proposals.RemoveAll(stored => stored.SharesIdentityWith(proposal));
            proposals.Add(proposal);
        }
    }

    public IReadOnlyList<DomainProposal> AllIn(TeamSpaceId teamSpaceId)
    {
        lock (guard)
        {
            return [.. proposals.Where(proposal => proposal.BelongsTo(teamSpaceId))];
        }
    }
}
