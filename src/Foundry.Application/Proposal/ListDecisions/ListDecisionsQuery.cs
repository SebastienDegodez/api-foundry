using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the decision journal of a team space, filtered on one proposal when one is given (E1.13, PRD §11 Audit).
/// </summary>
public sealed record ListDecisionsQuery(TeamSpaceId TeamSpaceId, ProposalId? ProposalId)
{
    /// <summary>The whole journal of the team space.</summary>
    public static ListDecisionsQuery Of(TeamSpaceId teamSpaceId) => new(teamSpaceId, null);

    /// <summary>The journal of the team space, filtered on that proposal.</summary>
    public static ListDecisionsQuery On(TeamSpaceId teamSpaceId, ProposalId proposalId) => new(teamSpaceId, proposalId);
}
