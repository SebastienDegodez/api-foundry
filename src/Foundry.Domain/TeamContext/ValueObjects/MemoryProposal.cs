namespace Foundry.Domain.TeamContext;

/// <summary>A learned value proposed for promotion (E4.2), with the number of times the team confirmed it.</summary>
public sealed record MemoryProposal(LearnedValue Value, Confirmations Confirmations);
