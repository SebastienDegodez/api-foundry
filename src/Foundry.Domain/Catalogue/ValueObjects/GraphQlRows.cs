using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The lines a person reads of a GraphQL type or of the arguments of an operation, and how many were left out. The fields of a type are
/// opened in place, as those of a REST body, down to the deepest of three levels that stays within a page; one that is not opened gives
/// the name of its type: a type already crossed, one of several types, or one too deep.
/// </summary>
public sealed record GraphQlRows(ValueList<GraphQlRow> Shown, int LeftOut)
{
    /// <summary>The levels a page opens at most.</summary>
    private const int Levels = 3;

    /// <summary>The lines beyond which a page opens one level less.</summary>
    private const int Comfortable = 200;

    /// <summary>The lines of a single level beyond which the others are left out.</summary>
    private const int Most = 1000;

    /// <summary>The lines of these fields, those of the type <paramref name="holder"/>, or the arguments of an operation when it names none.</summary>
    public static GraphQlRows Of(GraphQlTypes types, ValueList<GraphQlField> fields, string? holder)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(fields);
        var trail = GraphQlTrail.From(holder);
        var opened = Enumerable.Range(0, Levels - 1)
            .Select(less => new GraphQlOpening(types, Levels - less).Rows(fields, trail).Take(Comfortable + 1).ToValueList())
            .FirstOrDefault(rows => rows.Count <= Comfortable);
        return opened is null
            ? new([.. fields.Take(Most).Select(field => new GraphQlRow(trail, field))], Math.Max(0, fields.Count - Most))
            : new(opened, 0);
    }

    /// <summary>The characters a page writes of each.</summary>
    internal IEnumerable<long> Weights(GraphQlTypes types) => Shown.Select(row => row.Weight(types));

    /// <summary>The types whose fields are among these lines.</summary>
    public IEnumerable<string> Opened() => Shown.Select(row => row.Trail.Holder()).OfType<string>().Distinct();
}
