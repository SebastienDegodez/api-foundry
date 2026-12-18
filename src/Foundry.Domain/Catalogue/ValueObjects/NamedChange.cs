using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A change of a comparison with the operation it changes, named by its <c>operationId</c> when it has one (FR-301, FR-304).</summary>
public sealed record NamedChange(OperationName Operation, OperationChange Change)
{
    /// <summary>The verb and path of the operation it changes.</summary>
    internal OperationKey Key() => Operation.Key;

    /// <summary>What identifies it: its operation and its change.</summary>
    internal IEnumerable<string> Fingerprint() => [Key().Value, .. Change.Fingerprint()];
}
