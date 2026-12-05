namespace Foundry.Domain.Design;

/// <summary>A designed value as JSON text and the partition it falls in: valid, or invalid (E1.12).</summary>
public sealed record PartitionedValue(ExampleValue Value, bool Valid);
