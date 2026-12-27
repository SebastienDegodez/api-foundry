namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// What the requests of a contract take (E1.18): their parameters and bodies, of an operation, of a path or among the
/// components, and every node they reach through local <c>$ref</c>, from reference to reference. Each target is followed
/// once, so a schema that holds itself ends.
/// </summary>
internal sealed class RequestReach
{
    private static readonly HashSet<string> OperationParts = ["parameters", "requestBody"];
    private static readonly HashSet<string> Components = ["parameters", "requestBodies"];

    private readonly List<(List<string> From, string Target)> references = [];
    private readonly HashSet<string> reached = new(StringComparer.Ordinal);

    /// <summary>The node at this path writes a <c>$ref</c> to this target.</summary>
    public void Refer(List<string> from, string target) => references.Add((from, target));

    /// <summary>Follows the references from the requests, once the whole document is read.</summary>
    public void Follow()
    {
        var targets = references.Select(reference => reference.Target).ToHashSet(StringComparer.Ordinal);
        var next = references
            .SelectMany(reference => JsonPointer.Enclosing(reference.From).Where(targets.Contains).Select(holder => (holder, reference.Target)))
            .ToLookup(link => link.holder, link => link.Target, StringComparer.Ordinal);
        var pending = new Queue<string>(references.Where(reference => IsRequest(reference.From)).Select(reference => reference.Target));
        while (pending.TryDequeue(out var target))
        {
            if (reached.Add(target))
            {
                next[target].ToList().ForEach(pending.Enqueue);
            }
        }
    }

    /// <summary>A request takes the node at this path, written in place or reached by reference.</summary>
    public bool Take(List<string> path) => IsRequest(path) || JsonPointer.Enclosing(path).Any(reached.Contains);

    private static bool IsRequest(List<string> path) => path switch
    {
        ["paths", _, "parameters", ..] => true,
        ["paths", _, var method, var part, ..] => OutlineWalk.IsMethod(method) && OperationParts.Contains(part),
        ["components", var kind, ..] => Components.Contains(kind),
        _ => false,
    };
}
