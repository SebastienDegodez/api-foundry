namespace Foundry.Domain.Contract;

/// <summary>
/// The facts of one version of a gRPC service, looked up by place: its methods, then the messages and the enumerations they use, each with
/// its members, the fields of the ones and the values of the others.
/// </summary>
internal sealed class GrpcElements
{
    private readonly ILookup<FactPlace, Facet> facets;
    private readonly ILookup<FactPlace, FactPlace> members;

    internal GrpcElements(ShapeFacts facts)
    {
        facets = facts.Values.ToLookup(fact => fact.Place, fact => fact.Facet);
        members = facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Field || fact.Facet.Kind == FacetKind.EnumValue).ToLookup(fact => fact.Place.Holding(), fact => fact.Place);
    }

    /// <summary>The messages and the enumerations described, one place each: among what the client receives, or what it only sends.</summary>
    internal IEnumerable<FactPlace> Types() => PlacesOf(FacetKind.Described);

    /// <summary>The places where a method takes or gives a message.</summary>
    internal IEnumerable<FactPlace> Exchanges() => PlacesOf(FacetKind.Exchanges);

    /// <summary>The names of the types, described or only named.</summary>
    internal IEnumerable<string> Names() =>
        Types().Select(type => type.TypeName()!).Concat(facets.SelectMany(at => at).Where(facet => facet.Kind == FacetKind.Named).Select(facet => facet.Value));

    /// <summary>The fields of a message, or the values of an enumeration.</summary>
    internal IReadOnlyList<FactPlace> MembersOf(FactPlace type) => [.. members[type]];

    /// <summary>What a fact of this kind says there; none when there is none.</summary>
    internal string? ValueAt(FactPlace place, FacetKind kind) => ValuesAt(place, kind).FirstOrDefault();

    internal IEnumerable<string> ValuesAt(FactPlace place, FacetKind kind) => facets[place].Where(facet => facet.Kind == kind).Select(facet => facet.Value);

    internal bool Hold(FactPlace place, FacetKind kind) => ValueAt(place, kind) is not null;

    private IEnumerable<FactPlace> PlacesOf(FacetKind kind) => facets.Where(at => at.Any(facet => facet.Kind == kind)).Select(at => at.Key);
}
