using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operations a session calls, in order, a repeated call one step.</summary>
public sealed record OperationSequence
{
    public OperationSequence(IEnumerable<OperationKey> operations) => Operations = [.. operations];

    public IReadOnlyList<OperationKey> Operations { get; }

    public OperationKey First() => Operations[0];

    public bool Equals(OperationSequence? other) => other is not null && Operations.SequenceEqual(other.Operations);

    public override int GetHashCode() => Operations.Aggregate(0, HashCode.Combine);
}
