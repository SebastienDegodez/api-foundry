using Foundry.Domain.Access;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The proposals the user may change: those about an API they have the right « API: Modify » on (A2.2). One about an API that no longer
/// has an owner is only refused or closed (<see cref="ToChangeAsync"/>): what takes it to its contract asks <see cref="ToTakeFurtherAsync"/> (A4.2).
/// </summary>
internal static class ChangeableProposals
{
    /// <summary>
    /// The proposal of the team space; refused to someone who does not belong to it, with <see cref="ProposalNotFoundException"/>
    /// when it holds none, then to a reader of its API; refused first to who is no reviewer (<see cref="IUserAuthorization.RequireReviewer"/>): an agent, whatever the rights of its person (A6.8), or a personal token without the permission « Proposition » (A6.1).
    /// </summary>
    internal static async Task<DomainProposal> ToChangeAsync(this IProposalAccess access, ProposalId id, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        return await access.FindToChangeAsync(id, teamSpace, cancellationToken) ?? throw new ProposalNotFoundException(id);
    }

    /// <summary>That proposal, refused to the same people; none when the team space holds none.</summary>
    internal static async Task<DomainProposal?> FindToChangeAsync(this IProposalAccess access, ProposalId id, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var user = access.User();
        user.RequireTeamMember(teamSpace);
        user.RequireReviewer();
        if (await access.Proposals().FindAsync(id, teamSpace, cancellationToken) is not { } proposal)
        {
            return null;
        }

        user.RequireChange(teamSpace, proposal.Api().Name);
        return proposal;
    }

    /// <summary>That proposal, to accept, correct, approve or send as a pull request: refused as well once no team owns its API (A4.2).</summary>
    internal static async Task<DomainProposal> ToTakeFurtherAsync(this IProposalAccess access, ProposalId id, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var proposal = await access.ToChangeAsync(id, teamSpace, cancellationToken);
        var api = proposal.Api().Name;
        return (await access.UnownedAsync(cancellationToken)).Contains(api) ? throw new ApiWithoutOwnerException(api, OwnerKnowledge.Known) : proposal;
    }
}
