using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The traits of one operation, as the security rules read them (E1.18).</summary>
public sealed record OperationTraits
{
    public OperationTraits(IEnumerable<OperationTrait> values)
    {
        Values = new ValueList<OperationTrait>(values.Distinct().Order());
    }

    public ValueList<OperationTrait> Values { get; }

    public static OperationTraits None() => new([]);

    public bool Has(OperationTrait trait) => Values.Contains(trait);
}
