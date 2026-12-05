using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the examples of one operation are designed with: its key and the value resolution of the generation (E1.8).</summary>
internal sealed record ExampleContext(OperationKey Operation, ValueResolution Resolution)
{
    /// <summary>Fresh values for one example, traced on their own.</summary>
    internal ExampleValues Values() => new(Operation, Resolution);
}
