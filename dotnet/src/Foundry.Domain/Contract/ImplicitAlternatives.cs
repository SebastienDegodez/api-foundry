namespace Foundry.Domain.Contract;

/// <summary>
/// A schema referenced alone where the other shape offers alternatives (E1.14): <c>$ref: Order</c> compared with
/// <c>oneOf: [Order, Customer]</c> is the alternative <c>Order</c>, so wrapping a schema in a <c>oneOf</c> adds an
/// alternative and removes nothing. Its facts move to the place of that alternative; the facts of its owner (the
/// property, its required flag) stay.
/// </summary>
internal sealed class ImplicitAlternatives(ShapeFacts other)
{
    /// <summary>The kinds that type a schema.</summary>
    private static readonly HashSet<FacetKind> Types = [FacetKind.Type, FacetKind.Typed, FacetKind.Nullable];

    /// <summary>
    /// These facts, each schema referenced alone moved to its alternative; its type also stays where the other shape
    /// types the schema offering it the same way.
    /// </summary>
    public ShapeFacts Aligned(ShapeFacts facts)
    {
        var moves = Moves(facts);
        var others = other.Values.ToHashSet();
        return moves.Count == 0
            ? facts
            : new ShapeFacts(facts.Values.SelectMany(fact => Moved(fact, moves, others)).Concat(moves.Values));
    }

    /// <summary>Where each schema referenced alone moves: from its place to the alternative the other shape offers there under its name.</summary>
    private OrderedDictionary<FactPlace, ShapeFact> Moves(ShapeFacts facts)
    {
        var offering = facts.Values.Where(IsAlternative).Select(fact => fact.Place.Offering()).ToHashSet();
        var offered = other.Values.Where(IsAlternative).ToLookup(fact => fact.Place.Offering());
        var moves = new OrderedDictionary<FactPlace, ShapeFact>();
        foreach (var named in facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Named && !offering.Contains(fact.Place)))
        {
            Move(moves, named, offered);
        }

        return moves;
    }

    private static void Move(OrderedDictionary<FactPlace, ShapeFact> moves, ShapeFact named, ILookup<FactPlace, ShapeFact> offered)
    {
        var alternative = offered[named.Place].FirstOrDefault(offer => offer.Facet.Value == named.Facet.Value);
        if (alternative is null || named.Place.Enclosing().Any(moves.ContainsKey))
        {
            return;
        }

        moves[named.Place] = alternative;
    }

    private static bool IsAlternative(ShapeFact fact) => fact.Facet.Kind == FacetKind.Alternative;

    /// <summary>
    /// A fact of a schema that moves, at its new place, and where it was too when it types the schema offering the
    /// alternatives alike; any other as it is.
    /// </summary>
    private static IEnumerable<ShapeFact> Moved(ShapeFact fact, OrderedDictionary<FactPlace, ShapeFact> moves, HashSet<ShapeFact> others)
    {
        yield return Relocated(fact, moves);
        if (Types.Contains(fact.Facet.Kind) && moves.ContainsKey(fact.Place) && others.Contains(fact))
        {
            yield return fact;
        }
    }

    private static ShapeFact Relocated(ShapeFact fact, OrderedDictionary<FactPlace, ShapeFact> moves)
    {
        var from = fact.Place.Enclosing().FirstOrDefault(moves.ContainsKey);
        var moving = from is not null && (!from.Equals(fact.Place) || fact.Facet.Kind.OfTheSchema);
        return moving ? new ShapeFact(fact.Place.Relocated(from!, moves[from!].Place), fact.Facet) : fact;
    }
}
