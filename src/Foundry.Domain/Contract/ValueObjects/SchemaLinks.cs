namespace Foundry.Domain.Contract;

/// <summary>
/// What names each type of a GraphQL schema or of a gRPC service, in either of two versions of it: the operations and the types that lead to it. A type
/// changes for whoever calls an operation that leads to it, however far.
/// </summary>
internal sealed class SchemaLinks
{
    /// <summary>The most names followed for one comparison: many times those of the largest schemas published.</summary>
    internal const int Most = 10_000_000;

    private readonly ILookup<string, string> naming;
    private int followed;

    private SchemaLinks(ILookup<string, string> naming) => this.naming = naming;

    public static SchemaLinks Of(ShapeFacts current, ShapeFacts proposed) => new(
        current.Values.Concat(proposed.Values)
            .Where(fact => fact.Facet.Kind == FacetKind.Named)
            .Select(fact => (Named: fact.Facet.Value, By: fact.Place.Operation))
            .Distinct()
            .ToLookup(link => link.Named, link => link.By));

    /// <summary>This type with the operations that lead to it, by name; refused beyond the names followed for one comparison.</summary>
    public ReachedType Reached(FactPlace type)
    {
        HashSet<string> seen = [type.Operation];
        var next = new Queue<string>(seen);
        while (next.TryDequeue(out var named))
        {
            Follow([.. naming[new FactPlace([named]).TypeName()!]], seen, next);
        }

        return new ReachedType(type.Operation, [.. seen.Where(name => !new FactPlace([name]).IsOfAType()).Order(StringComparer.Ordinal)]);
    }

    private void Follow(IReadOnlyCollection<string> by, HashSet<string> seen, Queue<string> next)
    {
        followed += by.Count;
        if (followed > Most)
        {
            throw new SchemaTooWovenException();
        }

        by.Where(seen.Add).Where(name => new FactPlace([name]).IsOfAType()).ToList().ForEach(next.Enqueue);
    }
}
