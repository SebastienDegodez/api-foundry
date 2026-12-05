namespace Foundry.Domain.Contract;

/// <summary>
/// What a link calls: the <c>operationId</c> of the operation it leads to and the runtime expression of each of its
/// parameters.
/// </summary>
public sealed record LinkCall
{
    public LinkCall(string operation, IEnumerable<KeyValuePair<string, string>> parameters)
    {
        Operation = operation;
        Parameters = new OrderedDictionary<string, string>(parameters);
    }

    public string Operation { get; }

    /// <summary>The runtime expression of each parameter, by name; their order does not matter.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public bool Equals(LinkCall? other) => other is not null && Operation == other.Operation && Parameters.Count == other.Parameters.Count && Parameters.All(pair => other.Parameters.TryGetValue(pair.Key, out var value) && value == pair.Value);

    /// <summary>Order-independent, like <see cref="Equals(LinkCall?)"/> (Java <c>Map.equals</c>).</summary>
    public override int GetHashCode() => HashCode.Combine(Operation, Parameters.Aggregate(0, (hash, pair) => hash ^ HashCode.Combine(pair.Key, pair.Value)));
}
