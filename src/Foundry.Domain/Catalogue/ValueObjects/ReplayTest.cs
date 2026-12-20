using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A request a replay test replayed: which one of which operation, and whether it passed.</summary>
public sealed record ReplayStep(ExampleOfOperation Request, ReplayOutcome Outcome);

/// <summary>What a replay test found for one operation.</summary>
public sealed record ReplayedOperation(OperationKey Operation, OperationReplay Replay);

/// <summary>
/// The last replay test the team's CI launched in Microcks against the mock of a version replayed (FR-302, NFR-03): when it
/// was launched and, for each operation of which it replayed an example or a sample, what it found. Dates and counts only,
/// never the name of a request nor a value (NFR-02).
/// </summary>
public sealed record ReplayTest(DateTimeOffset TestedAt, ValueList<ReplayedOperation> Operations)
{
    /// <summary>The test launched at <paramref name="testedAt"/>, its <paramref name="steps"/> counted by operation and prefix (Q3, Q5).</summary>
    public static ReplayTest Of(DateTimeOffset testedAt, IEnumerable<ReplayStep> steps) => new(testedAt,
        steps.GroupBy(step => step.Request.Operation)
            .Select(operation => new ReplayedOperation(operation.Key, operation.Aggregate(OperationReplay.None,
                (counted, step) => counted.Counting(step.Request.Name, step.Outcome == ReplayOutcome.Passed))))
            .Where(operation => operation.Replay.ReplayedAny())
            .ToValueList());

    /// <summary>What it found for that operation; none when it replayed nothing of it: « pas encore rejoué » (Q2).</summary>
    public OperationReplay? Of(OperationKey operation) => Operations.FirstOrDefault(replayed => replayed.Operation == operation)?.Replay;

    /// <summary>Whether, seen at <paramref name="now"/>, it is older than the threshold, strictly (NFR-03, Q6).</summary>
    public bool IsStaleAt(DateTimeOffset now, StalenessThreshold threshold) => threshold.IsPassedBy(now - TestedAt);
}
