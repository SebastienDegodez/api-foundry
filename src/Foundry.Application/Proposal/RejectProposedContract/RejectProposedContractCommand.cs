using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person of the team space rejects a proposed contract, with a reason or none (FR-107, E1.13).</summary>
public sealed record RejectProposedContractCommand(TeamSpaceId TeamSpaceId, ProposedContractId Id, Reviewer Reviewer, DecisionReason Reason);
