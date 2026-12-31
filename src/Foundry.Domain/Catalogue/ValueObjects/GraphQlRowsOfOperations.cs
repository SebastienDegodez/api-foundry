namespace Foundry.Domain.Catalogue;

/// <summary>The lines of the arguments and of the result of each operation of a GraphQL API, those of a type read once: many operations give the same one.</summary>
internal sealed class GraphQlRowsOfOperations(GraphQlTypes types)
{
    private readonly Dictionary<string, GraphQlRows> read = new(StringComparer.Ordinal);

    /// <summary>The lines of its arguments, then those of its type, or of each of the types it gives one of; read one type after another, so that who asks for a few never waits for all.</summary>
    internal IEnumerable<GraphQlRow> Of(GraphQlField operation) =>
        GraphQlRows.Of(types, operation.Arguments(), null).Shown.Concat(Given(operation).SelectMany(type => Of(type).Shown));

    /// <summary>The types to read what this operation gives, as many as its page offers at most; none for a value.</summary>
    private IEnumerable<GraphQlType> Given(GraphQlField operation) =>
        (types.Of(operation)?.Readable() ?? []).Take(GraphQlTypeReadings.Most).Select(types.Named).OfType<GraphQlType>();

    private GraphQlRows Of(GraphQlType type)
    {
        if (!read.TryGetValue(type.Name(), out var rows))
        {
            rows = GraphQlRows.Of(types, type.Fields(), type.Name());
            read[type.Name()] = rows;
        }

        return rows;
    }
}
