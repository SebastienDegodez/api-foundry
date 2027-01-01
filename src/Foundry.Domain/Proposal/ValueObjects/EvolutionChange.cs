namespace Foundry.Domain.Proposal;

/// <summary>One change an evolution proposes: what the agent wrote, and how it reads in the contract it was written for.</summary>
public sealed record EvolutionChange(ContractEdit Edit, ChangedPassage Passage);
