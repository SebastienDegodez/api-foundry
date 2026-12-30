using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Query: what the contracts of the APIs of a team space lack for an agent, that their audit does not tell.</summary>
public sealed record ListAgentFindingsQuery(TeamSpaceId TeamSpaceId);
