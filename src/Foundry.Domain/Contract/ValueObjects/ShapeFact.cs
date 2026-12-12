namespace Foundry.Domain.Contract;

/// <summary>One fact a consumer of a contract relies on (E1.14): at a place, a facet.</summary>
public sealed record ShapeFact(FactPlace Place, Facet Facet)
{
    private const char Apart = '\u0001';

    /// <summary>Its place, then its facet, apart (FR-301): one line of the canonical text of a shape.</summary>
    public string Canonical() => Place.Canonical() + Apart + Facet.Canonical(Apart);
}
