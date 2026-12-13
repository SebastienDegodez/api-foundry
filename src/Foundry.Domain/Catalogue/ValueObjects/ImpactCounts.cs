namespace Foundry.Domain.Catalogue;

/// <summary>The distinct contract / traffic divergences of an API by impact, breaking and non-breaking (FR-102, EP-001-S10).</summary>
public sealed record ImpactCounts(int Breaking, int NonBreaking)
{
    internal int Total() => Breaking + NonBreaking;
}
