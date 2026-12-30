using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a search finds the operations of a GraphQL API by (FR-106): the names of their arguments and of the fields
/// they give, named as their page names them (<c>director.name</c>), each found by itself, then the names of their types and their description, by which the
/// operation is found. The names of an API are bounded (<see cref="SearchAllowance"/>), the arguments and the fields of the type of each operation before any
/// field these open.
/// </summary>
public sealed class GraphQlSearch(GraphQlTypes types)
{
    private readonly GraphQlRowsOfOperations rows = new(types);

    /// <summary>The names of each of these operations, in their order, each once.</summary>
    public IReadOnlyList<SearchedNames> NamesOf(IReadOnlyList<GraphQlOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        var read = new SearchAllowance().Shared([.. operations.Select(operation => new SearchedLines(LinesOf(operation, own: true), LinesOf(operation, own: false)))]);
        return [.. operations.Zip(read, Names)];
    }

    private static SearchedNames Names(GraphQlOperation operation, IReadOnlyList<SearchedLine> read)
    {
        var named = read.Select(line => line.Type).Prepend(operation.Field.Type().Named()).Distinct().Where(name => !GraphQlTypes.IsBuiltIn(name));
        return new([.. read.Select(line => line.Name).Distinct()], [.. named, .. operation.Field.Meaning().Words.Said()]);
    }

    private IEnumerable<SearchedLine> LinesOf(GraphQlOperation operation, bool own) =>
        rows.Of(operation.Field).Where(row => row.IsOwn() == own).Select(row => new SearchedLine(row.Name(), row.Field.Type().Named())).Distinct();
}
