using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Where a value field sits: its operation, and its path in the example.</summary>
public sealed record FieldAddress(OperationKey Operation, ValuePath Path)
{
    /// <summary>The address of a property of this object field.</summary>
    internal FieldAddress Property(string property) => new(Operation, Path.Property(property));

    /// <summary>The address of an element of this array field.</summary>
    internal FieldAddress Element(int index) => new(Operation, Path.Element(index));
}
