using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The comparison of one operation's calls with its contract (E2.9): the calls each scope was judged on, and the
/// divergences found.
/// </summary>
public sealed class OperationTally
{
    private readonly JudgedCalls judged = new();
    private readonly FoundDivergences found = new();

    /// <summary>The calls of the operation.</summary>
    public int Calls() => judged.Of(DivergencePlace.Calls());

    /// <summary>Breaking when one of its divergences is.</summary>
    public DivergenceImpact Impact() => found.Impact() ?? DivergenceImpact.NonBreaking;

    /// <summary>The divergences listed, the first to appear first.</summary>
    public IReadOnlyList<ListedDivergence> Divergences() => found.Listed();

    /// <summary>The calls the field of that divergence could be judged on.</summary>
    public int Of(ListedDivergence divergence) => judged.Of(divergence.Key.Place.Scope());

    /// <summary>The divergences beyond those listed.</summary>
    public int Unlisted() => found.Unlisted();

    /// <summary>The calls not read.</summary>
    public int UnreadCalls() => judged.Unread().Calls;

    /// <summary>The names never listed.</summary>
    public int UnnamedFields() => judged.Unread().Names;

    /// <summary>One more call of the operation.</summary>
    internal void Observe() => judged.Judge(DivergencePlace.Calls());

    /// <summary>What one call showed; a call one of whose bodies was not read is counted unread.</summary>
    internal void Keep(CallFindings findings, string? trace)
    {
        foreach (string scope in findings.Scopes().Judged())
        {
            judged.Judge(scope);
        }

        judged.Present(findings.Scopes().Present());
        judged.Unread().Unnamed(findings.Scopes().UnnamedCount());
        foreach (Finding finding in findings.Findings())
        {
            found.Add(finding, trace);
        }

        if (findings.Scopes().PartlyUnread())
        {
            Unread();
        }
    }

    /// <summary>One call not read.</summary>
    internal void Unread() => judged.Unread().UnreadCall();

    internal bool Diverges() => found.Any();

    /// <summary>
    /// The counts of the operation (FR-102, FR-103): its calls, the calls each declared body field appears in, and the
    /// calls of each divergence listed.
    /// </summary>
    internal OperationCounts Counts(OperationKey operation) => OperationCounts.Of([
        KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(operation), new CallCount(Calls())),
        .. judged.Presences().Select(field => KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedField(operation, field.Key), field.Value)),
        .. found.Listed().Select(divergence => KeyValuePair.Create<ICountedTraffic, CallCount>(
            new CountedDivergence(operation, divergence.Key), new CallCount(divergence.Tally.Calls()))),
    ]);
}
