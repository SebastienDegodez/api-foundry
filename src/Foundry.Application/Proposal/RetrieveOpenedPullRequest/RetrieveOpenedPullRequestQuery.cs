using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request a person opened for a proposal of a team space, as journaled (E1.5, E1.13).</summary>
public sealed record RetrieveOpenedPullRequestQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
