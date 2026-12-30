using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The operations of a GraphQL API as the last pass kept them: what Foundry could read of its schema, each query and modification Microcks
/// serves, and the names of the subscriptions, which Microcks does not simulate.
/// </summary>
public sealed record GraphQlOperationsViewModel(
    ApiIdentity Api, GraphQlReading Reading, IReadOnlyList<GraphQlOperationLineViewModel> Operations, IReadOnlyList<string> Subscriptions);

/// <summary>An operation Microcks serves, as the page of the API names it (<c>QUERY film</c>), and what the schema says of it, none when it says nothing.</summary>
public sealed record GraphQlOperationLineViewModel(string Operation, string? Description, bool Deprecated)
{
    internal static GraphQlOperationLineViewModel Of(string key, GraphQlOperation? described) =>
        new(key, described?.Field.Meaning().Words.Description, described?.Field.IsDeprecated() is true);
}
