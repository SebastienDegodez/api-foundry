using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The automatic merges of the instance (E4.3): the one of a proposal of a team space, and every one still awaiting the
/// forge. Kept as the proposals are.
/// </summary>
public interface IAutomaticMerges
{
    void Save(AutomaticMerge merge);

    AutomaticMerge? Find(ProposalId proposal, TeamSpaceId teamSpace);

    IReadOnlyList<AutomaticMerge> Awaiting();

    /// <summary>The async twin of <see cref="Save"/>.</summary>
    ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Find"/>.</summary>
    ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Awaiting"/>.</summary>
    ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken);
}
