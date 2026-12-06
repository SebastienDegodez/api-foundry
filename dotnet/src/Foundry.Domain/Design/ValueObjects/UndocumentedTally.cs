namespace Foundry.Domain.Design;

/// <summary>
/// The operations the calls of a bound flow used and the contract does not document, by method and decided pattern in
/// the order their first call arrived, each with its calls; at most <see cref="Rows"/>, the calls of the others counted.
/// An operation whose method OpenAPI does not name, or whose pattern holds a segment longer than
/// <see cref="LongestSegment"/> characters or that reads as a value (<see cref="ValueLikeName"/>), is never kept: its
/// calls are counted withheld (§11 Données).
/// </summary>
internal sealed class UndocumentedTally
{
    internal const int Rows = 100;
    internal const int LongestSegment = 128;

    private readonly OrderedDictionary<string, UndocumentedOperation> operations = [];
    private int calls;

    internal void Add(CallTarget target, string status, DecidedPattern pattern, CoverageOmissions omissions)
    {
        calls++;
        var operation = new TrafficOperation(target.Method, pattern.Pattern);
        if (Withheld(operation))
        {
            omissions.Add(CoverageOmission.WithheldOperation, 1);
            return;
        }

        if (operations.ContainsKey(operation.Key()) || operations.Count < Rows)
        {
            Merge(operation.Key(), new UndocumentedOperation(new DecidedOperation(operation, pattern.Status), ObservedStatuses.Of(status)));
            return;
        }

        omissions.Add(CoverageOmission.UndocumentedCall, 1);
    }

    /// <summary>Every call it was given, listed, withheld or past the rows.</summary>
    internal int Calls() => calls;

    internal IReadOnlyList<UndocumentedOperation> Operations() => [.. operations.Values];

    private static bool Withheld(TrafficOperation operation) =>
        !operation.Described()
        || operation.Pattern.Segments.Select(segment => segment.Text).Any(text => text.Length > LongestSegment || ValueLikeName.Reads(text));

    private void Merge(string key, UndocumentedOperation operation) =>
        operations[key] = operations.TryGetValue(key, out var known) ? known.Plus(operation) : operation;
}
