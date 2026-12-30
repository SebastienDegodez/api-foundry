namespace Foundry.Domain.Contract;

/// <summary>
/// What names each type of a GraphQL schema, in either of two versions of it: the operations and the types that lead to it. A type
/// changes for whoever calls an operation that leads to it, however far.
/// </summary>
internal sealed class SchemaLinks
{
    /// <summary>The most names followed for one comparison: many times those of the largest schemas published.</summary>
    internal const int Most = 10_000_000;

    private readonly ILookup<FactPlace, FactPlace> naming;
    private int followed;

    private SchemaLinks(ILookup<FactPlace, FactPlace> naming) => this.naming = naming;

    public static SchemaLinks Of(ShapeFacts current, ShapeFacts proposed) => new(
        current.Values.Concat(proposed.Values)
            .Where(fact => fact.Facet.Kind == FacetKind.Named)
            .Select(fact => (Named: FactPlace.OfType(fact.Facet.Value), By: fact.Place.Whole()))
            .Distinct()
            .ToLookup(link => link.Named, link => link.By));

    /// <summary>This type with the operations that lead to it, by name; refused beyond the names followed for one comparison.</summary>
    public ReachedType Reached(FactPlace type)
    {
        HashSet<FactPlace> seen = [type];
        var next = new Queue<FactPlace>(seen);
        while (next.TryDequeue(out var named))
        {
            Follow([.. naming[named]], seen, next);
        }

        return new ReachedType(type.Operation, [.. seen.Where(place => !place.IsOfAType()).Select(place => place.Operation).Order(StringComparer.Ordinal)]);
    }

    private void Follow(IReadOnlyCollection<FactPlace> by, HashSet<FactPlace> seen, Queue<FactPlace> next)
    {
        followed += by.Count;
        if (followed > Most)
        {
            throw new SchemaTooWovenException();
        }

        by.Where(seen.Add).ToList().ForEach(next.Enqueue);
    }
}
