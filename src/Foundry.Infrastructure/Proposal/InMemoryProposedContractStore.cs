using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposed contracts of every team space, kept in memory behind one lock, for the scenarios of the use cases, as
/// <see cref="InMemoryProposalStore"/>: a contract is found only in its own team space (P-I4), a new one is kept only when
/// none of its identity is, a decided one replaces the one it was found as. As <see cref="FileProposedContractStore"/>, it
/// keeps what a contract records, never the object itself: a find rebuilds a contract of its own, so a decision
/// that is not saved is not kept. It suits one request at a time, a server needs <see cref="FileProposedContractStore"/>.
/// </summary>
public sealed class InMemoryProposedContractStore : IProposedContractRepository
{
    private readonly Lock gate = new();
    private readonly List<StoredProposedContract> kept = [];

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId)
    {
        lock (gate)
        {
            return [.. Recalled().Where(contract => contract.BelongsTo(teamSpaceId))];
        }
    }

    public ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return ValueTask.FromResult(Recalled().FirstOrDefault(contract => contract.IsIdentifiedBy(id, teamSpaceId)));
        }
    }

    public ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contract);
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            kept.RemoveAll(other => other.Contract().SharesIdentityWith(contract));
            kept.Add(StoredProposedContract.Of(contract));
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AllIn(teamSpaceId));

    private IEnumerable<ProposedContract> Recalled() => kept.Select(stored => stored.Contract());
}
