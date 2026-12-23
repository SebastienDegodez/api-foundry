using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the automatic merges of the instance (E4.3), as they are read: the one of a proposal of a team space, and
/// every one still awaiting the forge. Reads only.
/// </summary>
public interface IKeptAutomaticMergesGateway
{
    /// <summary>The automatic merge of that proposal of that team space; none when it has none.</summary>
    ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>Every automatic merge still awaiting the forge.</summary>
    ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken);
}
