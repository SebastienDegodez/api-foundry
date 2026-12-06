using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person rejects one item of a proposal, with a reason (E1.13).</summary>
public sealed record RejectItemCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ReviewItemKey Key, Reviewer Reviewer, DecisionReason Reason);
