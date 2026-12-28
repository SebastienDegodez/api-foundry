namespace Foundry.Domain.ContractScores;

/// <summary>What the grid tells of a contract: its score, and what to do with it.</summary>
public sealed record ContractAppraisal(ContractScore Score, ContractAdvice Advice)
{
    /// <summary>The same score, that also tells what is too heavy for an agent.</summary>
    internal ContractAppraisal Alerting(IReadOnlyList<Overload> overloads) => this with { Advice = Advice with { Overloads = overloads } };
}

/// <summary>What to correct in a contract: what earns points, what brings the most first; and, apart, what is too heavy for an agent.</summary>
public sealed record ContractAdvice(IReadOnlyList<Improvement> Improvements, IReadOnlyList<Overload> Overloads);
