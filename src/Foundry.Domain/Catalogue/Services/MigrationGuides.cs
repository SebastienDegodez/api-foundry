namespace Foundry.Domain.Catalogue;

/// <summary>
/// The migration guides Foundry proposes (FR-304, FR-410, NFR-02): one for each breaking change of each comparison kept,
/// the verdict of <c>diff.classifier v1</c> as it is, never one for a compatible or risky change; its calls drawn from the
/// first request of a verified example of the operation that illustrates the change, in the order the pass kept them:
/// reviewed by a person and replayed with success in Microcks, never an example the team's rule accepted, never replayed
/// or failed, whatever it holds. Deterministic (Q1).
/// </summary>
public static class MigrationGuides
{
    /// <summary>The guides of these comparisons, the most recent comparison first, in the order of its changes.</summary>
    public static IReadOnlyList<MigrationGuide> ProposedFor(VersionComparisons comparisons, ApiExamples examples, IEnumerable<ExampleCall> requests)
    {
        var verified = examples.All.Where(example => example.Verified()).Select(example => example.Example).ToHashSet();
        List<ExampleCall> calls = [.. requests.Where(request => verified.Contains(request.Example))];
        return [.. comparisons.SelectMany(comparison => comparison.Outcome.Findings.Operations.SelectMany(operation => operation.Changes
            .Where(change => change.IsBreaking())
            .Select(change => Proposed(comparison, new NamedChange(operation.Name, change), calls))))];
    }

    private static MigrationGuide Proposed(VersionComparison comparison, NamedChange change, IReadOnlyList<ExampleCall> calls) =>
        new(new GuideSubject(MigrationGuideId.Of(comparison, change), new GuidedChange(comparison, change)), Illustrated(change, calls));

    /// <summary>The calls of the first verified example of the operation that illustrates the change; none when none does (Q3).</summary>
    private static MigrationCalls? Illustrated(NamedChange change, IReadOnlyList<ExampleCall> calls) =>
        calls.Where(call => call.Example.Operation == change.Operation.Key)
            .Select(call => CallAdaptation.Adapt(change.Operation.Key, change.Change, call.Request) is { } pair ? new MigrationCalls(call.Example.Name, pair) : null)
            .FirstOrDefault(illustrated => illustrated is not null);
}
