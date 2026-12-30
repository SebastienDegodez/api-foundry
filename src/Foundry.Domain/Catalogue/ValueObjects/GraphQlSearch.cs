using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a search finds the operations of a GraphQL API by, one operation after another (FR-106): the names of their arguments and of the fields
/// they give, named as their page names them (<c>director.name</c>), each found by itself, then the names of their types and their description, by which the
/// operation is found. The names of an API are bounded: a short schema whose operations all give the same long type could ask for
/// millions; an operation read once none is left is found by its name, its type and its description alone.
/// </summary>
public sealed class GraphQlSearch(GraphQlTypes types)
{
    /// <summary>The arguments and the fields an operation is found by at most.</summary>
    internal const int MostOfAnOperation = 500;

    /// <summary>The arguments and the fields the operations of an API are found by at most.</summary>
    internal const int MostOfAnApi = 50_000;

    private readonly GraphQlRowsOfOperations rows = new(types);
    private readonly GraphQlAllowance allowance = new(MostOfAnApi);

    /// <summary>The names of this operation, each once.</summary>
    public SearchedNames NamesOf(GraphQlOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var read = Read(operation.Field);
        var named = read.Select(row => row.Field).Prepend(operation.Field).Select(field => field.Type().Named()).Distinct().Where(name => !GraphQlTypes.IsBuiltIn(name));
        return new([.. read.Select(row => row.Name()).Distinct()], [.. named, .. operation.Field.Meaning().Words.Said()]);
    }

    private List<GraphQlRow> Read(GraphQlField operation) =>
        allowance.IsExceeded() ? [] : [.. rows.Of(operation).Take(MostOfAnOperation).TakeWhile(_ => allowance.Takes())];
}
