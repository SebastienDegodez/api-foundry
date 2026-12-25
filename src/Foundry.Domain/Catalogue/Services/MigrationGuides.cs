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
        List<VerifiedCall> calls = [.. requests.Join(examples.All.Where(example => example.Verified()), request => request.Example, example => example.Example,
            (request, example) => new VerifiedCall(request, ValuesOf(example)))];
        return [.. comparisons.SelectMany(comparison => comparison.BreakingChanges().Select(change => Proposed(comparison, change, calls)))];
    }

    /// <summary>Where the values of the request of an example come from: no origin unless they are those of its one delivery.</summary>
    private static GuideValues ValuesOf(DeliveredApiExample delivered) => new(delivered.Observed(), delivered.OriginsHeld());

    private static MigrationGuide Proposed(VersionComparison comparison, NamedChange change, IReadOnlyList<VerifiedCall> calls) =>
        new(new GuideSubject(MigrationGuideId.Of(comparison, change), new GuidedChange(comparison, change)), Illustrated(change, calls));

    /// <summary>The calls of the first verified example of the operation that illustrates the change; none when none does (Q3).</summary>
    private static MigrationCalls? Illustrated(NamedChange change, IReadOnlyList<VerifiedCall> calls) =>
        calls.Where(call => call.Call.Example.Operation == change.Key())
            .Select(call => CallAdaptation.Adapt(change.Key(), change.Change, call.Call.Request) is { } pair ? new MigrationCalls(call.Named(), pair) : null)
            .FirstOrDefault(illustrated => illustrated is not null);
}

/// <summary>The request of a verified example, and where its values come from.</summary>
internal sealed record VerifiedCall(ExampleCall Call, GuideValues Values)
{
    internal GuideExample Named() => new(Call.Example.Name, Values);
}
