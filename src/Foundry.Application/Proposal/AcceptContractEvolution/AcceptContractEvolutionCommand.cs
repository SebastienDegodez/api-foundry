using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person of the team that owns the API accepts an evolution of its contract, which opens its pull request (FR-204).</summary>
public sealed record AcceptContractEvolutionCommand(TeamSpaceId TeamSpaceId, EvolutionId Id, Reviewer Reviewer);
