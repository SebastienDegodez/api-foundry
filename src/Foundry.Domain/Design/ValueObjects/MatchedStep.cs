using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A step matched by a step pattern: the operation of the pattern and the values of its named captures
/// (<c>status: PAID</c>), in pattern order.
/// </summary>
public sealed record MatchedStep
{
    public MatchedStep(OperationKey operation, IEnumerable<KeyValuePair<string, string>> captures)
    {
        Operation = operation;
        Captures = new OrderedDictionary<string, string>(captures);
    }

    public OperationKey Operation { get; }

    /// <summary>The named captures, in pattern order.</summary>
    public IReadOnlyDictionary<string, string> Captures { get; }

    public bool Equals(MatchedStep? other) =>
        other is not null && Operation.Equals(other.Operation) && SameCaptures(other);

    public override int GetHashCode() => Captures.Aggregate(0, (sum, pair) => unchecked(sum + HashCode.Combine(pair.Key, pair.Value))) ^ Operation.GetHashCode();

    private bool SameCaptures(MatchedStep other) =>
        Captures.Count == other.Captures.Count
        && Captures.All(pair => other.Captures.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
