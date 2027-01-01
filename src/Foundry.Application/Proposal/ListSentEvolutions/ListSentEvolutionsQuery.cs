using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: what became of the evolutions the agents of this team space proposed to other teams (FR-204).</summary>
public sealed record ListSentEvolutionsQuery(TeamSpaceId TeamSpaceId);
