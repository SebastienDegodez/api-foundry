using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The schema of a GraphQL API: the types a call starts from, and all its types.</summary>
public sealed record GraphQlSchema(ValueList<GraphQlRoot> Roots, GraphQlTypes Types)
{
    /// <summary>The operations Microcks serves, those of the queries first when the schema gives them first; no subscription.</summary>
    public IEnumerable<GraphQlOperation> Operations() => Roots.Where(root => root.IsServed()).SelectMany(OperationsOf);

    /// <summary>The names of the subscriptions, which Microcks does not simulate.</summary>
    public IEnumerable<string> Subscriptions() => Roots.Where(root => !root.IsServed()).SelectMany(OperationsOf).Select(operation => operation.Field.Name());

    /// <summary>The operation of that key; none when the schema describes none.</summary>
    public GraphQlOperation? Named(string key) => Operations().FirstOrDefault(operation => operation.Key() == key);

    private IEnumerable<GraphQlOperation> OperationsOf(GraphQlRoot root) =>
        (Types.Named(root.Type)?.Fields() ?? []).Select(field => new GraphQlOperation(root.Verb, field));
}
