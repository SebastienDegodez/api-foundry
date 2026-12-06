using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Whether a step's example is reused or designed, and the values it takes from the earlier steps.</summary>
public sealed record ExampleProvenance
{
    public ExampleProvenance(ExampleReuse reuse, IEnumerable<PropagatedValue> values)
    {
        Reuse = reuse;
        Values = values.ToValueList();
    }

    public ExampleReuse Reuse { get; }

    /// <summary>Compared by content, as Java's <c>List.equals</c>.</summary>
    public ValueList<PropagatedValue> Values { get; }
}
