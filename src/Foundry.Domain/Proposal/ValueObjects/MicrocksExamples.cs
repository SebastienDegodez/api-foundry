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
    public bool Holds(ReviewItemKey example) => Imported.Contains(example);

    /// <summary>
    /// The most recently launched test that replayed this example, passed or failed, whoever launched it (Microcks does not
    /// tell the team's CI from a person); none when no test did.
    /// </summary>
    public LastTest? LastTestOf(ReviewItemKey example) =>
        Tests.SelectMany(run => run.Replays.Where(replay => replay.Example == example).Select(replay => new LastTest(replay.Outcome, run.At)))
            .MaxBy(test => test.At);

    /// <summary>Where this example stands in this version: imported, with its last test, or not imported.</summary>
    public ExampleInMicrocks StateOf(ReviewItemKey example) =>
        Holds(example) ? ExampleInMicrocks.ImportedWith(LastTestOf(example)) : ExampleInMicrocks.NotImported;
}
