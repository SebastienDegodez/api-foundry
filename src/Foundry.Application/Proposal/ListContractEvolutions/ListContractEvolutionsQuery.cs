using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the evolutions the agents propose for the contracts of the APIs of this team space (FR-204).</summary>
public sealed record ListContractEvolutionsQuery(TeamSpaceId TeamSpaceId);
