namespace Foundry.Domain.Design;

/// <summary>The choice a person made on one divergence (E2.10).</summary>
public sealed record DivergenceVerdict(DivergenceSubject Subject, DivergenceChoice Choice);
