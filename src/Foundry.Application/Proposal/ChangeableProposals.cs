using Foundry.Domain.Access;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>The proposals the user may change: those about an API they have the right « API: Modify » on (A2.2).</summary>
internal static class ChangeableProposals
{
    /// <summary>
    /// The proposal of the team space; refused to someone who does not belong to it, with <see cref="ProposalNotFoundException"/>
    /// when it holds none, then to a reader of its API; refused first to a personal token without the permission « Proposition » (A6.1), which every decision on a proposal asks.
    /// </summary>
    internal static async Task<DomainProposal> ToChangeAsync(this IProposalAccess access, ProposalId id, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var user = access.User();
        user.RequireTeamMember(teamSpace);
        user.RequireTokenPermission(TokenAbility.Proposal);
        var proposal = await access.Proposals().FindAsync(id, teamSpace, cancellationToken) ?? throw new ProposalNotFoundException(id);
        user.RequireChange(teamSpace, proposal.Api().Name);
        return proposal;
    }
}
