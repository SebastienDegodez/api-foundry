using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: whether the team space allows the automatic merge of its pull requests, and where the one of this proposal
/// stands (E4.3).
/// </summary>
public sealed record RetrieveAutomaticMergeQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
