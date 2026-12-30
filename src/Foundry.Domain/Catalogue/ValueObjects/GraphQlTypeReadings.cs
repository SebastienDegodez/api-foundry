using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The types a person chooses among to read what an operation gives or takes, first-class collection: those asked, then each one their
/// lines name without opening it, each once, so that every type is read and the page stays finite. How many were left out follows.
/// </summary>
public sealed record GraphQlTypeReadings(ValueList<GraphQlTypeReading> Types, int LeftOut)
{
    /// <summary>The types a page offers at most.</summary>
    internal const int Most = 20;

    /// <summary>What an operation gives: its type, or each of the types it is one of; none for a value.</summary>
    internal static GraphQlTypeReadings OfResult(GraphQlTypes types, GraphQlField operation) =>
        types.Of(operation) is { } type && !type.IsLeaf() ? new GraphQlTypeWalk(types, []).From(type.Readable(), Most) : new([], 0);

    /// <summary>The input types the lines of the arguments name without opening them.</summary>
    internal static GraphQlTypeReadings Beside(GraphQlTypes types, GraphQlRows arguments)
    {
        var walk = new GraphQlTypeWalk(types, [.. arguments.Opened()]);
        return walk.From(walk.StillToRead(arguments), Most);
    }

    /// <summary>The characters a page writes of the description of each type, then of each of its lines.</summary>
    internal IEnumerable<long> Weights(GraphQlTypes types) => Types.SelectMany(reading => reading.Rows.Weights(types).Prepend(reading.Type.Description()?.Length ?? 0));
}
