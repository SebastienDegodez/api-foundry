namespace Foundry.Domain.Design;

/// <summary>The value one call gave a field its contract declares, if it gave one (E2.16).</summary>
internal sealed record FieldReading(ObservedField Field, ExampleValue? Value)
{
    internal FieldPartition Partition() => Field.PartitionOf(Value);

    internal bool IsOutside() => Partition().IsOutside();
}
