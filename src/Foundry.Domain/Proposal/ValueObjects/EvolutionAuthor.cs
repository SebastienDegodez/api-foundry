using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Who proposes an evolution of a contract (FR-204, FR-205): an agent, and the team space its person gave it.</summary>
public sealed record EvolutionAuthor(TeamSpaceId Space, ProposingAgent Agent);
