using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person of the team that owns the API rejects an evolution of its contract, with a reason or none (FR-204).</summary>
public sealed record RejectContractEvolutionCommand(TeamSpaceId TeamSpaceId, EvolutionId Id, Reviewer Reviewer, DecisionReason Reason);
