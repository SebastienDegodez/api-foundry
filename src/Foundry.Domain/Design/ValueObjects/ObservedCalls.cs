namespace Foundry.Domain.Design;

/// <summary>The calls a team space observed, in arrival order (E2.3).</summary>
public sealed class ObservedCalls
{
    /// <summary>
    /// The most classes, hence candidates, one contract receives, the first to appear: a review stays readable and the
    /// classes kept stay bounded whatever the traffic (E2.16).
    /// </summary>
    public const int CandidateLimit = 100;

    private readonly IReadOnlyList<ObservedCall> calls;

    public ObservedCalls(IEnumerable<ObservedCall> calls)
    {
        this.calls = [.. calls];
    }

    /// <summary>
    /// The classes of the calls that match one of the contract's operations, by <c>traffic.dedup v1</c>: one candidate
    /// example per class, attached to its operation, in the order the classes appear, at most <see cref="CandidateLimit"/>,
    /// each with the calls it stands for; a call that matches none is in none (E2.3, E2.16).
    /// </summary>
    public ObservedCases CasesFor(RestContract contract) => CasesFor(contract, new PathDecisions([]));

    /// <summary>
    /// The classes of the calls that match the contract, as above, a path a person kept fixed matching only an operation of
    /// that exact path (E2.12).
    /// </summary>
    public ObservedCases CasesFor(RestContract contract, PathDecisions decisions)
    {
        var templates = new OperationTemplates(contract.OperationKeys());
        var deduplication = new TrafficDeduplication(contract);
        foreach (var call in calls)
        {
            Observe(deduplication, call, templates.Match(call.Target(), decisions));
        }
        return deduplication.Cases();
    }

    private static void Observe(TrafficDeduplication deduplication, ObservedCall call, OperationMatch? match)
    {
        if (match is not null)
        {
            deduplication.Observe(call, match);
        }
    }
}
