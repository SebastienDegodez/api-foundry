using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>The proposals the user may change: those about an API they have the right « API: Modify » on (A2.2).</summary>
internal static class ChangeableProposals
{
    /// <summary>
    /// The proposal of the team space; refused to someone who does not belong to it, with <see cref="ProposalNotFoundException"/>
    /// when it holds none, then to a reader of its API.
    /// </summary>
    internal static async Task<DomainProposal> ToChangeAsync(this IProposalAccess access, ProposalId id, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var user = access.User();
        user.RequireTeamMember(teamSpace);
        var proposal = await access.Proposals().FindAsync(id, teamSpace, cancellationToken) ?? throw new ProposalNotFoundException(id);
        user.RequireChange(teamSpace, proposal.Api().Name);
        return proposal;
    }
}
