namespace Foundry.Domain.Design;

/// <summary>One divergence listed: where it is, the rule that found it, its tally (E2.9).</summary>
public sealed record ListedDivergence(DivergenceKey Key, DivergenceTally Tally);
