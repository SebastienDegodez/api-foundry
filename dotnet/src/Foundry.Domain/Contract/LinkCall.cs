namespace Foundry.Domain.Contract;

/// <summary>
/// What a link calls: the <c>operationId</c> of the operation it leads to and the runtime expression of each of its
/// parameters, in order.
/// </summary>
public sealed record LinkCall
{
    public LinkCall(string operation, IEnumerable<KeyValuePair<string, string>> parameters)
    {
        Operation = operation;
        Parameters = new OrderedDictionary<string, string>(parameters);
    }

    public string Operation { get; }

    /// <summary>The runtime expression of each parameter, by name, in order.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public bool Equals(LinkCall? other) => other is not null && Operation == other.Operation && Parameters.SequenceEqual(other.Parameters);

    public override int GetHashCode() => Parameters.Aggregate(Operation.GetHashCode(), (hash, pair) => HashCode.Combine(hash, pair.Key, pair.Value));
}
