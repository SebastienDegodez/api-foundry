using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published query interface of Proposal and decision: the team spaces that hold proposals, whose identifier Access never lets be
/// created again (A2.2), a group of that name working there already. Never a proposal. Implemented by ProposalTeamSpaces of
/// Proposal and decision.
/// </summary>
public interface IProposalTeamSpaces
{
    /// <summary>These team spaces, each once.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
