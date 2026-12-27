namespace Foundry.Domain.ContractScores;

/// <summary>What the grid tells of a contract: its score, and how to improve it, what brings the most points first.</summary>
public sealed record ContractAppraisal(ContractScore Score, IReadOnlyList<Improvement> Improvements);
