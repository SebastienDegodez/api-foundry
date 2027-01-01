using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>What an evolution is about: the API in the version the agent read, and what it would change.</summary>
public sealed record EvolutionSubject(ApiIdentity Api, EvolutionRationale Rationale);
