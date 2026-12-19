using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The traffic samples a replay writes beside the verified examples (FR-302): when the pass took them, and the samples of
/// each operation the version proposed touches; none before any. Names and numbers only (NFR-02).
/// </summary>
public sealed record SampledTraffic(DateTimeOffset? SampledAt, ValueList<SampledOperation> Operations)
{
    /// <summary>No sample taken.</summary>
    public static SampledTraffic None { get; } = new(null, []);

    /// <summary>The samples of that operation; none when it was not sampled.</summary>
    public SampledOperation? Of(OperationKey operation) => Operations.FirstOrDefault(sampled => sampled.Operation == operation);

    /// <summary>The examples every sample writes, by operation and name.</summary>
    public IEnumerable<ExampleOfOperation> Examples() => Operations.SelectMany(operation => operation.Examples());
}
