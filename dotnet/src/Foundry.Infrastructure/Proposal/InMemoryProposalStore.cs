using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space, kept in memory behind one lock: a proposal is found only in its own team space
/// (P-I4), saving replaces the proposal of the same identity, and a reader never sees the list being changed. It keeps the
/// proposal objects themselves: it is NOT safe for two requests that mutate the same proposal at once. It suits the command
/// line and one request at a time; a server needs a lock per proposal or copies, and persistence. It is also the unit of
/// work of a command: with no transaction to open, committing a changed proposal is saving it.
/// </summary>
public sealed class InMemoryProposalStore : IProposalRepository, IUnitOfWork
{
    private readonly Lock gate = new();
    private readonly List<Domain.Proposal.Proposal> proposals = [];

    public Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId)
    {
        lock (gate)
        {
            return proposals.FirstOrDefault(proposal => proposal.IsIdentifiedBy(id, teamSpaceId));
        }
    }

    public void Save(Domain.Proposal.Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        lock (gate)
        {
            proposals.RemoveAll(stored => stored.SharesIdentityWith(proposal));
            proposals.Add(proposal);
        }
    }

    public IReadOnlyList<Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId)
    {
        lock (gate)
        {
            return [.. proposals.Where(proposal => proposal.BelongsTo(teamSpaceId))];
        }
    }

    public void Commit(Domain.Proposal.Proposal proposal) => Save(proposal);
}
