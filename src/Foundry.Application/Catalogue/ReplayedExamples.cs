using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a replay pull request writes (FR-302): the verified examples of the version in force, as Microcks holds them, to
/// write as examples of the version replayed, and how many verified examples were left out because the new version removes
/// their operation (Q1).
/// </summary>
public sealed record ReplayedExamples(IReadOnlyList<ReplayableExample> Written, int Withdrawn)
{
    /// <summary>The traffic samples it writes beside the verified examples, by operation touched (FR-302); none before any.</summary>
    public IReadOnlyList<TrafficSample> Samples { get; init; } = [];

    /// <summary>Whether it writes no example: then no replay pull request is written.</summary>
    public bool IsEmpty() => Written.Count == 0;

    /// <summary>What the catalogue keeps of them: the examples written by operation and name, and the number left out (NFR-02).</summary>
    public ReplaySelection Selection() => new([.. Written.Select(example => example.ExampleOf())], Withdrawn);
}
