namespace Foundry.Domain.Catalogue;

/// <summary>
/// The distinct contract / traffic divergences of an API (FR-102, EP-001-S10): breaking and non-breaking, and how many of
/// them its team accepted, which stay counted.
/// </summary>
public sealed record DivergenceCounts(ImpactCounts Found, int Accepted)
{
    public DivergenceCounts(int breaking, int nonBreaking, int accepted)
        : this(new ImpactCounts(breaking, nonBreaking), accepted)
    {
    }

    public int Breaking => Found.Breaking;

    public int NonBreaking => Found.NonBreaking;

    /// <summary>Whether at least one of them is not accepted.</summary>
    internal bool AnyUnaccepted() => Found.Total() > Accepted;
}
