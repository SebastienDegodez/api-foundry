namespace Foundry.Domain.Contract;

/// <summary>
/// Two versions of a gRPC service, told in the words of the version in force: what bears another name in the version proposed
/// (<see cref="GrpcPairs"/>) is at the place it had, with its new name as a fact of its own, and a type is sent
/// or received as in the version in force, whose clients alone a change may break. The shapes of
/// another kind of API are as they are.
/// </summary>
internal static class GrpcAlignment
{
    internal static (ShapeFacts Current, ShapeFacts Proposed) Of(ShapeFacts current, ShapeFacts proposed)
    {
        if (!current.Values.Any(fact => fact.Facet.Kind == FacetKind.Exchanges))
        {
            return (current, proposed);
        }

        var former = GrpcVersion.Of(current);
        var next = GrpcVersion.Of(proposed);
        var formerOf = GrpcPairs.Of(former, next).FormerOf;
        var types = formerOf.Where(pair => pair.Key.IsAType()).ToList();
        var names = types.ToDictionary(pair => pair.Key.TypeName()!, pair => pair.Value.TypeName()!, StringComparer.Ordinal);
        var after = new ShapeFacts(proposed.Values.Select(fact => Told(fact, formerOf, names)).Concat(formerOf.Where(IsRenamed).Select(Renamed)));
        return GrpcDifferences.Beside(current, after);
    }

    /// <summary>The place, under the closest one that moves; itself when none does.</summary>
    private static FactPlace Moved(FactPlace place, IReadOnlyDictionary<FactPlace, FactPlace> moves) =>
        place.Enclosing().LastOrDefault(moves.ContainsKey) is { } from ? place.Relocated(from, moves[from]) : place;

    private static ShapeFact Told(ShapeFact fact, IReadOnlyDictionary<FactPlace, FactPlace> moves, IReadOnlyDictionary<string, string> names)
    {
        var place = Moved(fact.Place, moves);
        return new ShapeFact(place, fact.Facet.Kind == FacetKind.EnumValue ? new Facet(FacetKind.EnumValue, place.Segments[^1]) : Named(fact.Facet, names));
    }

    /// <summary>The same facet, the type it names under its former name.</summary>
    private static Facet Named(Facet facet, IReadOnlyDictionary<string, string> names)
    {
        if (facet.Kind == FacetKind.Named || facet.Kind == FacetKind.Exchanges)
        {
            return new Facet(facet.Kind, names.GetValueOrDefault(facet.Value, facet.Value));
        }

        return facet.Kind == FacetKind.Typing ? new Facet(facet.Kind, GrpcType.Of(facet.Value).Named(names).Written()) : facet;
    }

    private static bool IsRenamed(KeyValuePair<FactPlace, FactPlace> move) => NewName(move) != NameOf(move.Value);

    private static ShapeFact Renamed(KeyValuePair<FactPlace, FactPlace> move) => new(move.Value, new Facet(FacetKind.Renamed, NewName(move)));

    private static string NewName(KeyValuePair<FactPlace, FactPlace> move) => NameOf(move.Key);

    /// <summary>The name of a type, or of a member of one.</summary>
    private static string NameOf(FactPlace place) => place.IsAType() ? place.TypeName()! : place.Segments[^1];
}
