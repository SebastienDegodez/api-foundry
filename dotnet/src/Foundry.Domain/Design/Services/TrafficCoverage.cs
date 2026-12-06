using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The coverage of one contract by the calls it may take, in both directions (E2.18): the operations it documents that no
/// call matched, the operations a bound flow used that it does not document, and the query parameters its operations do
/// not declare. One pass over the calls, each distinct method and path matched once (E2.3, E2.12); a call whose reading
/// fails is counted and the others go on (§11 Données). <c>OPTIONS</c>, and <c>HEAD</c> where <c>GET</c> matches an
/// operation, are counted, never listed: no contract documents them on purpose. An operation no call matched is only
/// listed, never reported (E2.10). Pure and deterministic.
/// </summary>
public sealed class TrafficCoverage
{
    private const string Read = "GET";
    private const string Options = "OPTIONS";
    private static readonly HashSet<string> Implicit = new(StringComparer.Ordinal) { "HEAD", Options };

    private readonly RestContract contract;
    private readonly CoverageReading reading;

    public TrafficCoverage(RestContract contract, CoverageReading reading)
    {
        this.contract = contract;
        this.reading = reading;
    }

    public TrafficCoverageReport Measure(CoverageCalls calls)
    {
        var omissions = new CoverageOmissions();
        var tallies = new Tallies(new DocumentedTally(reading.Hidden), new UndocumentedTally());
        var matches = new CallMatches(new OperationTemplates(contract.OperationKeys()), reading.Paths.Decisions);
        foreach (var call in calls.Stream())
        {
            Measured(call, matches, tallies, omissions);
        }

        var findings = new CoverageFindings(
            new OperationFindings(tallies.Documented.Unobserved(contract.OperationKeys(), omissions), [.. tallies.Undocumented.Operations()]),
            tallies.Documented.Parameters());
        int counted = tallies.Documented.Calls() + tallies.Undocumented.Calls() + omissions.Count(CoverageOmission.ImplicitCall);
        return new TrafficCoverageReport(findings, new CoverageTotals(counted, omissions));
    }

    private void Measured(CoverageCall call, CallMatches matches, Tallies tallies, CoverageOmissions omissions)
    {
        try
        {
            Counted(call, matches, tallies, omissions);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        {
            omissions.Add(CoverageOmission.UnreadCall, 1);
        }
    }

    private void Counted(CoverageCall call, CallMatches matches, Tallies tallies, CoverageOmissions omissions)
    {
        if (Operation(call.Call.Request.Target, matches) is { } operation)
        {
            tallies.Documented.Observe(operation, call.Call, omissions);
            return;
        }

        Unmatched(call, matches, tallies.Undocumented, omissions);
    }

    private ContractOperation? Operation(CallTarget target, CallMatches matches) =>
        matches.Of(target) is { } match ? contract.Operation(match.Operation) : null;

    private void Unmatched(CoverageCall call, CallMatches matches, UndocumentedTally tally, CoverageOmissions omissions)
    {
        var target = call.Call.Request.Target;
        string method = PlainText.UpperCaseRoot(target.Method);
        if (IsImplicit(method, target, matches, call.Bound()))
        {
            omissions.Add(CoverageOmission.ImplicitCall, 1);
            return;
        }

        if (!call.Bound())
        {
            return;
        }

        tally.Add(target, call.Call.Response.Status, reading.Paths.Patterns(new ObservedPath(target.Path)), omissions);
    }

    /// <summary><c>OPTIONS</c> or <c>HEAD</c> on a path where <c>GET</c> matches an operation, or <c>OPTIONS</c> of a bound flow anywhere.</summary>
    private bool IsImplicit(string method, CallTarget target, CallMatches matches, bool bound) =>
        Implicit.Contains(method)
        && ((bound && method == Options) || Operation(new CallTarget(Read, target.Path), matches) is not null);

    private sealed record Tallies(DocumentedTally Documented, UndocumentedTally Undocumented);

    /// <summary>Each distinct target matched once against the contract's operations.</summary>
    private sealed class CallMatches
    {
        private readonly Func<CallTarget, OperationMatch?> match;
        private readonly Dictionary<CallTarget, OperationMatch?> found = [];

        internal CallMatches(OperationTemplates templates, PathDecisions decisions)
        {
            match = target => templates.Match(target, decisions);
        }

        internal OperationMatch? Of(CallTarget target) =>
            found.TryGetValue(target, out var known) ? known : found[target] = match(target);
    }
}
