namespace Foundry.Domain.Proposal;

/// <summary>What is kept of an evolution: who filed it, and what it is about.</summary>
public sealed record EvolutionFile(FiledEvolution Filed, EvolutionSubject Subject);
