using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The traits of one operation, as the security rules (E1.18) and the expected errors (E1.9) read them.</summary>
public sealed record OperationTraits
{
    public OperationTraits(IEnumerable<OperationTrait> values)
    {
        Values = new ValueList<OperationTrait>(values.Distinct().Order());
    }

    public ValueList<OperationTrait> Values { get; }

    public static OperationTraits None() => new([]);

    public bool Has(OperationTrait trait) => Values.Contains(trait);

    /// <summary>The statuses of the client errors these traits make expected, in status order (E1.9).</summary>
    public IEnumerable<string> ExpectedErrors() => ExpectedError.All.Where(error => Has(error.Trait)).Select(error => error.Status);
}
