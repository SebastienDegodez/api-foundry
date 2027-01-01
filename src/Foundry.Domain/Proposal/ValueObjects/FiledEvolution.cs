namespace Foundry.Domain.Proposal;

/// <summary>Who filed an evolution, and when.</summary>
public sealed record FiledEvolution(EvolutionAuthor Author, DateTimeOffset At);
