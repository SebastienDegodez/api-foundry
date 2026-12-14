using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and saves a proposal within its team space (P-I4).</summary>
public interface IProposalRepository
{
    Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId);

    void Save(Proposal proposal);

    IReadOnlyList<Proposal> AllIn(TeamSpaceId teamSpaceId);

    /// <summary>The asynchronous form of <see cref="Find"/>.</summary>
    ValueTask<Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Save"/>.</summary>
    ValueTask SaveAsync(Proposal proposal, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="AllIn"/>.</summary>
    ValueTask<IReadOnlyList<Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
