namespace Foundry.Domain.Design;

/// <summary>
/// What a written step sends and expects: each parameter's value as written, by name (<c>orderId</c> →
/// <c>$steps.createOrder.outputs.orderId</c>), and its outputs and success criteria.
/// </summary>
public sealed record WrittenExchange
{
    public WrittenExchange(IEnumerable<KeyValuePair<string, string>> parameters, WrittenResults results)
    {
        Parameters = new OrderedDictionary<string, string>(parameters);
        Results = results;
    }

    /// <summary>The parameters, by name, in the order written.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public WrittenResults Results { get; }

    public bool Equals(WrittenExchange? other) =>
        other is not null && Results.Equals(other.Results) && SameParameters(other);

    public override int GetHashCode() =>
        Parameters.Aggregate(0, (sum, pair) => unchecked(sum + HashCode.Combine(pair.Key, pair.Value))) ^ Results.GetHashCode();

    private bool SameParameters(WrittenExchange other) =>
        Parameters.Count == other.Parameters.Count
        && Parameters.All(pair => other.Parameters.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
