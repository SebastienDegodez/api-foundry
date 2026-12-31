using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The keys of the operations of a service, by the name Microcks files their examples and their tests under: the name itself, but for a
/// GraphQL service, whose names are those of the fields (<c>film</c>), the verb of each operation of that name before it
/// (<c>QUERY film</c>). Microcks keeps the examples of a query and of a mutation of one name together: they read under both.
/// </summary>
internal sealed class MicrocksOperationKeys
{
    /// <summary>The type of a GraphQL service.</summary>
    public const string GraphQl = "GRAPHQL";

    private static readonly HashSet<string> Verbs = new(StringComparer.Ordinal) { "QUERY", "MUTATION" };

    private readonly ILookup<string, OperationKey> keys;

    private MicrocksOperationKeys(IEnumerable<(string Name, string Verb)> operations)
    {
        keys = operations.Distinct().ToLookup(operation => operation.Name, operation => new OperationKey(operation.Verb + " " + operation.Name), StringComparer.Ordinal);
    }

    public static MicrocksOperationKeys Of(JsonTree service) =>
        new(service.Path("type").AsText() == GraphQl
            ? service.Path("operations").Elements().Select(operation => (operation.Path("name").AsText(), operation.Path("method").AsText())).Where(operation => Verbs.Contains(operation.Item2))
            : []);

    public IEnumerable<OperationKey> Named(string name) => keys.Contains(name) ? keys[name] : [new OperationKey(name)];
}
