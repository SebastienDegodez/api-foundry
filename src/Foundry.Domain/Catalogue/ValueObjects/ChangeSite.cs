namespace Foundry.Domain.Catalogue;

/// <summary>A change of an operation: where it sits and what changed.</summary>
public sealed record ChangeSite(ChangePlace Place, ChangeFacet Facet)
{
    /// <summary>Whether it sits in this part (<c>request</c> or a response status).</summary>
    internal bool IsIn(string part) => Place.IsIn(part);

    /// <summary>Whether what changed is of this kind (<c>property</c>, <c>operation</c>).</summary>
    internal bool IsOfKind(string kind) => Facet.IsOfKind(kind);

    /// <summary>Where it sits in its part.</summary>
    internal IReadOnlyList<string> Location() => Place.Location;

    /// <summary>The same, without its value nor the alternatives on its way that are <paramref name="hidden"/>.</summary>
    internal ChangeSite Without(Predicate<string> hidden) => new(Place.Without(hidden), Facet.Without(hidden));

    /// <summary>What identifies it: its part, its location, its kind and its value.</summary>
    internal IEnumerable<string> Fingerprint() => [.. Place.Fingerprint(), .. Facet.Fingerprint()];
}
