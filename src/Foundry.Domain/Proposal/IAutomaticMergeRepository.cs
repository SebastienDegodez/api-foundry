using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The automatic merges of the instance (E4.3): the one of a proposal of a team space, and every one still awaiting the
/// forge. Kept as the proposals are.
/// </summary>
public interface IAutomaticMergeRepository
{
    /// <summary>Keeps that automatic merge.</summary>
    ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken);

    /// <summary>Forgets that automatic merge, whose proposal is no longer kept.</summary>
    ValueTask ForgetAsync(AutomaticMerge merge, CancellationToken cancellationToken);

    /// <summary>The automatic merge of that proposal of that team space; none when it has none.</summary>
    ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>Every automatic merge still awaiting the forge.</summary>
    ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken);
}
