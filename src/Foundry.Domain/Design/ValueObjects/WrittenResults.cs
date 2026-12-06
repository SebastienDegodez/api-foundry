namespace Foundry.Domain.Design;

/// <summary>
/// The outputs of a written step, by name, each a runtime expression (<c>orderId</c> → <c>$response.body#/id</c>), and
/// the conditions of its success criteria, as written.
/// </summary>
public sealed record WrittenResults
{
    public WrittenResults(IEnumerable<KeyValuePair<string, string>> outputs, IEnumerable<string> criteria)
    {
        Outputs = new OrderedDictionary<string, string>(outputs);
        Criteria = [.. criteria];
    }

    /// <summary>The outputs, by name, in the order written.</summary>
    public IReadOnlyDictionary<string, string> Outputs { get; }

    public IReadOnlyList<string> Criteria { get; }

    public bool Equals(WrittenResults? other) =>
        other is not null && Criteria.SequenceEqual(other.Criteria) && SameOutputs(other);

    public override int GetHashCode() =>
        Criteria.Aggregate(Outputs.Aggregate(0, (sum, pair) => unchecked(sum + HashCode.Combine(pair.Key, pair.Value))), HashCode.Combine);

    private bool SameOutputs(WrittenResults other) =>
        Outputs.Count == other.Outputs.Count
        && Outputs.All(pair => other.Outputs.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
