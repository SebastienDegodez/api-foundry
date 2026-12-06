using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The partitions of the fields of one call, in the order the contract declares them (E2.16): two calls of the same
/// partitions fall in the same class.
/// </summary>
internal sealed record FieldPartitions
{
    internal FieldPartitions(IEnumerable<FieldPartition> partitions)
    {
        Partitions = [.. partitions];
    }

    internal ValueList<FieldPartition> Partitions { get; }
}
