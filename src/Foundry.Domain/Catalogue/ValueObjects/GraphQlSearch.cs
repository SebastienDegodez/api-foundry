using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a search finds the operations of a GraphQL API by (FR-106): the names of their arguments and of the fields
/// they give, named as their page names them (<c>director.name</c>), each found by itself, then the names of their types and their description, by which the
/// operation is found. The names of an API are bounded (<see cref="GraphQlSearchAllowance"/>): a short schema whose operations all give the same long type could
/// ask for millions. The operations share them, one name each in turn, their arguments and the fields of their type before any field these open.
/// </summary>
public sealed class GraphQlSearch(GraphQlTypes types)
{
    /// <summary>The arguments and the fields an operation is found by at most.</summary>
    internal const int MostOfAnOperation = 500;

    private readonly GraphQlRowsOfOperations rows = new(types);
    private readonly GraphQlSearchAllowance allowance = new();

    /// <summary>The names of each of these operations, in their order, each once.</summary>
    public IReadOnlyList<SearchedNames> NamesOf(IReadOnlyList<GraphQlOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        var own = Shared(operations.Select(operation => RowsOf(operation, own: true).Take(MostOfAnOperation)));
        var opened = Shared(operations.Zip(own, (operation, kept) => RowsOf(operation, own: false).Take(MostOfAnOperation - kept.Count)));
        return [.. operations.Zip(own, opened).Select(read => Names(read.First, [.. read.Second, .. read.Third]))];
    }

    private static SearchedNames Names(GraphQlOperation operation, IReadOnlyList<GraphQlRow> read)
    {
        var named = read.Select(row => row.Field).Prepend(operation.Field).Select(field => field.Type().Named()).Distinct().Where(name => !GraphQlTypes.IsBuiltIn(name));
        return new([.. read.Select(row => row.Name()).Distinct()], [.. named, .. operation.Field.Meaning().Words.Said()]);
    }

    private IEnumerable<GraphQlRow> RowsOf(GraphQlOperation operation, bool own) =>
        rows.Of(operation.Field).Where(row => row.IsOwn() == own).DistinctBy(row => (row.Name(), row.Field.Type().Named()));

    /// <summary>What each of these readings keeps, one line each in turn until none has more or the allowance refuses it.</summary>
    private List<IReadOnlyList<GraphQlRow>> Shared(IEnumerable<IEnumerable<GraphQlRow>> asked)
    {
        var readings = asked.Select(lines => new GraphQlSearchReading(lines.GetEnumerator())).ToList();
        var waiting = readings;
        while (waiting.Count > 0)
        {
            waiting = [.. waiting.Where(reading => reading.TakesNext(allowance))];
        }

        return [.. readings.Select(reading => reading.Taken())];
    }
}
