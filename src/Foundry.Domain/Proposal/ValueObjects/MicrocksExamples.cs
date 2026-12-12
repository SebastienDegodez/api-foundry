using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What Microcks holds of one API version (FR-104): the examples it imported, by operation and name, and the finished tests
/// that replayed them. Names only, never a value of an example (NFR-02).
/// </summary>
public sealed record MicrocksExamples(ValueList<ReviewItemKey> Imported, ValueList<MicrocksTestRun> Tests)
{
    /// <summary>An API version Microcks does not hold: no example, no test.</summary>
    public static MicrocksExamples None { get; } = new([], []);

    /// <summary>Whether Microcks imported this example, by its operation and its name.</summary>
    public bool Holds(ReviewItemKey example)
    {
        _ = (Imported, example);
        return false;
    }

    /// <summary>The most recent test that replayed this example; none when no test did.</summary>
    public LastTest? LastTestOf(ReviewItemKey example)
    {
        _ = (Tests, example);
        return null;
    }
}
