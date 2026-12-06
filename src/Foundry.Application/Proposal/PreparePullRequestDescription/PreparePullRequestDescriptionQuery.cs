using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: describe the pull request that will carry a proposal, in its team space's language (E1.10, E1.21). The
/// person's own language is not an input.
/// </summary>
public sealed record PreparePullRequestDescriptionQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
