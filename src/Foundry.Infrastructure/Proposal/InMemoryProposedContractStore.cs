using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposed contracts of every team space, kept in memory behind one lock, for the scenarios of the use cases, as
/// <see cref="InMemoryProposalStore"/>: a contract is found only in its own team space (P-I4), a new one is kept only when
/// none of its identity is, a decided one replaces the one it was found as. It keeps the contract objects themselves: it
/// suits one request at a time, a server needs <see cref="FileProposedContractStore"/>.
/// </summary>
public sealed class InMemoryProposedContractStore : IProposedContractRepository
{
    private readonly Lock gate = new();
    private readonly List<ProposedContract> kept = [];

    public ProposedContract? Find(ProposedContractId id, TeamSpaceId teamSpaceId)
    {
        lock (gate)
        {
            return kept.Find(contract => contract.IsIdentifiedBy(id, teamSpaceId));
        }
    }

    public void Save(ProposedContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        lock (gate)
        {
            kept.RemoveAll(other => other.SharesIdentityWith(contract));
            kept.Add(contract);
        }
    }

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId)
    {
        lock (gate)
        {
            return [.. kept.Where(contract => contract.BelongsTo(teamSpaceId))];
        }
    }
}
