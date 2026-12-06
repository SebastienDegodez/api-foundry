namespace Foundry.Domain.Design;

/// <summary>One divergence one call shows: where it is and what the call tells of it.</summary>
internal sealed record Finding(DivergenceKey Key, FindingDetail Detail);
