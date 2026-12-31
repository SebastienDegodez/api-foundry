namespace Foundry.Domain.Contract;

/// <summary>
/// The places of two shapes Foundry does not compare: a content written in Avro, a part held by another file, a channel whose
/// direction is not said. Whatever either contract says under such a place is left out of the comparison, since the other
/// says it in a way Foundry does not read, and the place is told instead. A place both contracts write whole, the same way
/// and word for word, changes nothing: it is no blind spot.
/// </summary>
internal sealed record BlindSpots
{
    private BlindSpots((ShapeFacts Current, ShapeFacts Proposed) compared, ShapeFacts marks)
    {
        Compared = compared;
        Marks = marks;
    }

    /// <summary>The facts of the current and the proposed shapes Foundry compares.</summary>
    public (ShapeFacts Current, ShapeFacts Proposed) Compared { get; }

    /// <summary>What each blind spot is, one fact a place.</summary>
    private ShapeFacts Marks { get; }

    public static BlindSpots Of(ShapeFacts current, ShapeFacts proposed)
    {
        var before = SpotsOf(current);
        var after = SpotsOf(proposed);
        var blind = MarksOf(current).Concat(MarksOf(proposed))
            .DistinctBy(mark => mark.Place)
            .Where(mark => !WrittenAlike([.. before[mark.Place]], [.. after[mark.Place]]))
            .ToList();
        var places = blind.Select(mark => mark.Place).ToHashSet();
        return new BlindSpots((Seen(current, places), Seen(proposed, places)), new ShapeFacts(blind));
    }

    /// <summary>The blind spots, those a change already holds left out: what is under a message removed is gone with it.</summary>
    public ShapeFacts NotHeldBy(IEnumerable<ContractChange> changes)
    {
        var held = Marks.Values.Count == 0 ? [] : changes.Where(change => change.Fact.Facet.Kind.HoldsItsPlace).Select(change => change.Fact.Place).ToHashSet();
        return new ShapeFacts(Marks.Values.Where(mark => !mark.Place.Enclosing().Any(held.Contains)));
    }

    private static IEnumerable<ShapeFact> MarksOf(ShapeFacts facts) => facts.Values.Where(fact => fact.Facet.Kind.NotCompared);

    /// <summary>The facets, by place, that tell what Foundry does not compare and how it is written.</summary>
    private static ILookup<FactPlace, Facet> SpotsOf(ShapeFacts facts) =>
        facts.Values.Where(fact => fact.Facet.Kind.NotCompared || fact.Facet.Kind == FacetKind.Written).ToLookup(fact => fact.Place, fact => fact.Facet);

    private static bool WrittenAlike(HashSet<Facet> before, HashSet<Facet> after) =>
        before.Any(facet => facet.Kind == FacetKind.Written) && before.SetEquals(after);

    /// <summary>These facts but those of a schema at one of these places, and every fact under it.</summary>
    private static ShapeFacts Seen(ShapeFacts facts, HashSet<FactPlace> blind) =>
        blind.Count == 0 ? facts : new ShapeFacts(facts.Values.Where(fact => !IsUnder(blind, fact)));

    private static bool IsUnder(HashSet<FactPlace> blind, ShapeFact fact) =>
        (fact.Facet.Kind.OfTheSchema && blind.Contains(fact.Place)) || fact.Place.Enclosing().SkipLast(1).Any(blind.Contains);
}
